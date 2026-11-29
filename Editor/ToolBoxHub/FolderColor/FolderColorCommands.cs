using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.FolderColor
{
    /// <summary>
    /// 染色命令：上色 / 清除逻辑 + 右键菜单（纯静态）。
    /// 供 FolderColorWizard 与右键菜单复用；数据持久化走 SO_FolderColorData。
    /// </summary>
    public static class FolderColorCommands
    {
        // 仅文件夹参与：非文件夹跳过；recursive_ 为 false 时只处理自身
        private static void ApplyColor(string guid_, Color color_, bool recursive_)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid_);
            if (!AssetDatabase.IsValidFolder(path)) return;
            SO_FolderColorData.Instance.SetColor(guid_, color_);
            if (!recursive_) return;
            foreach (var sub in AssetDatabase.GetSubFolders(path))
                ApplyColor(AssetDatabase.AssetPathToGUID(sub), color_, recursive_);
        }

        private static void ClearColor(string guid_, bool recursive_)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid_);
            if (!AssetDatabase.IsValidFolder(path)) return;
            SO_FolderColorData.Instance.RemoveColor(guid_);
            if (!recursive_) return;
            foreach (var sub in AssetDatabase.GetSubFolders(path))
                ClearColor(AssetDatabase.AssetPathToGUID(sub), recursive_);
        }

        #region 上色 / 清除入口（public，供向导与右键菜单复用）
        public static void ApplyTint(Color color_, bool recursive_ = true)
        {
            foreach (var g in Selection.assetGUIDs)
                ApplyColor(g, color_, recursive_);
            EditorApplication.RepaintProjectWindow();
        }

        public static void ClearTint(bool recursive_ = true)
        {
            foreach (var g in Selection.assetGUIDs)
                ClearColor(g, recursive_);
            EditorApplication.RepaintProjectWindow();
        }
        #endregion

        // 右键菜单入口：清除选中项染色
        [MenuItem("Assets/FolderColor/仅清除选中文件夹")]
        private static void ClearSelectedTintMenu() => ClearTint(false);

        [MenuItem("Assets/FolderColor/递归清除染色")]
        private static void ClearRecursiveTintMenu() => ClearTint();
    }
}
