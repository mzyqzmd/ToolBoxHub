using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.FolderColor
{
    /// <summary>
    /// Project 窗口绘制钩子：[InitializeOnLoad] 在编辑器加载即注册，染色后实时显示图标颜色，与任何窗口开关无关。
    /// 数据持久化统一走 FolderColorData（独立脚本）。
    /// 树形列表项展开时用打开态图标，其余场景保持关闭态图标。
    /// </summary>
    [InitializeOnLoad]
    public static class FolderColorProjectHook
    {
        private const BindingFlags _instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags _staticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly Type _projectBrowserType = typeof(Editor).Assembly.GetType("UnityEditor.ProjectBrowser");
        private static readonly FieldInfo _lastBrowserField = _projectBrowserType?.GetField("s_LastInteractedProjectBrowser", _staticFlags);
        private static readonly FieldInfo _viewModeField = _projectBrowserType?.GetField("m_ViewMode", _instanceFlags);
        private static readonly FieldInfo _assetTreeField = _projectBrowserType?.GetField("m_AssetTree", _instanceFlags);
        private static readonly FieldInfo _folderTreeField = _projectBrowserType?.GetField("m_FolderTree", _instanceFlags);

        private static Texture2D _openedFolderIcon;

        // 静态构造在编辑器加载/重编译时执行一次；先减后加避免重复注册
        static FolderColorProjectHook()
        {
            EditorApplication.projectWindowItemOnGUI -= DrawProjectItem;
            EditorApplication.projectWindowItemOnGUI += DrawProjectItem;
        }

        // 每项绘制：仅列表项按展开态取图标，大图标视图固定关闭图标，不动文字与背景
        private static void DrawProjectItem(string guid_, Rect selectionRect_)
        {
            if (Event.current.type != EventType.Repaint) return;

            var color = SO_FolderColorData.Instance.GetColor(guid_);
            if (color == null) return;

            string path = AssetDatabase.GUIDToAssetPath(guid_);
            if (!AssetDatabase.IsValidFolder(path)) return;

            var isListView = selectionRect_.height <= EditorGUIUtility.singleLineHeight * 1.5f;
            var icon = GetFolderIcon(path, isListView);
            if (icon == null) return;

            var rect = selectionRect_;
            if (rect.width > rect.height) rect.width = rect.height;
            else rect.height = rect.width;

            GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit, true, 0f, color.Value, 0f, 0f);
        }

        // 图标选择：仅列表项且展开时取打开态图标，其余情况回退普通缓存图标
        private static Texture2D GetFolderIcon(string path_, bool isListView_)
        {
            var defaultIcon = AssetDatabase.GetCachedIcon(path_) as Texture2D;
            if (defaultIcon == null || !isListView_) return defaultIcon;

            var asset = AssetDatabase.LoadMainAssetAtPath(path_);
            var expandedIds = GetExpandedFolderIds();
            if (asset == null || expandedIds == null || !expandedIds.Contains(asset.GetInstanceID())) return defaultIcon;

            if (_openedFolderIcon == null) _openedFolderIcon = EditorGUIUtility.IconContent("FolderOpened Icon").image as Texture2D;
            return _openedFolderIcon != null ? _openedFolderIcon : defaultIcon;
        }

        // 反射当前 ProjectBrowser 展开项 ID 列表；任一环节失败返回 null 以静默回退
        private static List<int> GetExpandedFolderIds()
        {
            try
            {
                if (_projectBrowserType == null || _lastBrowserField == null || _viewModeField == null) return null;
                var browser = _lastBrowserField.GetValue(null);
                if (browser == null) return null;

                var treeField = Convert.ToInt32(_viewModeField.GetValue(browser)) == 0 ? _assetTreeField : _folderTreeField;
                if (treeField == null) return null;
                var tree = treeField.GetValue(browser);
                if (tree == null) return null;

                var treeType = tree.GetType();
                var state = GetMemberValue(tree, treeType, "state") ?? GetMemberValue(tree, treeType, "m_State");
                if (state == null) return null;

                var stateType = state.GetType();
                var ids = GetMemberValue(state, stateType, "expandedIDs") ?? GetMemberValue(state, stateType, "m_ExpandedIDs");
                return ids as List<int>;
            }
            catch
            {
                return null;
            }
        }

        // 按属性优先、字段兜底读取成员值
        private static object GetMemberValue(object target_, Type type_, string name_)
        {
            var property = type_.GetProperty(name_, _instanceFlags);
            if (property != null && property.CanRead) return property.GetValue(target_);
            return type_.GetField(name_, _instanceFlags)?.GetValue(target_);
        }
    }
}
