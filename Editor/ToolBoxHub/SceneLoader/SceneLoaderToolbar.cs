using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ToolBoxHub.SceneLoader
{
    /// <summary>
    /// 主工具栏场景下拉：反射挂载按钮，列出已配置场景与设置入口。
    /// </summary>
    public static class SceneLoaderToolbar
    {
        private const string _toolbarTypeName = "UnityEditor.Toolbar";
        private const string _rootFieldName = "m_Root";
        private const string _playZoneName = "ToolbarZonePlayMode";
        private const string _fallbackZoneName = "ToolbarZoneLeftAlign";
        private const string _rightZoneName = "ToolbarZoneRightAlign";
        private const string _buttonName = "SceneLoaderDropdown";

        private static EditorToolbarDropdown _button;

        #region 工具栏注册
        public static bool Register()
        {
            Unregister();
            VisualElement root = GetToolbarRoot();
            if (root == null) return false;
            VisualElement zone = root.Q<VisualElement>(_playZoneName) ?? root.Q<VisualElement>(_fallbackZoneName) ?? root.Q<VisualElement>(_rightZoneName);
            if (zone == null) return false;
            _button = new EditorToolbarDropdown(ShowMenu) { name = _buttonName };
            zone.Add(_button);
            RefreshLabel();
            return true;
        }

        public static void Unregister()
        {
            if (_button == null) return;
            _button.RemoveFromHierarchy();
            _button = null;
        }

        public static void RefreshLabel()
        {
            if (_button == null) return;
            _button.style.display = EditorApplication.isPlayingOrWillChangePlaymode ? DisplayStyle.None : DisplayStyle.Flex;
            string path = SceneManager.GetActiveScene().path;
            var config = SO_SceneLoaderConfig.Instance;
            var entry = config.GetEntry(path);
            _button.tooltip = $"当前场景：{config.GetDisplayName(path)}\n在Build Settings中添加场景时此处会同步更新";
            string iconPath = entry != null && entry.scene != null ? AssetDatabase.GetAssetPath(entry.scene) : path;
            _button.icon = (AssetDatabase.GetCachedIcon(iconPath) ?? EditorGUIUtility.FindTexture("SceneAsset Icon")) as Texture2D;
        }
        #endregion

        #region 下拉菜单
        private static void ShowMenu()
        {
            var menu = new GenericMenu();
            foreach (var entry in SO_SceneLoaderConfig.Instance.Entries)
            {
                if (entry == null || !entry.scene || string.IsNullOrEmpty(AssetDatabase.GetAssetPath(entry.scene)))
                {
                    menu.AddDisabledItem(new GUIContent(entry == null ? "[Missing]" : $"{GetLabel(entry)} [Missing]"));
                    continue;
                }
                var captured = entry;
                menu.AddItem(new GUIContent(GetLabel(captured)), false, () => SceneLoaderCommands.SwitchScene(captured));
            }
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Configure Gallery..."), false, SceneLoaderCommands.OpenConfigPanel);
            menu.ShowAsContext();
        }
        #endregion

        private static VisualElement GetToolbarRoot()
        {
            try
            {
                Type toolbarType = typeof(Editor).Assembly.GetType(_toolbarTypeName);
                if (toolbarType == null) return null;
                UnityEngine.Object[] toolbars = Resources.FindObjectsOfTypeAll(toolbarType);
                if (toolbars == null || toolbars.Length == 0) return null;
                FieldInfo rootField = toolbarType.GetField(_rootFieldName, BindingFlags.NonPublic | BindingFlags.Instance);
                return rootField?.GetValue(toolbars[0]) as VisualElement;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string GetLabel(SceneEntry entry_)
        {
            if (entry_ == null) return "[Missing]";
            if (!string.IsNullOrEmpty(entry_.displayName)) return entry_.displayName;
            return entry_.scene != null ? entry_.scene.name : "[Missing]";
        }
    }
}
