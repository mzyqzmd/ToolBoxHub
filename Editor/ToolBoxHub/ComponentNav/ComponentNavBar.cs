using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ToolBoxHub.ComponentNav
{
    /// <summary>
    /// 组件导航条绘制：每个组件一枚胶囊按钮（箭头 + 图标 + 名称），收起时点击展开并跳到该组件，展开时点击只收起。
    /// 整条采用手动 Rect 布局，保证标题、搜索框、按钮与胶囊文字都在同一行内垂直居中。
    /// </summary>
    public static class ComponentNavBar
    {
        private const float _rowHeight = 18f;
        private const float _capsuleSpacing = 4f;
        private const float _lineSpacing = 2f;
        private const float _actionButtonWidth = 58f;
        private const float _removeButtonWidth = 96f;
        private const float _minSearchWidth = 50f;
        private const float _capsuleInnerPadding = 3f;
        private const float _arrowAdvance = 14f;
        private const float _iconAdvance = 18f;
        private const float _capsulePadding = 6f;
        private const float _glyphSize = 11f;
        private const int _triangleTextureSize = 16;

        private static readonly List<ComponentNavEntry> _entries = new();
        private static readonly List<ComponentNavEntry> _visibleEntries = new();
        private static readonly List<float> _capsuleWidths = new();
        private static readonly Dictionary<int, VisualElement> _elementMap = new();

        private static string _searchText = string.Empty;
        private static GUIStyle _capsuleStyle;
        private static GUIStyle _titleStyle;
        private static GUIStyle _actionStyle;
        private static GUIStyle _hintStyle;
        private static GUIStyle _nameStyle;
        private static GUIStyle _missingNameStyle;
        private static Texture2D _triangleRight;
        private static Texture2D _triangleDown;
        private static bool _cachedProSkin;

        #region 导航条绘制
        public static void Draw(EditorWindow inspector_)
        {
            var config = SO_ComponentNavConfig.Instance;
            if (!config.Enabled || inspector_ == null) return;
            if (!ComponentNavCommands.TryGetTracker(inspector_, out var tracker)) return;
            if (!ComponentNavCommands.TryGetScrollView(inspector_, out var scrollView)) return;
            CollectEntries(tracker, scrollView, config);
            if (_entries.Count == 0) return;

            EnsureStyles();
            CollectVisibleEntries();
            int lineCount = LayoutCapsules(Mathf.Max(80f, EditorGUIUtility.currentViewWidth - 16f));
            bool multiSelect = Selection.gameObjects.Length > 1;
            float height = _rowHeight + lineCount * (_rowHeight + _lineSpacing) + (multiSelect ? _rowHeight : 0f);
            Rect area = GUILayoutUtility.GetRect(0f, height, GUILayout.ExpandWidth(true));
            if (area.width <= 1f) return;

            DrawHeader(area, inspector_, tracker, config);
            DrawCapsules(area, inspector_, tracker, multiSelect);
        }
        #endregion

        private static void DrawHeader(Rect area_, EditorWindow inspector_, ActiveEditorTracker tracker_, SO_ComponentNavConfig config_)
        {
            var expandRect = new Rect(area_.xMax - _actionButtonWidth, area_.y, _actionButtonWidth, _rowHeight);
            var collapseRect = new Rect(expandRect.x - _capsuleSpacing - _actionButtonWidth, area_.y, _actionButtonWidth, _rowHeight);
            var removeRect = new Rect(collapseRect.x - _capsuleSpacing - _removeButtonWidth, area_.y, _removeButtonWidth, _rowHeight);
            var titleContent = new GUIContent($"组件导航 ({_entries.Count})");
            // 窄 Inspector 下优先保证按钮可用，标题按剩余空间裁切
            float titleWidth = Mathf.Min(_titleStyle.CalcSize(titleContent).x + 2f, Mathf.Max(0f, removeRect.x - _capsuleSpacing - area_.x));
            var titleRect = new Rect(area_.x, area_.y, titleWidth, _rowHeight);

            if (config_.EnableSearch)
            {
                float searchX = titleRect.xMax + _capsuleSpacing;
                float searchWidth = removeRect.x - _capsuleSpacing - searchX;
                if (searchWidth >= _minSearchWidth)
                    _searchText = EditorGUI.TextField(new Rect(searchX, area_.y, searchWidth, _rowHeight), _searchText, EditorStyles.toolbarSearchField);
            }

            GUI.Label(titleRect, titleContent, _titleStyle);
            if (GUI.Button(removeRect, "移除 Missing", _actionStyle))
                EditorApplication.delayCall += () => RemoveMissingDelayed(inspector_);
            if (GUI.Button(collapseRect, "全部折叠", _actionStyle))
            {
                ComponentNavCommands.CollapseAll(inspector_, tracker_);
                inspector_.Repaint();
            }
            if (GUI.Button(expandRect, "全部展开", _actionStyle))
            {
                ComponentNavCommands.ExpandAll(inspector_);
                inspector_.Repaint();
            }
        }

        private static void RemoveMissingDelayed(EditorWindow inspector_)
        {
            if (inspector_ == null) return;
            if (!ComponentNavCommands.TryGetTracker(inspector_, out var tracker)) return;
            MissingScriptRemover.RemoveFromInspector(inspector_, tracker);
        }

        private static void DrawCapsules(Rect area_, EditorWindow inspector_, ActiveEditorTracker tracker_, bool multiSelect_)
        {
            float y = area_.y + _rowHeight + _lineSpacing;
            if (_visibleEntries.Count == 0)
            {
                GUI.Label(new Rect(area_.x, y, area_.width, _rowHeight), "没有匹配的组件", _hintStyle);
                return;
            }

            float x = 0f;
            for (int i = 0; i < _visibleEntries.Count; i++)
            {
                float width = _capsuleWidths[i];
                if (x > 0f && x + width > area_.width)
                {
                    x = 0f;
                    y += _rowHeight + _lineSpacing;
                }
                DrawCapsule(new Rect(area_.x + x, y, width, _rowHeight), _visibleEntries[i], inspector_, tracker_);
                x += width + _capsuleSpacing;
            }

            if (multiSelect_)
                GUI.Label(new Rect(area_.x, y + _rowHeight + _lineSpacing, area_.width, _rowHeight),
                    $"多选 {Selection.gameObjects.Length} 个物体：折叠/展开对全部生效", _hintStyle);
        }

        private static void DrawCapsule(Rect rect_, ComponentNavEntry entry_, EditorWindow inspector_, ActiveEditorTracker tracker_)
        {
            var nameStyle = entry_.isMissingScript ? _missingNameStyle : _nameStyle;
            if (GUI.Button(rect_, GUIContent.none, _capsuleStyle)) OnCapsuleClicked(inspector_, tracker_, entry_);

            float glyphY = rect_.y + (rect_.height - _glyphSize) * 0.5f;
            float x = rect_.x + _capsuleInnerPadding;
            Color previousColor = GUI.color;
            GUI.color = nameStyle.normal.textColor;
            GUI.DrawTexture(new Rect(x, glyphY, _glyphSize, _glyphSize), GetTriangleTexture(entry_.isExpanded), ScaleMode.StretchToFill, true);
            GUI.color = previousColor;
            x += _arrowAdvance;

            if (entry_.icon != null)
            {
                GUI.DrawTexture(new Rect(x, rect_.y + (rect_.height - 14f) * 0.5f, 14f, 14f), entry_.icon, ScaleMode.ScaleToFit, true);
                x += _iconAdvance;
            }
            GUI.Label(new Rect(x, rect_.y, Mathf.Max(0f, rect_.xMax - x - _capsuleInnerPadding), rect_.height), entry_.displayName, nameStyle);
        }

        private static void OnCapsuleClicked(EditorWindow inspector_, ActiveEditorTracker tracker_, ComponentNavEntry entry_)
        {
            if (entry_.isExpanded)
            {
                ComponentNavCommands.SetExpanded(inspector_, tracker_, entry_.editorIndex, false);
                inspector_.Repaint();
                return;
            }
            ComponentNavCommands.SetExpanded(inspector_, tracker_, entry_.editorIndex, true);
            ComponentNavCommands.ScrollToComponent(inspector_, entry_.editorIndex);
            inspector_.Repaint();
        }

        private static int LayoutCapsules(float availableWidth_)
        {
            _capsuleWidths.Clear();
            float x = 0f;
            int lineCount = 1;
            for (int i = 0; i < _visibleEntries.Count; i++)
            {
                float width = CalcCapsuleWidth(_visibleEntries[i]);
                _capsuleWidths.Add(width);
                if (x > 0f && x + width > availableWidth_)
                {
                    x = 0f;
                    lineCount++;
                }
                x += width + _capsuleSpacing;
            }
            return lineCount;
        }

        private static float CalcCapsuleWidth(ComponentNavEntry entry_)
        {
            var style = entry_.isMissingScript ? _missingNameStyle : _nameStyle;
            float textWidth = style.CalcSize(new GUIContent(entry_.displayName)).x;
            return _capsuleInnerPadding + _arrowAdvance + (entry_.icon != null ? _iconAdvance : 0f) + textWidth + _capsulePadding;
        }

        private static void CollectVisibleEntries()
        {
            _visibleEntries.Clear();
            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (string.IsNullOrEmpty(_searchText) || entry.displayName.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0)
                    _visibleEntries.Add(entry);
            }
        }

        private static void CollectEntries(ActiveEditorTracker tracker_, ScrollView scrollView_, SO_ComponentNavConfig config_)
        {
            _entries.Clear();
            _elementMap.Clear();
            ComponentNavCommands.CollectEditorElements(scrollView_, _elementMap);
            var editors = tracker_.activeEditors;
            if (editors == null) return;
            for (int i = 0; i < editors.Length; i++)
            {
                var editor = editors[i];
                if (editor == null) continue;
                if (editor.target == null)
                {
                    _entries.Add(CreateEntry(i, "Missing Script", ComponentNavCommands.GetMissingScriptIcon(), true, null));
                    continue;
                }
                if (editor.target is not Component component) continue;
                if (!config_.ShowTransform && component is Transform) continue;
                _entries.Add(CreateEntry(i, ObjectNames.NicifyVariableName(component.GetType().Name), ComponentNavCommands.GetComponentIcon(component), false, component));
            }
        }

        private static ComponentNavEntry CreateEntry(int editorIndex_, string displayName_, Texture icon_, bool isMissingScript_, Component component_)
        {
            _elementMap.TryGetValue(editorIndex_, out var element);
            return new ComponentNavEntry
            {
                editorIndex = editorIndex_,
                displayName = displayName_,
                icon = icon_,
                isExpanded = ComponentNavCommands.IsExpanded(element),
                isMissingScript = isMissingScript_,
                component = component_
            };
        }

        private static Texture2D GetTriangleTexture(bool expanded_)
        {
            var cached = expanded_ ? _triangleDown : _triangleRight;
            if (cached) return cached;
            cached = CreateTriangleTexture(expanded_);
            if (expanded_) _triangleDown = cached;
            else _triangleRight = cached;
            return cached;
        }

        private static Texture2D CreateTriangleTexture(bool expanded_)
        {
            int size = _triangleTextureSize;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear
            };
            Vector2 a = expanded_ ? new Vector2(0.12f, 0.78f) : new Vector2(0.22f, 0.12f);
            Vector2 b = expanded_ ? new Vector2(0.88f, 0.78f) : new Vector2(0.22f, 0.88f);
            Vector2 c = expanded_ ? new Vector2(0.5f, 0.16f) : new Vector2(0.84f, 0.5f);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var point = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(TriangleCoverage(point, a, b, c) * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static float TriangleCoverage(Vector2 point_, Vector2 a_, Vector2 b_, Vector2 c_)
        {
            int hits = 0;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var sample = point_ + new Vector2((i + 0.5f) / 3f, (j + 0.5f) / 3f) / _triangleTextureSize;
                    if (IsInsideTriangle(sample, a_, b_, c_)) hits++;
                }
            return hits / 9f;
        }

        private static bool IsInsideTriangle(Vector2 point_, Vector2 a_, Vector2 b_, Vector2 c_)
        {
            float d1 = Cross(b_ - a_, point_ - a_);
            float d2 = Cross(c_ - b_, point_ - b_);
            float d3 = Cross(a_ - c_, point_ - c_);
            bool hasNegative = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPositive = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNegative && hasPositive);
        }

        private static float Cross(Vector2 a_, Vector2 b_) => a_.x * b_.y - a_.y * b_.x;

        private static void EnsureStyles()
        {
            if (_capsuleStyle != null && _cachedProSkin == EditorGUIUtility.isProSkin) return;
            _cachedProSkin = EditorGUIUtility.isProSkin;
            _capsuleStyle = new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0) };
            _titleStyle = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleLeft };
            _actionStyle = new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset(2, 2, 0, 0) };
            _hintStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleLeft };
            _nameStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0) };
            _missingNameStyle = new GUIStyle(_nameStyle);
            _missingNameStyle.normal.textColor = new Color(0.95f, 0.6f, 0.2f);
        }
    }
}
