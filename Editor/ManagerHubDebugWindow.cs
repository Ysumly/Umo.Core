// Author: Umo <3356455519@qq.com>

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Umo.Core.Managers;

namespace Umo.Core
{
    /// <summary>
    /// ManagerHub 调试窗口。
    /// 在 Unity 编辑器中可视化所有管理器的状态、初始化和依赖关系。
    /// 打开方式：Window → Umo → Manager Hub Debug
    /// </summary>
    public class ManagerHubDebugWindow : EditorWindow
    {
        private Vector2 _scrollPosition;
        private bool _autoRefresh = true;
        private double _lastRefreshTime;

        [MenuItem("Window/Umo/Manager Hub Debug")]
        public static void ShowWindow()
        {
            var window = GetWindow<ManagerHubDebugWindow>("Manager Hub");
            window.minSize = new Vector2(350, 300);
            window.Show();
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.update -= OnEditorUpdate;
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            Repaint();
        }

        private void OnEditorUpdate()
        {
            if (_autoRefresh && EditorApplication.isPlaying)
            {
                if (EditorApplication.timeSinceStartup - _lastRefreshTime > 0.5)
                {
                    _lastRefreshTime = EditorApplication.timeSinceStartup;
                    Repaint();
                }
            }
        }

        private void OnGUI()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("请进入 Play Mode 以查看 ManagerHub 状态。", MessageType.Info);
                return;
            }

            var hub = ManagerHub.Instance;
            if (hub == null)
            {
                EditorGUILayout.HelpBox("ManagerHub 尚未创建。", MessageType.Warning);
                return;
            }

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            DrawHubHeader(hub);
            DrawControls(hub);
            DrawManagerList(hub);

            EditorGUILayout.EndScrollView();
        }

        private void DrawHubHeader(ManagerHub hub)
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("ManagerHub 状态", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("就绪状态", GUILayout.Width(80));
            var oldColor = GUI.color;
            GUI.color = hub.IsReady ? Color.green : Color.yellow;
            EditorGUILayout.LabelField(hub.IsReady ? "Ready" : "Not Ready", EditorStyles.boldLabel);
            GUI.color = oldColor;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField(string.Format("管理器数量: {0}", hub.ManagerCount));
            EditorGUILayout.LabelField(string.Format("初始化顺序: {0}",
                hub.IsReady ? string.Join(" -> ", hub.InitializationOrder) : "-"));

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawControls(ManagerHub hub)
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("控制面板", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();

            GUI.enabled = !hub.IsReady;
            if (GUILayout.Button("Bootstrap", GUILayout.Height(30)))
            {
                hub.Bootstrap();
            }
            GUI.enabled = true;

            GUI.enabled = hub.IsReady;
            if (GUILayout.Button("Shutdown All", GUILayout.Height(30)))
            {
                hub.ShutdownAll();
            }
            GUI.enabled = true;

            EditorGUILayout.EndHorizontal();

            _autoRefresh = EditorGUILayout.Toggle("自动刷新 (0.5s)", _autoRefresh);
            if (GUILayout.Button("手动刷新"))
            {
                Repaint();
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        private void DrawManagerList(ManagerHub hub)
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("已注册管理器", EditorStyles.boldLabel);

            if (hub.ManagerCount == 0)
            {
                EditorGUILayout.HelpBox("没有注册任何管理器。", MessageType.Info);
                EditorGUILayout.EndVertical();
                return;
            }

            var initOrder = hub.InitializationOrder;
            int index = 0;

            foreach (var type in hub.GetRegisteredTypes())
            {
                var state = hub.GetState(type);
                int order = -1;
                if (initOrder != null)
                {
                    for (int i = 0; i < initOrder.Count; i++)
                    {
                        if (initOrder[i].GetType() == type)
                        {
                            order = i;
                            break;
                        }
                    }
                }

                DrawManagerEntry(type, state, order >= 0 ? order + 1 : 0, index);
                index++;
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawManagerEntry(System.Type type, ManagerState state, int order, int index)
        {
            EditorGUILayout.BeginVertical("helpbox");

            EditorGUILayout.BeginHorizontal();

            var stateIcon = GetStateIcon(state);
            var stateColor = GetStateColor(state);

            var oldColor = GUI.color;
            GUI.color = stateColor;
            EditorGUILayout.LabelField(stateIcon, GUILayout.Width(20));
            GUI.color = oldColor;

            EditorGUILayout.LabelField(string.Format("{0}{1}",
                order > 0 ? string.Format("#{0} ", order) : "", type.Name), EditorStyles.boldLabel);

            GUI.color = stateColor;
            EditorGUILayout.LabelField(GetStateLabel(state), GUILayout.Width(120));
            GUI.color = oldColor;

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField("  Full Name", type.FullName, EditorStyles.miniLabel);

            EditorGUILayout.EndVertical();
        }

        private string GetStateIcon(ManagerState state)
        {
            switch (state)
            {
                case ManagerState.Uninitialized: return "⚪";
                case ManagerState.Initializing: return "🟡";
                case ManagerState.Initialized: return "🔵";
                case ManagerState.PostInitializing: return "🟠";
                case ManagerState.Ready: return "🟢";
                case ManagerState.Disposing: return "🔴";
                case ManagerState.Disposed: return "⭕";
                default: return "❓";
            }
        }

        private Color GetStateColor(ManagerState state)
        {
            switch (state)
            {
                case ManagerState.Uninitialized: return Color.gray;
                case ManagerState.Initializing: return Color.yellow;
                case ManagerState.Initialized: return Color.cyan;
                case ManagerState.PostInitializing: return new Color(1f, 0.5f, 0f);
                case ManagerState.Ready: return Color.green;
                case ManagerState.Disposing: return Color.red;
                case ManagerState.Disposed: return Color.gray;
                default: return Color.white;
            }
        }

        private string GetStateLabel(ManagerState state)
        {
            switch (state)
            {
                case ManagerState.Uninitialized: return "未初始化";
                case ManagerState.Initializing: return "初始化中...";
                case ManagerState.Initialized: return "已初始化";
                case ManagerState.PostInitializing: return "后初始化中...";
                case ManagerState.Ready: return "就绪 ✓";
                case ManagerState.Disposing: return "销毁中...";
                case ManagerState.Disposed: return "已销毁";
                default: return "未知";
            }
        }
    }
}
#endif
