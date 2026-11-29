using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.CodePreview
{
    /// <summary>
    /// MonoScript 专用代码预览 Inspector，精确匹配以覆盖 Unity 内建的 MonoScriptInspector。
    /// </summary>
    [CustomEditor(typeof(MonoScript))]
    public sealed class CodePreviewMonoScriptEditor : CodePreviewEditor
    {
    }
}
