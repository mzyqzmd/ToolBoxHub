using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.CodePreview
{
    /// <summary>
    /// 代码预览设置窗口：调整展示选项与语法配色（可停靠）。
    /// </summary>
    public class CodePreviewPanel
    {
        private const float _minPreviewHeight = 80f;
        private const float _maxPreviewHeight = 1200f;
        private const int _minFontSize = 8;
        private const int _maxFontSize = 24;
        private const int _minHighlightLines = 100;
        private const int _maxHighlightLines = 20000;

        private const string _sampleCode = @"#define PREVIEW
// 注释：关键字、类型、方法、字段与字面量
public class DemoConfig
{
    public int count = 42;
    public string message = ""hello"";
    public char flag = 'A';
    public float ratio = 3.14f;
    public void Log() { }
}";

        private SO_CodePreviewConfig _config;
        private GUIStyle _sampleStyle;
        private System.Action _repaintHost;

        #region 面板生命周期
        public void Initialize(System.Action repaintHost_ = null)
        {
            _repaintHost = repaintHost_;
            _config = SO_CodePreviewConfig.Instance;
        }
        #endregion

        #region 面板绘制
        public void DrawContent(float availableWidth_ = -1f)
        {
            EditorGUI.BeginChangeCheck();
            DrawDisplayOptions();
            DrawColors();
            if (EditorGUI.EndChangeCheck()) _config.Save();

            EditorGUILayout.Space();
            if (GUILayout.Button("恢复默认值配置"))
            {
                _config.ResetToDefaults();
                _repaintHost?.Invoke();
            }
            DrawSample();
        }
        #endregion

        private void DrawDisplayOptions()
        {
            EditorGUILayout.LabelField("Display Options", EditorStyles.boldLabel);
            _config.ShowLineNumbers = EditorGUILayout.Toggle(new GUIContent("Show Line Numbers", "在预览区左侧显示行号"), _config.ShowLineNumbers);
            _config.EnableSyntaxHighlighting = EditorGUILayout.Toggle(new GUIContent("Enable Syntax Highlighting", "按关键字、类型、字符串等分类着色"), _config.EnableSyntaxHighlighting);
            _config.FontSize = EditorGUILayout.IntSlider(new GUIContent("Font Size", "代码区字体大小，范围 8 到 24"), _config.FontSize, _minFontSize, _maxFontSize);
            _config.PreviewHeight = EditorGUILayout.Slider(new GUIContent("Preview Height", "Inspector 中代码预览区高度，范围 80 到 1200"), _config.PreviewHeight, _minPreviewHeight, _maxPreviewHeight);
            _config.MaxHighlightLines = EditorGUILayout.IntSlider(new GUIContent("Max Lines for Highlighting", "超过该行数只做转义不再着色，范围 100 到 20000"), _config.MaxHighlightLines, _minHighlightLines, _maxHighlightLines);
        }

        private void DrawColors()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Colors", EditorStyles.boldLabel);
            _config.KeywordColor = EditorGUILayout.ColorField(new GUIContent("Keyword", "关键字"), _config.KeywordColor);
            _config.TypeColor = EditorGUILayout.ColorField(new GUIContent("Type", "类型名 / 基础类型"), _config.TypeColor);
            _config.MethodColor = EditorGUILayout.ColorField(new GUIContent("Method", "方法名"), _config.MethodColor);
            _config.FieldColor = EditorGUILayout.ColorField(new GUIContent("Field", "字段 / 变量"), _config.FieldColor);
            _config.StringColor = EditorGUILayout.ColorField(new GUIContent("String", "字符串"), _config.StringColor);
            _config.CharColor = EditorGUILayout.ColorField(new GUIContent("Char", "字符字面量"), _config.CharColor);
            _config.CommentColor = EditorGUILayout.ColorField(new GUIContent("Comment", "注释"), _config.CommentColor);
            _config.NumberColor = EditorGUILayout.ColorField(new GUIContent("Number", "数字字面量"), _config.NumberColor);
            _config.PreprocessorColor = EditorGUILayout.ColorField(new GUIContent("Preprocessor", "预处理指令"), _config.PreprocessorColor);
        }

        private void DrawSample()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("示例预览", EditorStyles.boldLabel);
            if (_sampleStyle == null || _sampleStyle.fontSize != _config.FontSize)
                _sampleStyle = new GUIStyle(EditorStyles.textArea) { richText = true, wordWrap = true, fontSize = _config.FontSize };
            string richText = CodeHighlighter.Highlight(_sampleCode, _config.MaxHighlightLines, _config.GetColorHtmls(), _config.EnableSyntaxHighlighting);
            GUILayout.Label(richText, _sampleStyle, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0), GUILayout.Height(170f));
        }
    }
}
