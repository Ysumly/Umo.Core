// Author: Umo <3356455519@qq.com>

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Umo.Core.Managers;

namespace Umo.Core
{
    public static class ManagerRootCreator
    {
        [MenuItem("GameObject/Umo/Create Manager Root", false, 0)]
        public static void CreateManagerRoot()
        {
            var root = new GameObject("ManagerRoot");
            Undo.RegisterCreatedObjectUndo(root, "Create Manager Root");
            Selection.activeGameObject = root;
            var list = new List<(Type t, int p)>();

            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            foreach (var t in asm.GetTypes())
            {
                if (t.IsAbstract || !typeof(MonoBehaviour).IsAssignableFrom(t)) continue;
                if (!typeof(IManager).IsAssignableFrom(t)) continue;
                if (t.GetCustomAttribute<ManagerAttribute>() == null) continue;
                int pri = 100;
                try { var pi = t.GetProperty("Priority", BindingFlags.Public|BindingFlags.Instance); if (pi != null && Activator.CreateInstance(t) is IManager m) pri = m.Priority; } catch {}
                list.Add((t, pri));
            }
            list.Sort((a, b) => a.p.CompareTo(b.p));
            foreach (var (t, p) in list)
            {
                if (UnityEngine.Object.FindAnyObjectByType(t) == null) { root.AddComponent(t); Debug.Log($"[ManagerRoot] + {t.Name} Pri={p}"); }
                else Debug.Log($"[ManagerRoot] 跳过 {t.Name}");
            }
            if (UnityEngine.Object.FindAnyObjectByType<ManagerHub>() == null) { root.AddComponent<ManagerHub>(); Debug.Log("[ManagerRoot] + ManagerHub"); }
            EditorUtility.SetDirty(root);
            Debug.Log($"[ManagerRoot] {list.Count} 管理器 + ManagerHub");
        }

        [MenuItem("GameObject/Umo/Create Manager Root", true)]
        public static bool ValidateCreateManagerRoot() => !Application.isPlaying;
    }
}
#endif
