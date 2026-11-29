using UnityEditor;

namespace ToolBoxHub.CodePreview
{
    /// <summary>
    /// 代码预览钩子：[InitializeOnLoad] 引导确保配置资产存在。
    /// </summary>
    [InitializeOnLoad]
    public static class CodePreviewHook
    {
        static CodePreviewHook()
        {
            var _ = SO_CodePreviewConfig.Instance;
        }
    }
}
