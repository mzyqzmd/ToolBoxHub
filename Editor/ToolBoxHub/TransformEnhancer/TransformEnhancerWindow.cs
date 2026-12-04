using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.TransformEnhancer
{
    /// <summary>
    /// Transform 增强面板：在工具箱内提供启用开关。
    /// </summary>
    public class TransformEnhancerWindow : EditorWindow
    {
        private void OnGUI() => DrawContent();

        #region 面板绘制
        public void DrawContent(float availableWidth_ = -1f)
        {
            var config = SO_TransformEnhancerConfig.Instance;
            EditorGUILayout.Space(8);
            EditorGUI.BeginChangeCheck();
            config.Enabled = EditorGUILayout.ToggleLeft("启用 Transform 增强", config.Enabled);
            if (EditorGUI.EndChangeCheck())
            {
                config.Save();
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            }
        }
        #endregion
    }
}
