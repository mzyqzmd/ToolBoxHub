using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.CodePreview
{
    /// <summary>
    /// Shader 资源专用代码预览 Inspector，复用 CodePreviewEditor 的绘制逻辑。
    /// </summary>
    [CustomEditor(typeof(Shader), true)]
    public sealed class CodePreviewShaderEditor : CodePreviewEditor
    {
    }
}
