using UnityEditor;

namespace ToolBoxHub.CodePreview
{
    /// <summary>
    /// Shader Include 资源专用代码预览 Inspector，复用 CodePreviewEditor 的绘制逻辑。
    /// </summary>
    [CustomEditor(typeof(ShaderInclude))]
    public sealed class CodePreviewShaderIncludeEditor : CodePreviewEditor
    {
    }
}
