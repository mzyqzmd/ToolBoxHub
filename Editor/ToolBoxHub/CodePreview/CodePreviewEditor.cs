using System.Collections.Generic;
using System.Reflection;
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
        private const float _charWidthRatio = 0.62f;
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
            var lines = new List<string>(richText.Split('\n'));
            float lineHeight = Mathf.Max(12f, config.FontSize + _lineHeightExtra);
            float gutterWidth = config.ShowLineNumbers ? _lineNumberWidth + _separatorWidth : 0f;
            float rowWidth = gutterWidth + GetMaxLineWidth(source, config.FontSize) + _contentPadding;

            _root.Clear();
            var listView = new ListView();
            SetListProperty(listView, "fixedItemHeight", lineHeight);
            SetListProperty(listView, "itemHeight", lineHeight);
            SetListProperty(listView, "horizontalScrollingEnabled", true);
            SetListProperty(listView, "horizontalScrollerVisibility", ScrollerVisibility.Auto);
            listView.itemsSource = lines;
            listView.makeItem = () => CreateRow(lineHeight, rowWidth, gutterWidth, config.FontSize, config.ShowLineNumbers, config.EnableSyntaxHighlighting);
            listView.bindItem = (element, index) => BindRow(element, index, lines[index], config.ShowLineNumbers);
            listView.selectionType = SelectionType.None;
            listView.showFoldoutHeader = false;
            listView.showBoundCollectionSize = false;
            listView.reorderable = false;
            listView.style.height = new StyleLength(Mathf.Min(lines.Count * lineHeight + _contentPadding, config.PreviewHeight));
            _root.Add(listView);
            _cachedSignature = GetSignature(source, colorHtmls);
        }

        private static VisualElement CreateRow(float lineHeight_, float rowWidth_, float gutterWidth_, int fontSize_, bool showLineNumbers_, bool enableRichText_)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.height = new StyleLength(lineHeight_);
            row.style.width = new StyleLength(rowWidth_);
            if (showLineNumbers_)
            {
                var number = new TextElement
                {
                    name = "CodePreviewLineNumber",
                    enableRichText = false
                };
                number.style.fontSize = fontSize_;
                number.style.width = new StyleLength(gutterWidth_);
                number.style.whiteSpace = WhiteSpace.NoWrap;
                number.style.unityTextAlign = TextAnchor.UpperRight;
                row.Add(number);
            }

            var code = new TextElement
            {
                name = "CodePreviewCode",
                enableRichText = enableRichText_
            };
            code.style.fontSize = fontSize_;
            code.style.whiteSpace = WhiteSpace.NoWrap;
            code.style.flexGrow = 1f;
            row.Add(code);
            return row;
        }

        private static void BindRow(VisualElement element_, int index_, string line_, bool showLineNumbers_)
        {
            TextElement code = element_.Q<TextElement>("CodePreviewCode");
            code.text = line_;
            if (!showLineNumbers_) return;
            TextElement number = element_.Q<TextElement>("CodePreviewLineNumber");
            number.text = $"{index_ + 1} |";
        }

        private static void SetListProperty(object listView_, string propertyName_, object value_)
        {
            PropertyInfo property = listView_.GetType().GetProperty(propertyName_);
            if (property == null || !property.CanWrite || !property.PropertyType.IsInstanceOfType(value_)) return;
            property.SetValue(listView_, value_);
        }

        private static float GetMaxLineWidth(string source_, int fontSize_)
        {
            string[] lines = source_.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int maxChars = 1;
            foreach (string line in lines)
                if (line.Length > maxChars) maxChars = line.Length;
            return Mathf.Max(fontSize_ * 24f, maxChars * fontSize_ * _charWidthRatio);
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

        private string GetSourceText() => CodePreviewSourceReader.Read(target);
    }
}
