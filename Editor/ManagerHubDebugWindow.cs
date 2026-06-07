// Author: Umo <3356455519@qq.com>

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Umo.Core.Managers;

namespace Umo.Core
{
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
            EditorApplication.playModeStateChanged += OnPlayModeStateChange;
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChange;
            EditorApplication.update -= OnEditorUpdate;
        }

        private void OnPlayModeStateChange(PlayModeStateChange state) => Repaint();

        private void OnEditorUpdate()
        {
            if (!_autoRefresh || !EditorApplication.isPlaying) return;
            if (EditorApplication.timeSinceStartup - _lastRefreshTime < 0.5) return;
            _lastRefreshTime = EditorApplication.timeSinceStartup;
            Repaint();
        }

        private void OnGUI()
        {
            if (!Application.isPlaying) { EditorGUILayout.HelpBox("请进入 Play Mode", MessageType.Info); return; }
            var hub = ManagerHub.Instance;
            if (hub == null) { EditorGUILayout.HelpBox("ManagerHub 未创建", MessageType.Warning); return; }
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("ManagerHub 状态", EditorStyles.boldLabel);
            GUI.color = hub.IsReady ? Color.green : Color.yellow;
            EditorGUILayout.LabelField(hub.IsReady ? "Ready" : "Not Ready", EditorStyles.boldLabel);
            GUI.color = Color.white;
            EditorGUILayout.LabelField($"管理器: {hub.ManagerCount}");
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical("box");
            foreach (var t in hub.GetRegisteredTypes())
                EditorGUILayout.LabelField($"{t.Name}  [{hub.GetState(t)}]");
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndScrollView();
        }
    }
}
#endif
