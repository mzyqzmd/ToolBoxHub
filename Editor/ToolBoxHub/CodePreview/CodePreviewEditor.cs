using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ToolBoxHub.CodePreview
{
    /// <summary>
    /// 代码预览 Inspector：保留编辑器原生头部信息，仅把纯文本预览区替换为带行号与语法着色的代码区。
    /// </summary>
    [CustomEditor(typeof(TextAsset), true)]
    public class CodePreviewEditor : Editor
    {
        private const float _lineNumberWidth = 52f;
        private const float _separatorWidth = 10f;
        private const float _lineHeightExtra = 4f;
        private const float _contentPadding = 8f;
        private const long _configPollIntervalMs = 500L;

        private VisualElement _root;
        private string _cachedSignature;
        private long _lastPollTime;

        private void OnEnable() => ClearCache();

        private void OnDisable() => ClearCache();

        public override VisualElement CreateInspectorGUI()
        {
            _root = new VisualElement();
            Rebuild();
            _root.schedule.Execute(CheckConfig).Every(_configPollIntervalMs);
            return _root;
        }

        private void ClearCache()
        {
            _cachedSignature = null;
            _root = null;
            _lastPollTime = 0L;
        }

        private void CheckConfig()
        {
            if (_root == null) return;
            long now = System.DateTime.UtcNow.Ticks / System.TimeSpan.TicksPerMillisecond;
            if (now - _lastPollTime < _configPollIntervalMs) return;
            _lastPollTime = now;
            if (GetSignature() == _cachedSignature) return;
            Rebuild();
        }

        private void Rebuild()
        {
            SO_CodePreviewConfig config = SO_CodePreviewConfig.Instance;
            string source = GetSourceText();
            string[] colorHtmls = config.GetColorHtmls();
            string richText = CodeHighlighter.Highlight(source, config.MaxHighlightLines, colorHtmls, config.EnableSyntaxHighlighting);
            BuildGutter(source, out string lineNumbers, out string separators);
            int lineCount = CountLines(source);
            float lineHeight = Mathf.Max(12f, config.FontSize + _lineHeightExtra);
            float contentHeight = lineCount * lineHeight + _contentPadding;

            _root.Clear();
            var scrollView = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
            scrollView.style.height = new StyleLength(Mathf.Min(contentHeight, config.PreviewHeight));
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            if (config.ShowLineNumbers)
            {
                row.Add(CreateGutterText(lineNumbers, config.FontSize, _lineNumberWidth, TextAnchor.UpperRight));
                row.Add(CreateGutterText(separators, config.FontSize, _separatorWidth, TextAnchor.UpperCenter));
            }

            var code = new TextElement
            {
                text = richText,
                enableRichText = config.EnableSyntaxHighlighting
            };
            code.style.fontSize = config.FontSize;
            code.style.whiteSpace = WhiteSpace.NoWrap;
            row.Add(code);
            scrollView.Add(row);
            _root.Add(scrollView);
            int attempts = 0;
            scrollView.schedule.Execute(() =>
            {
                if (attempts++ >= 3) return;
                float measuredHeight = row.layout.height;
                if (measuredHeight <= 0f) return;
                float horizontalHeight = scrollView.horizontalScroller != null ? scrollView.horizontalScroller.layout.height : 0f;
                if (horizontalHeight <= 0f) horizontalHeight = 15f;
                bool hasHorizontal = row.layout.width > scrollView.layout.width + 1f;
                float targetHeight = measuredHeight + (hasHorizontal ? horizontalHeight : 0f);
                scrollView.style.height = new StyleLength(Mathf.Min(targetHeight, config.PreviewHeight));
            }).StartingIn(50L).Every(100L);
            _cachedSignature = GetSignature(source, colorHtmls);
        }

        private static TextElement CreateGutterText(string content_, int fontSize_, float width_, TextAnchor alignment_)
        {
            var element = new TextElement
            {
                text = content_,
                enableRichText = false
            };
            element.style.fontSize = fontSize_;
            element.style.width = new StyleLength(width_);
            element.style.whiteSpace = WhiteSpace.NoWrap;
            element.style.unityTextAlign = alignment_;
            return element;
        }

        private string GetSignature()
        {
            SO_CodePreviewConfig config = SO_CodePreviewConfig.Instance;
            return GetSignature(GetSourceText(), config.GetColorHtmls());
        }

        private string GetSignature(string source_, string[] colorHtmls_)
        {
            SO_CodePreviewConfig config = SO_CodePreviewConfig.Instance;
            return $"{source_?.Length}|{source_?.GetHashCode()}|{config.ShowLineNumbers}|{config.EnableSyntaxHighlighting}|{config.FontSize}|{config.PreviewHeight}|{config.MaxHighlightLines}|{string.Join("|", colorHtmls_)}";
        }

        private string GetSourceText()
        {
            if (target is TextAsset asset) return asset.text ?? string.Empty;
            if (target is Shader)
            {
                string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", AssetDatabase.GetAssetPath(target)));
                return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
            }
            return string.Empty;
        }

        private static void BuildGutter(string source_, out string lineNumbers_, out string separators_)
        {
            int lineCount = CountLines(source_);
            var numbers = new StringBuilder(lineCount * 4);
            var bars = new StringBuilder(lineCount * 2);
            for (int i = 1; i <= lineCount; i++)
            {
                if (i > 1)
                {
                    numbers.Append('\n');
                    bars.Append('\n');
                }
                numbers.Append(i);
                bars.Append('|');
            }
            lineNumbers_ = numbers.ToString();
            separators_ = bars.ToString();
        }

        private static int CountLines(string source_)
        {
            if (string.IsNullOrEmpty(source_)) return 1;
            int count = 1;
            for (int i = 0; i < source_.Length; i++)
            {
                if (source_[i] == '\r')
                {
                    count++;
                    if (i + 1 < source_.Length && source_[i + 1] == '\n') i++;
                }
                else if (source_[i] == '\n') count++;
            }
            return count;
        }
    }
}
