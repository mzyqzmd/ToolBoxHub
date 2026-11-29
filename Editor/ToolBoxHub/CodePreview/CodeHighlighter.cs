using System;
using System.Collections.Generic;
using System.Text;

namespace ToolBoxHub.CodePreview
{
    /// <summary>
    /// 代码高亮器：单遍字符状态机，把源码转成带富文本颜色标签的字符串。
    /// </summary>
    public static class CodeHighlighter
    {
        private const int _stateNormal = 0;
        private const int _stateLineComment = 1;
        private const int _stateBlockComment = 2;
        private const int _stateString = 3;
        private const int _stateVerbatim = 4;
        private const int _stateChar = 5;
        private const int _statePreprocessor = 6;

        // 颜色索引与 SO_CodePreviewConfig.GetColorHtmls() 返回顺序严格一致，勿调整顺序。
        private const int _colorIndexKeyword = 0;
        private const int _colorIndexType = 1;
        private const int _colorIndexMethod = 2;
        private const int _colorIndexField = 3;
        private const int _colorIndexString = 4;
        private const int _colorIndexChar = 5;
        private const int _colorIndexComment = 6;
        private const int _colorIndexNumber = 7;
        private const int _colorIndexPreprocessor = 8;

        private const string _fallbackColor = "#FFFFFF";
        private const string _numberSuffixes = "fFdDmMuUlL";

        private static readonly HashSet<string> _basicTypes = new HashSet<string>
        {
            "bool", "byte", "sbyte", "char", "decimal", "double", "float", "int", "uint",
            "long", "ulong", "object", "short", "ushort", "string", "void", "var", "dynamic",
            "half", "fixed", "float2", "float3", "float4", "float4x4",
            "sampler2d", "samplercube", "texture2d"
        };

        private static readonly HashSet<string> _keywords = new HashSet<string>
        {
            "abstract", "as", "base", "break", "case", "catch", "checked",
            "class", "const", "continue", "default", "delegate", "do", "else",
            "enum", "event", "explicit", "extern", "false", "finally",
            "for", "foreach", "goto", "if", "implicit", "in",
            "interface", "internal", "is", "lock", "namespace", "new", "null",
            "operator", "out", "override", "params", "private", "protected", "public",
            "readonly", "ref", "return", "sealed", "sizeof", "stackalloc", "static",
            "struct", "switch", "this", "throw", "true", "try", "typeof",
            "unchecked", "unsafe", "using", "virtual", "volatile", "while",
            "get", "set", "add", "remove", "value", "nameof", "async", "await",
            "yield", "partial", "where", "from", "select", "let", "group",
            "by", "orderby", "ascending", "descending", "join", "into",
            "shader", "properties", "subshader", "pass", "cgprogram", "endcg",
            "cginclude", "endcginclude", "uniform", "varying"
        };

        #region 对外入口
        /// <summary>
        /// 生成预览用的富文本：颜色由配置注入，超出行数上限的部分仅转义不着色。
        /// </summary>
        public static string Highlight(string source_, int maxHighlightLines_, string[] colorHtmls_, bool enableHighlighting_ = true)
        {
            if (string.IsNullOrEmpty(source_)) return string.Empty;

            int limit = maxHighlightLines_ > 0 ? maxHighlightLines_ : 0;
            var builder = new StringBuilder(source_.Length + source_.Length / 4);
            int state = _stateNormal;
            bool escaped = false;
            bool lineStart = true;
            bool highlight = enableHighlighting_ && limit > 0;
            int lineNumber = 1;

            for (int i = 0; i < source_.Length; i++)
            {
                char c = source_[i];
                char next = i + 1 < source_.Length ? source_[i + 1] : '\0';

                if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && next == '\n') i++;
                    builder.Append('\n');
                    lineNumber++;
                    lineStart = true;
                    escaped = false;
                    if (state == _stateLineComment || state == _statePreprocessor) state = _stateNormal;
                    if (lineNumber > limit) highlight = false;
                    continue;
                }

                if (!highlight)
                {
                    AppendEscaped(builder, c);
                    continue;
                }

                switch (state)
                {
                    case _stateLineComment:
                        AppendColored(builder, c, GetColor(colorHtmls_, _colorIndexComment));
                        break;
                    case _statePreprocessor:
                        AppendColored(builder, c, GetColor(colorHtmls_, _colorIndexPreprocessor));
                        break;
                    case _stateBlockComment:
                        AppendColored(builder, c, GetColor(colorHtmls_, _colorIndexComment));
                        if (c == '*' && next == '/')
                        {
                            AppendColored(builder, next, GetColor(colorHtmls_, _colorIndexComment));
                            i++;
                            state = _stateNormal;
                        }
                        break;
                    case _stateString:
                        AppendColored(builder, c, GetColor(colorHtmls_, _colorIndexString));
                        if (escaped) escaped = false;
                        else if (c == '\\') escaped = true;
                        else if (c == '"') state = _stateNormal;
                        break;
                    case _stateVerbatim:
                        AppendColored(builder, c, GetColor(colorHtmls_, _colorIndexString));
                        if (c == '"' && next == '"')
                        {
                            AppendColored(builder, next, GetColor(colorHtmls_, _colorIndexString));
                            i++;
                        }
                        else if (c == '"') state = _stateNormal;
                        break;
                    case _stateChar:
                        AppendColored(builder, c, GetColor(colorHtmls_, _colorIndexChar));
                        if (escaped) escaped = false;
                        else if (c == '\\') escaped = true;
                        else if (c == '\'') state = _stateNormal;
                        break;
                    default:
                        i += ScanNormalChar(source_, i, ref lineStart, ref state, builder, colorHtmls_);
                        break;
                }
            }

