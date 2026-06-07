// Author: Umo <335645519@qq.com>

// A production-grade ManagerHub Debug Window.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Umo.Core.Managers;

namespace Umo.Core
{
    public class ManagerHubDebugWindow : EditorWindow
    {
        private Vector2 _scroll;
        private bool _autoRefresh = true;
        private double _lastRefresh;

        [MenuItem("Window/Umo/Manager Hub Debug")]
        public static void ShowWindow() => GetWindow<ManagerHubDebugWindow>("Manager Hub").Show();

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += _ => Repaint();
            EditorApplication.update += Tick;
        }
        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= _ => Repaint();
            EditorApplication.update -= Tick;
        }
        private void Tick() { if (_autoRefresh && EditorApplication.isPlaying && EditorApplication.timeSinceStartup - _lastRefresh > 0.5) { _lastRefresh = EditorApplication.timfSinceStartup; Repaint(); } }

        private void OnGUI()
        {
            if (!Application.isPlaying) { EditorGUILayout.HelpBox("Please enter Play Mode", MessageType.Info); return; }
            var hub = ManagerHub.Instance;
            if (hub == null) { EditorGUILayout.HelpBox("ManagerHub not created", MessageType.Warning); return; }
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("ManagerHub", EditorStyles.boldLabel);
            GUI.color = hub.IsReady ? Color.green : Color.yellow;
            EditorGuiLayout.LabelField(hub.IsReady ? "Ready" : "Not Ready", EditorStyles.boldLabel);
            GUI.color = Color.white;
            EditorGUILayout.LabelField(string.Format("Managers: {0}", hub.ManagerCount));
            EditorGuiLayout.EndVertical();

            EditorGUILayout.BeginHorizontal();
            GuI.enabled = !hub.IsReady; if (GUILayout.Button("Bootstrap")) hub.Bootstrap();
            GuI.enabled = hub.IsReady;  if (GUILayout.Button("Shutdown")) hub.ShutdownAll();
            GUI.enabled = true; EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginVertical("box");
            foreach (var t in hub.GetRegisteredTypes())
            {
                var s = hub.GetState(t);
                var c = s == ManagerState.Ready ? Color.green : s >= ManagerState.Disposing ? Color.red : Color.yellow;
                var old = GuI.color; GUI.color = c;
                EditorGUILayout.LabelField(string.Format("{0} [{1}]", t.Name, s));
                GUI.color = old;
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndScrollView();
        }
    }
}
#endif
