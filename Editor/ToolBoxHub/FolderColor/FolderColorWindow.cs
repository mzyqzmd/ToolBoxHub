using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.FolderColor
{
    /// <summary>
    /// 文件夹染色面板：在工具箱内提供染色弹窗入口。
    /// </summary>
    public class FolderColorWindow : EditorWindow
    {
        private void OnGUI() => DrawContent();

        #region 面板绘制
        public void DrawContent(float availableWidth_ = -1f)
        {
            if (GUILayout.Button("打开染色面板")) FolderColorWizard.Open();
        }
        #endregion
    }
}
