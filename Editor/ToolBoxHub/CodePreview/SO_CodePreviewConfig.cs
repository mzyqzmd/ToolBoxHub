using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.CodePreview
{
    /// <summary>
    /// 代码预览配置：全局展示选项与语法配色，懒加载单例，持久化走 .asset。
    /// </summary>
    public class SO_CodePreviewConfig : ScriptableObject
    {
        private const bool _defaultShowLineNumbers = true;
        private const bool _defaultEnableSyntaxHighlighting = true;
        private const int _defaultFontSize = 12;
        private const float _defaultPreviewHeight = 650f;
        private const int _defaultMaxHighlightLines = 5000;

        private static readonly Color _defaultKeywordColor = new Color32(0x56, 0x9C, 0xD6, 0xFF);
        private static readonly Color _defaultTypeColor = new Color32(0x4E, 0xC9, 0xB0, 0xFF);
        private static readonly Color _defaultMethodColor = new Color32(0xDC, 0xDC, 0xAA, 0xFF);
        private static readonly Color _defaultFieldColor = new Color32(0xD4, 0xD4, 0xD4, 0xFF);
        private static readonly Color _defaultStringColor = new Color32(0xCE, 0x91, 0x78, 0xFF);
        private static readonly Color _defaultCharColor = new Color32(0xCE, 0x91, 0x78, 0xFF);
        private static readonly Color _defaultCommentColor = new Color32(0x6A, 0x99, 0x55, 0xFF);
        private static readonly Color _defaultNumberColor = new Color32(0xB5, 0xCE, 0xA8, 0xFF);
        private static readonly Color _defaultPreprocessorColor = new Color32(0xC5, 0x86, 0xC0, 0xFF);

        [SerializeField] private bool _showLineNumbers = _defaultShowLineNumbers;
        [SerializeField] private bool _enableSyntaxHighlighting = _defaultEnableSyntaxHighlighting;
        [SerializeField] private int _fontSize = _defaultFontSize;
        [SerializeField] private float _previewHeight = _defaultPreviewHeight;
        [SerializeField] private int _maxHighlightLines = _defaultMaxHighlightLines;
        [SerializeField] private Color _keywordColor = _defaultKeywordColor;
        [SerializeField] private Color _typeColor = _defaultTypeColor;
        [SerializeField] private Color _methodColor = _defaultMethodColor;
        [SerializeField] private Color _fieldColor = _defaultFieldColor;
        [SerializeField] private Color _stringColor = _defaultStringColor;
        [SerializeField] private Color _charColor = _defaultCharColor;
        [SerializeField] private Color _commentColor = _defaultCommentColor;
        [SerializeField] private Color _numberColor = _defaultNumberColor;
        [SerializeField] private Color _preprocessorColor = _defaultPreprocessorColor;

        public bool ShowLineNumbers { get => _showLineNumbers; set => _showLineNumbers = value; }
        public bool EnableSyntaxHighlighting { get => _enableSyntaxHighlighting; set => _enableSyntaxHighlighting = value; }
        public int FontSize { get => _fontSize; set => _fontSize = value; }
        public float PreviewHeight { get => _previewHeight; set => _previewHeight = value; }
        public int MaxHighlightLines { get => _maxHighlightLines; set => _maxHighlightLines = value; }
        public Color KeywordColor { get => _keywordColor; set => _keywordColor = value; }
        public Color TypeColor { get => _typeColor; set => _typeColor = value; }
        public Color MethodColor { get => _methodColor; set => _methodColor = value; }
        public Color FieldColor { get => _fieldColor; set => _fieldColor = value; }
        public Color StringColor { get => _stringColor; set => _stringColor = value; }
        public Color CharColor { get => _charColor; set => _charColor = value; }
        public Color CommentColor { get => _commentColor; set => _commentColor = value; }
        public Color NumberColor { get => _numberColor; set => _numberColor = value; }
        public Color PreprocessorColor { get => _preprocessorColor; set => _preprocessorColor = value; }

        private static SO_CodePreviewConfig _instance;
        public static SO_CodePreviewConfig Instance
        {
            get
            {
                if (_instance) return _instance;
                return _instance = ToolBoxHubAssetStore.LoadOrCreate(
                    "CodePreview/SO_CodePreviewConfig.asset",
                    () => CreateInstance<SO_CodePreviewConfig>());
            }
        }

        #region 配色读取
        /// <summary>
        /// 返回高亮器使用的 HTML 色值，顺序与 CodeHighlighter 的颜色索引常量严格一致。
        /// </summary>
        public string[] GetColorHtmls()
            => new[]
            {
                ToHtml(_keywordColor),
                ToHtml(_typeColor),
                ToHtml(_methodColor),
                ToHtml(_fieldColor),
                ToHtml(_stringColor),
                ToHtml(_charColor),
                ToHtml(_commentColor),
                ToHtml(_numberColor),
                ToHtml(_preprocessorColor)
            };

        private static string ToHtml(Color color_) => "#" + ColorUtility.ToHtmlStringRGB(color_);
        #endregion

        #region 配置写回
        public void Save()
        {
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }

        public void ResetToDefaults()
        {
            _showLineNumbers = _defaultShowLineNumbers;
            _enableSyntaxHighlighting = _defaultEnableSyntaxHighlighting;
            _fontSize = _defaultFontSize;
            _previewHeight = _defaultPreviewHeight;
            _maxHighlightLines = _defaultMaxHighlightLines;
            _keywordColor = _defaultKeywordColor;
            _typeColor = _defaultTypeColor;
            _methodColor = _defaultMethodColor;
            _fieldColor = _defaultFieldColor;
            _stringColor = _defaultStringColor;
            _charColor = _defaultCharColor;
            _commentColor = _defaultCommentColor;
            _numberColor = _defaultNumberColor;
            _preprocessorColor = _defaultPreprocessorColor;
            Save();
        }
        #endregion
    }
}
