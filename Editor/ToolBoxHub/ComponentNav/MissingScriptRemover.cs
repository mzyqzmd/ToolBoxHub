using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.ComponentNav
{
    /// <summary>
    /// 一键清除 Missing Script：以 Inspector 当前显示的物体为准，按导航条判定移除缺失脚本；不含子物体，整批一次撤销。
    /// </summary>
    public static class MissingScriptRemover
    {
        private const string _undoLabel = "移除 Missing Script";
        private const string _componentArrayPath = "m_Component";
        private const string _componentFieldName = "component";

        #region 对外能力
        /// <summary>清除当前 Inspector 显示物体上的全部 Missing Script，返回实际移除的数量。</summary>
        public static int RemoveFromInspector(EditorWindow inspector_, ActiveEditorTracker tracker_)
        {
            var targets = CollectInspectedGameObjects(tracker_, out var validComponents);
            if (targets.Count == 0)
            {
                Debug.LogWarning("[MissingScriptRemover] 当前 Inspector 未显示 GameObject，未执行移除。");
                return 0;
            }

            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(_undoLabel);
            int removedTotal = 0;
            foreach (var target in targets)
                removedTotal += RemoveFromGameObject(target, validComponents);
            if (removedTotal > 0) Undo.CollapseUndoOperations(group);

            if (removedTotal > 0)
            {
                ComponentNavCommands.ForceRebuildTracker(tracker_);
                inspector_?.Repaint();
            }

            if (removedTotal > 0) Debug.Log($"[MissingScriptRemover] 已从 {targets.Count} 个物体中移除 {removedTotal} 个 Missing Script。");
            else Debug.Log($"[MissingScriptRemover] 当前 Inspector 显示的 {targets.Count} 个物体上没有 Missing Script。");
            return removedTotal;
        }
        #endregion

        private static List<GameObject> CollectInspectedGameObjects(ActiveEditorTracker tracker_, out HashSet<Component> validComponents_)
        {
            validComponents_ = new HashSet<Component>();
            var result = new List<GameObject>();
            var editors = tracker_?.activeEditors;
            if (editors == null) return result;
            foreach (var editor in editors)
            {
                if (editor?.target is not Component component) continue;
                validComponents_.Add(component);
                var gameObject = component.gameObject;
                if (gameObject != null && !result.Contains(gameObject)) result.Add(gameObject);
            }
            return result;
        }

        private static int RemoveFromGameObject(GameObject target_, HashSet<Component> validComponents_)
        {
            int removed = 0;

            // 脚本类丢失但引用仍在的残留：Prefab 上禁止改 m_Component，改用组件销毁
            var serializedObject = new SerializedObject(target_);
            var components = serializedObject.FindProperty(_componentArrayPath);
            if (components != null && components.isArray)
            {
                var toDestroy = new List<Component>();
                for (int i = 0; i < components.arraySize; i++)
                {
                    var property = components.GetArrayElementAtIndex(i).FindPropertyRelative(_componentFieldName);
                    var component = property?.objectReferenceValue as Component;
                    if (ReferenceEquals(component, null)) continue;
                    if (validComponents_.Contains(component)) continue;
                    if (!IsMissingComponent(component)) continue;
                    toDestroy.Add(component);
                }
                foreach (var component in toDestroy)
                {
                    Undo.DestroyObjectImmediate(component);
                    if (component == null) removed++;
                }
            }

            // 引用已完全丢失的标准 Missing Script 交给官方接口，兼容 Prefab
            removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(target_);
            if (removed > 0) EditorUtility.SetDirty(target_);
            return removed;
        }

        private static bool IsMissingComponent(UnityEngine.Object component_)
        {
            if (ReferenceEquals(component_, null)) return false;
            if (component_ == null) return true;
            if (component_ is not MonoBehaviour monoBehaviour) return false;
            try
            {
                var script = MonoScript.FromMonoBehaviour(monoBehaviour);
                return script == null || script.GetClass() == null;
            }
            catch (Exception) { return true; }
        }
    }
}