            return builder.ToString();
        }
        #endregion

        private static int ScanNormalChar(string source_, int index_, ref bool lineStart_, ref int state_, StringBuilder builder_, string[] colorHtmls_)
        {
            char c = source_[index_];
            char next = index_ + 1 < source_.Length ? source_[index_ + 1] : '\0';

            if (c == '#' && lineStart_)
            {
                AppendColored(builder_, c, GetColor(colorHtmls_, _colorIndexPreprocessor));
                state_ = _statePreprocessor;
                return 0;
            }
            if (!char.IsWhiteSpace(c)) lineStart_ = false;

            if (c == '/' && next == '/')
            {
                AppendColored(builder_, "//", GetColor(colorHtmls_, _colorIndexComment));
                state_ = _stateLineComment;
                return 1;
            }
            if (c == '/' && next == '*')
            {
                AppendColored(builder_, "/*", GetColor(colorHtmls_, _colorIndexComment));
                state_ = _stateBlockComment;
                return 1;
            }
            if (c == '@' && next == '"')
            {
                AppendColored(builder_, "@\"", GetColor(colorHtmls_, _colorIndexString));
                state_ = _stateVerbatim;
                return 1;
            }
            if (c == '"')
            {
                AppendColored(builder_, c, GetColor(colorHtmls_, _colorIndexString));
                state_ = _stateString;
                return 0;
            }
            if (c == '\'')
            {
                AppendColored(builder_, c, GetColor(colorHtmls_, _colorIndexChar));
                state_ = _stateChar;
                return 0;
            }
            if (char.IsDigit(c) || (c == '.' && char.IsDigit(next)))
            {
                int end = ScanNumber(source_, index_);
                AppendColored(builder_, source_.Substring(index_, end - index_ + 1), GetColor(colorHtmls_, _colorIndexNumber));
                return end - index_;
            }
            if (char.IsLetter(c) || c == '_')
            {
                int end = ScanWord(source_, index_);
                string word = source_.Substring(index_, end - index_ + 1);
                int colorIndex = ClassifyWord(source_, word, end + 1);
                AppendColored(builder_, word, GetColor(colorHtmls_, colorIndex));
                return end - index_;
            }
            AppendEscaped(builder_, c);
            return 0;
        }

        private static int ClassifyWord(string source_, string word_, int afterWord_)
        {
            if (_basicTypes.Contains(word_)) return _colorIndexType;
            if (_keywords.Contains(word_)) return _colorIndexKeyword;
            if (IsFollowedByParen(source_, afterWord_)) return _colorIndexMethod;
            return char.IsUpper(word_[0]) ? _colorIndexType : _colorIndexField;
        }

        private static bool IsFollowedByParen(string source_, int start_)
        {
            int i = start_;
            while (i < source_.Length && char.IsWhiteSpace(source_[i])) i++;
            return i < source_.Length && source_[i] == '(';
        }

        private static int ScanNumber(string source_, int start_)
        {
            int i = start_;
            if (source_[i] == '0' && i + 1 < source_.Length && (source_[i + 1] == 'x' || source_[i + 1] == 'X'))
            {
                i += 2;
                while (i < source_.Length && (Uri.IsHexDigit(source_[i]) || source_[i] == '_')) i++;
                return i - 1;
            }
            while (i < source_.Length && (char.IsDigit(source_[i]) || source_[i] == '_')) i++;
            if (i < source_.Length && source_[i] == '.')
            {
                i++;
                while (i < source_.Length && char.IsDigit(source_[i])) i++;
            }
            if (i < source_.Length && (source_[i] == 'e' || source_[i] == 'E'))
            {
                i++;
                if (i < source_.Length && (source_[i] == '+' || source_[i] == '-')) i++;
                while (i < source_.Length && char.IsDigit(source_[i])) i++;
            }
            if (i < source_.Length && _numberSuffixes.IndexOf(source_[i]) >= 0) i++;
            return i - 1;
        }

        private static int ScanWord(string source_, int start_)
        {
            int i = start_ + 1;
            while (i < source_.Length && (char.IsLetterOrDigit(source_[i]) || source_[i] == '_')) i++;
            return i - 1;
        }

        private static string GetColor(string[] colorHtmls_, int index_)
            => colorHtmls_ != null && index_ >= 0 && index_ < colorHtmls_.Length ? colorHtmls_[index_] : _fallbackColor;

        private static void AppendColored(StringBuilder builder_, char c_, string color_)
            => AppendColored(builder_, c_.ToString(), color_);

        private static void AppendColored(StringBuilder builder_, string text_, string color_)
        {
            builder_.Append("<color=").Append(color_).Append('>');
            foreach (char c in text_) AppendEscaped(builder_, c);
            builder_.Append("</color>");
        }

        private static void AppendEscaped(StringBuilder builder_, char c_)
        {
            switch (c_)
            {
                case '<': builder_.Append("&lt;"); break;
                case '>': builder_.Append("&gt;"); break;
                case '&': builder_.Append("&amp;"); break;
                default: builder_.Append(c_); break;
            }
        }
    }
}
