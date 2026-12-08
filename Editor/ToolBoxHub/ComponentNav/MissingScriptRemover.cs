using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.ComponentNav
{
    /// <summary>
    /// 一键清除 Missing Script：只处理当前选中的 GameObject，多选逐个进行、不含子物体，整批可一次撤销。
    /// </summary>
    public static class MissingScriptRemover
    {
        private const string _undoLabel = "移除 Missing Script";

        #region 对外能力
        /// <summary>清除当前选中物体上的全部 Missing Script，返回实际移除的数量。</summary>
        public static int RemoveFromSelection()
        {
            var targets = Selection.gameObjects;
            if (targets.Length == 0)
            {
                Debug.LogWarning("[MissingScriptRemover] 未选中任何 GameObject，未执行移除。");
                return 0;
            }

            int removedTotal = 0;
            foreach (var target in targets)
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(target) <= 0) continue;
                Undo.RegisterCompleteObjectUndo(target, _undoLabel);
                int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(target);
                if (removed <= 0) continue;
                removedTotal += removed;
                EditorUtility.SetDirty(target);
            }

            if (removedTotal > 0) Debug.Log($"[MissingScriptRemover] 已从 {targets.Length} 个选中物体中移除 {removedTotal} 个 Missing Script。");
            else Debug.Log($"[MissingScriptRemover] 选中的 {targets.Length} 个物体上没有 Missing Script。");
            return removedTotal;
        }
        #endregion
    }
}
