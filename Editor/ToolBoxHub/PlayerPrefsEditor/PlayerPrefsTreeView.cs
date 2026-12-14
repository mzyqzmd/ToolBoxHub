using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace ToolBoxHub.PlayerPrefsEditor
{
    /// <summary>PlayerPrefs 多列表格：列宽自适应、表头排序、持久行顺序与行内编辑草稿。</summary>
    public sealed class PlayerPrefsTreeView : TreeView
    {
        private const string _orderPrefKey = "ToolBoxHub.PlayerPrefsEditor.RowOrder";
        private const int _keyColumn = 0;
        private const int _typeColumn = 1;
        private const int _valueColumn = 2;
        private const int _actionColumn = 3;

        private const float _typeColumnWidth = 64f;
        private const float _actionColumnWidth = 114f;
        private const float _minKeyColumnWidth = 120f;
        private const float _minValueColumnWidth = 80f;
        private const float _scrollbarReserve = 20f;
        private const float _dragHandleWidth = 16f;

        private List<PlayerPrefsEntry> _entries = new();
        private readonly List<string> _displayKeys = new();
        private readonly Dictionary<int, PlayerPrefsEntry> _entriesById = new();
        private float _lastAppliedWidth = -1f;
        private int _draggingId = -1;
        private int _dropIndex = -1;
        private bool _manualOrderActive;
        private bool _interactable;

        public event Action<PlayerPrefsEntry> ApplyRequested;
        public event Action<PlayerPrefsEntry> DeleteRequested;

        public PlayerPrefsTreeView(TreeViewState state_, MultiColumnHeaderState headerState_) : base(state_, new MultiColumnHeader(headerState_))
        {
            showAlternatingRowBackgrounds = true;
            rowHeight = 20f;
            multiColumnHeader.sortingChanged += header_ =>
            {
                _manualOrderActive = false;
                Reload();
            };
        }

        #region 列定义
        public static MultiColumnHeaderState CreateHeaderState() => new MultiColumnHeaderState(new[]
        {
            new MultiColumnHeaderState.Column
            {
                headerContent = new GUIContent("键名"),
                width = 220f,
                minWidth = _minKeyColumnWidth,
                autoResize = true,
                canSort = true
            },
            new MultiColumnHeaderState.Column
            {
                headerContent = new GUIContent("类型"),
                width = _typeColumnWidth,
                minWidth = _typeColumnWidth,
                autoResize = false,
                canSort = true
            },
            new MultiColumnHeaderState.Column
            {
                headerContent = new GUIContent("值"),
                width = 240f,
                minWidth = _minValueColumnWidth,
                autoResize = true,
                canSort = true
            },
            new MultiColumnHeaderState.Column
            {
                headerContent = new GUIContent("操作"),
                width = _actionColumnWidth,
                minWidth = _actionColumnWidth,
                autoResize = false,
                canSort = false
            }
        });
        #endregion

        #region 数据刷新
        public void SetEntries(List<PlayerPrefsEntry> entries_, bool interactable_)
        {
            _entries = entries_;
            _interactable = interactable_;
            ApplySavedOrder();
            Reload();
        }

        private void ApplySavedOrder()
        {
            List<string> saved = DecodeOrder(EditorPrefs.GetString(_orderPrefKey, string.Empty));
            if (saved.Count == 0) return;
            var byKey = new Dictionary<string, PlayerPrefsEntry>(StringComparer.Ordinal);
            foreach (var entry in _entries) byKey[entry.key] = entry;
            var ordered = new List<PlayerPrefsEntry>(_entries.Count);
            foreach (string key in saved)
                if (byKey.TryGetValue(key, out PlayerPrefsEntry entry))
                {
                    ordered.Add(entry);
                    byKey.Remove(key);
                }
            foreach (var entry in _entries)
                if (byKey.ContainsKey(entry.key)) ordered.Add(entry);
            _entries = ordered;
        }

        private void SaveOrder()
        {
            var parts = new string[_displayKeys.Count];
            for (int i = 0; i < _displayKeys.Count; i++) parts[i] = Uri.EscapeDataString(_displayKeys[i]);
            EditorPrefs.SetString(_orderPrefKey, string.Join("|", parts));
        }

        private static List<string> DecodeOrder(string value_)
        {
            var keys = new List<string>();
            if (string.IsNullOrEmpty(value_)) return keys;
            foreach (string part in value_.Split('|'))
                if (!string.IsNullOrEmpty(part)) keys.Add(Uri.UnescapeDataString(part));
            return keys;
        }

        private void ApplyAvailableWidth(float availableWidth_)
        {
            float width = availableWidth_;
            if (width <= 0f) return;
            MultiColumnHeaderState.Column[] columns = multiColumnHeader.state.columns;
            float typeWidth = Mathf.Max(24f, Mathf.Min(_typeColumnWidth, width * 0.16f));
            float actionWidth = Mathf.Max(24f, Mathf.Min(_actionColumnWidth, width * 0.24f));
            float rest = Mathf.Max(0f, width - typeWidth - actionWidth);
            float keyWidth = rest * 0.48f;
            float valueWidth = rest - keyWidth;
            columns[_keyColumn].width = keyWidth;
            columns[_typeColumn].width = typeWidth;
            columns[_valueColumn].width = valueWidth;
            columns[_actionColumn].width = actionWidth;
            columns[_keyColumn].minWidth = Mathf.Min(_minKeyColumnWidth, keyWidth);
            columns[_typeColumn].minWidth = typeWidth;
            columns[_valueColumn].minWidth = Mathf.Min(_minValueColumnWidth, valueWidth);
            columns[_actionColumn].minWidth = actionWidth;
        }
        #endregion

        #region TreeView 绘制
        public override void OnGUI(Rect rect_)
        {
            float width = rect_.width - _scrollbarReserve;
            if (!Mathf.Approximately(width, _lastAppliedWidth))
            {
                ApplyAvailableWidth(width);
                _lastAppliedWidth = width;
            }
            base.OnGUI(rect_);
            Event current = Event.current;
            if (_draggingId >= 0 && current.type == EventType.MouseUp)
            {
                FinishDrag();
                current.Use();
            }
        }

        protected override TreeViewItem BuildRoot()
        {
            var root = new TreeViewItem { id = 0, depth = -1, displayName = "Root" };
            var rows = new List<TreeViewItem>();
            _entriesById.Clear();
            for (int i = 0; i < _entries.Count; i++)
            {
                PlayerPrefsEntry entry = _entries[i];
                int id = i + 1;
                _entriesById[id] = entry;
                rows.Add(new TreeViewItem { id = id, depth = 0, displayName = entry.key });
            }
            SortRows(rows);
            _displayKeys.Clear();
            foreach (var row in rows) _displayKeys.Add(_entriesById[row.id].key);
            SetupParentsAndChildrenFromDepths(root, rows);
            return root;
        }

        protected override void RowGUI(RowGUIArgs args_)
        {
            if (!_entriesById.TryGetValue(args_.item.id, out PlayerPrefsEntry entry)) return;
            Event current = Event.current;
            for (int i = 0; i < args_.GetNumVisibleColumns(); i++)
            {
                int column = args_.GetColumn(i);
                Rect cell = args_.GetCellRect(i);
                switch (column)
                {
                    case _keyColumn:
                        DrawDragHandle(cell, args_, current);
                        EditorGUI.LabelField(new Rect(cell.x + _dragHandleWidth, cell.y + 1f, cell.width - _dragHandleWidth - 2f, cell.height - 2f), entry.key);
                        break;
                    case _typeColumn:
                        EditorGUI.LabelField(Inset(cell), entry.type.ToString());
                        break;
                    case _valueColumn:
                        entry.value = EditorGUI.TextField(Inset(cell), entry.value);
                        break;
                    case _actionColumn:
                        DrawActions(Inset(cell), entry);
                        break;
                }
            }
            if (_draggingId >= 0 && current.type == EventType.MouseDrag && args_.rowRect.Contains(new Vector2(args_.rowRect.x, current.mousePosition.y)))
            {
                _dropIndex = Mathf.Clamp(args_.row + (current.mousePosition.y > args_.rowRect.center.y ? 1 : 0), 0, _displayKeys.Count);
                current.Use();
                Repaint();
            }
            if (_draggingId < 0) return;
            if (_dropIndex == args_.row)
                EditorGUI.DrawRect(new Rect(args_.rowRect.x, args_.rowRect.y, args_.rowRect.width, 2f), new Color(0.17f, 0.55f, 0.85f));
            if (_dropIndex >= _displayKeys.Count && args_.row == _displayKeys.Count - 1)
                EditorGUI.DrawRect(new Rect(args_.rowRect.x, args_.rowRect.yMax - 2f, args_.rowRect.width, 2f), new Color(0.17f, 0.55f, 0.85f));
        }

        private void DrawDragHandle(Rect cell_, RowGUIArgs args_, Event current_)
        {
            Rect handle = new Rect(cell_.x, cell_.y + 1f, _dragHandleWidth, cell_.height - 2f);
            EditorGUI.LabelField(handle, "≡", EditorStyles.centeredGreyMiniLabel);
            if (current_.type == EventType.MouseDown && current_.button == 0 && handle.Contains(current_.mousePosition))
            {
                _draggingId = args_.item.id;
                _dropIndex = args_.row;
                current_.Use();
                Repaint();
            }
        }

        protected override bool CanMultiSelect(TreeViewItem item_) => false;

        private void SortRows(List<TreeViewItem> rows_)
        {
            if (_manualOrderActive) return;
            int column = multiColumnHeader.sortedColumnIndex;
            if (column < 0 || rows_.Count < 2) return;
            bool ascending = multiColumnHeader.IsSortedAscending(column);
            rows_.Sort((a_, b_) => Compare(a_, b_, column) * (ascending ? 1 : -1));
        }

        private int Compare(TreeViewItem a_, TreeViewItem b_, int column_)
        {
            if (!_entriesById.TryGetValue(a_.id, out PlayerPrefsEntry first) || !_entriesById.TryGetValue(b_.id, out PlayerPrefsEntry second)) return 0;
            return column_ switch
            {
                _keyColumn => string.Compare(first.key, second.key, StringComparison.OrdinalIgnoreCase),
                _typeColumn => string.Compare(first.type.ToString(), second.type.ToString(), StringComparison.OrdinalIgnoreCase),
                _valueColumn => string.Compare(first.value, second.value, StringComparison.OrdinalIgnoreCase),
                _ => 0
            };
        }

        private void FinishDrag()
        {
            if (_entriesById.TryGetValue(_draggingId, out PlayerPrefsEntry dragged) && _dropIndex >= 0)
            {
                int sourceIndex = _displayKeys.IndexOf(dragged.key);
                if (sourceIndex >= 0)
                {
                    _displayKeys.RemoveAt(sourceIndex);
                    int target = _dropIndex;
                    if (sourceIndex < target) target--;
                    _displayKeys.Insert(Mathf.Clamp(target, 0, _displayKeys.Count), dragged.key);
                    ReorderEntriesByDisplayKeys();
                    SaveOrder();
                    _manualOrderActive = true;
                }
            }
            _draggingId = -1;
            _dropIndex = -1;
            Reload();
        }

        private void ReorderEntriesByDisplayKeys()
        {
            var byKey = new Dictionary<string, PlayerPrefsEntry>(StringComparer.Ordinal);
            foreach (var entry in _entries) byKey[entry.key] = entry;
            var ordered = new List<PlayerPrefsEntry>(_entries.Count);
            foreach (string key in _displayKeys)
                if (byKey.TryGetValue(key, out PlayerPrefsEntry entry))
                {
                    ordered.Add(entry);
                    byKey.Remove(key);
                }
            foreach (var entry in _entries)
                if (byKey.ContainsKey(entry.key)) ordered.Add(entry);
            _entries = ordered;
        }

        private void DrawActions(Rect rect_, PlayerPrefsEntry entry_)
        {
            float buttonWidth = Mathf.Max(44f, (rect_.width - 4f) * 0.5f);
            Rect applyRect = new Rect(rect_.x, rect_.y, buttonWidth - 2f, rect_.height);
            Rect deleteRect = new Rect(rect_.x + buttonWidth + 2f, rect_.y, buttonWidth - 2f, rect_.height);
            using (new EditorGUI.DisabledGroupScope(!_interactable || !entry_.IsDirty))
                if (GUI.Button(applyRect, "应用")) ApplyRequested?.Invoke(entry_);
            using (new EditorGUI.DisabledGroupScope(!_interactable))
                if (GUI.Button(deleteRect, "删除")) DeleteRequested?.Invoke(entry_);
        }

        private static Rect Inset(Rect rect_) => new Rect(rect_.x + 2f, rect_.y + 1f, rect_.width - 4f, rect_.height - 2f);
        #endregion
    }
}
