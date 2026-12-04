using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.ComponentNav
{
    /// <summary>
    /// 组件导航条面板页：维护启用开关、Transform 条目显示与搜索框开关，改动即时生效。
    /// </summary>
    public class ComponentNavWindow : EditorWindow
    {
        private void OnGUI() => DrawContent();

        #region 面板绘制
        public void DrawContent(float availableWidth_ = -1f)
        {
            var config = SO_ComponentNavConfig.Instance;
            EditorGUILayout.Space(8);
            EditorGUI.BeginChangeCheck();
            config.Enabled = EditorGUILayout.ToggleLeft("启用组件导航条", config.Enabled);
            config.EnableSearch = EditorGUILayout.ToggleLeft("启用搜索框", config.EnableSearch);
            config.ShowTransform = EditorGUILayout.ToggleLeft("显示 Transform 条目", config.ShowTransform);
            if (!EditorGUI.EndChangeCheck()) return;
            config.Save();
            ComponentNavHook.Refresh();
        }
        #endregion
    }
}
