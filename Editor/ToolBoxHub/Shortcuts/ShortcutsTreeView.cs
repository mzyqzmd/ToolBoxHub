using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace ToolBoxHub.Shortcuts
{
    /// <summary>快捷键列表：按分类折叠分组，三列显示功能名、按键与官方 ID，支持行内收藏与已改键角标。</summary>
    public sealed class ShortcutsTreeView : TreeView
    {
        private const int _nameColumn = 0;
        private const int _keyColumn = 1;
        private const int _idColumn = 2;
        private const int _groupIdOffset = 1000000;
        private const float _favoriteToggleWidth = 16f;
        private const float _childIndent = 14f;
        private const float _badgeWidth = 58f;
        private const float _keyColumnWidth = 150f;
        private const float _minKeyColumnWidth = 90f;
        private const float _minNameColumnWidth = 120f;
        private const float _minIdColumnWidth = 80f;
        private const float _scrollbarReserve = 20f;
        private const string _favoriteGroupName = "收藏";
        private const int _favoriteGroupOrder = -1;

        private static GUIStyle _keyStyle;
        private static GUIStyle _idStyle;

        private readonly Dictionary<int, ShortcutEntry> _entriesById = new();
        private readonly Dictionary<int, string> _groupsById = new();
        private List<ShortcutEntry> _entries = new();
        private float _lastAppliedWidth = -1f;

        public event Action<ShortcutEntry> FavoriteToggleRequested;

        public ShortcutsTreeView(TreeViewState state_, MultiColumnHeaderState headerState_) : base(state_, new MultiColumnHeader(headerState_))
        {
            showAlternatingRowBackgrounds = true;
            rowHeight = 20f;
            multiColumnHeader.sortingChanged += _ => Reload();
        }

        #region 列定义
        public static MultiColumnHeaderState CreateHeaderState() => new MultiColumnHeaderState(new[]
        {
            new MultiColumnHeaderState.Column
            {
                headerContent = new GUIContent("功能"),
                width = 240f,
                minWidth = _minNameColumnWidth,
                autoResize = true,
                canSort = true
            },
            new MultiColumnHeaderState.Column
            {
                headerContent = new GUIContent("按键"),
                width = _keyColumnWidth,
                minWidth = _minKeyColumnWidth,
                autoResize = false,
                canSort = true
            },
            new MultiColumnHeaderState.Column
            {
                headerContent = new GUIContent("官方 ID"),
                width = 220f,
                minWidth = _minIdColumnWidth,
                autoResize = true,
                canSort = true
            }
        });
        #endregion

        #region 数据刷新
        /// <summary>替换列表内容并重载；expandAll_ 为 true 时展开全部分组。</summary>
        public void SetEntries(List<ShortcutEntry> entries_, bool expandAll_)
        {
            _entries = entries_;
            Reload();
            if (expandAll_) ExpandAll();
        }
        #endregion

        protected override TreeViewItem BuildRoot()
        {
            var root = new TreeViewItem { id = 0, depth = -1, displayName = "Root" };
            var rows = new List<TreeViewItem>();
            _entriesById.Clear();
            _groupsById.Clear();
            int entryId = 1;
            foreach (var group in BuildGroups())
            {
                int groupId = _groupIdOffset + rows.Count;
                _groupsById[groupId] = group.Name;
                rows.Add(new TreeViewItem { id = groupId, depth = 0, displayName = $"{group.Name}（{group.Items.Count}）" });
                foreach (ShortcutEntry entry in group.Items)
                {
                    _entriesById[entryId] = entry;
                    rows.Add(new TreeViewItem { id = entryId, depth = 1, displayName = entry.displayName });
                    entryId++;
                }
            }
            SetupParentsAndChildrenFromDepths(root, rows);
            return root;
        }

        protected override void RowGUI(RowGUIArgs args_)
        {
            if (_groupsById.ContainsKey(args_.item.id))
            {
                base.RowGUI(args_);
                return;
            }
            if (!_entriesById.TryGetValue(args_.item.id, out ShortcutEntry entry)) return;
            for (int i = 0; i < args_.GetNumVisibleColumns(); i++)
            {
                Rect cell = args_.GetCellRect(i);
                switch (args_.GetColumn(i))
                {
                    case _nameColumn:
                        DrawNameCell(cell, entry);
                        break;
                    case _keyColumn:
                        EditorGUI.LabelField(Inset(cell), entry.bindingText, KeyStyle);
                        break;
                    case _idColumn:
                        EditorGUI.LabelField(Inset(cell), entry.englishName, IdStyle);
                        break;
                }
            }
        }

        protected override bool CanMultiSelect(TreeViewItem item_) => false;

        public override void OnGUI(Rect rect_)
        {
            float width = rect_.width - _scrollbarReserve;
            if (!Mathf.Approximately(width, _lastAppliedWidth))
            {
                ApplyAvailableWidth(width);
                _lastAppliedWidth = width;
            }
            base.OnGUI(rect_);
        }

        private List<(string Name, int Order, List<ShortcutEntry> Items)> BuildGroups()
        {
            var favorites = new List<ShortcutEntry>();
            var byCategory = new Dictionary<string, (int Order, List<ShortcutEntry> Items)>(StringComparer.Ordinal);
            foreach (ShortcutEntry entry in _entries)
            {
                if (ShortcutsFavorites.IsFavorite(entry.id)) favorites.Add(entry);
                if (!byCategory.TryGetValue(entry.categoryName, out var bucket))
                {
                    bucket = (entry.categoryOrder, new List<ShortcutEntry>());
                    byCategory[entry.categoryName] = bucket;
                }
                bucket.Items.Add(entry);
            }
            var groups = new List<(string Name, int Order, List<ShortcutEntry> Items)>();
            if (favorites.Count > 0) groups.Add((_favoriteGroupName, _favoriteGroupOrder, SortItems(favorites)));
            foreach (var pair in byCategory) groups.Add((pair.Key, pair.Value.Order, SortItems(pair.Value.Items)));
            groups.Sort(CompareGroups);
            return groups;
        }

        private List<ShortcutEntry> SortItems(List<ShortcutEntry> items_)
        {
            int column = multiColumnHeader.sortedColumnIndex;
            if (column < 0 || items_.Count < 2) return items_;
            bool ascending = multiColumnHeader.IsSortedAscending(column);
            items_.Sort((a_, b_) => CompareByColumn(a_, b_, column) * (ascending ? 1 : -1));
            return items_;
        }

        private static int CompareByColumn(ShortcutEntry a_, ShortcutEntry b_, int column_) => column_ switch
        {
            _nameColumn => string.Compare(a_.displayName, b_.displayName, StringComparison.OrdinalIgnoreCase),
            _keyColumn => string.Compare(a_.bindingText, b_.bindingText, StringComparison.OrdinalIgnoreCase),
            _idColumn => string.Compare(a_.englishName, b_.englishName, StringComparison.OrdinalIgnoreCase),
            _ => 0
        };

        private static int CompareGroups((string Name, int Order, List<ShortcutEntry> Items) a_, (string Name, int Order, List<ShortcutEntry> Items) b_) =>
            a_.Order != b_.Order ? a_.Order.CompareTo(b_.Order) : string.Compare(a_.Name, b_.Name, StringComparison.Ordinal);

        private void DrawNameCell(Rect cell_, ShortcutEntry entry_)
        {
            Rect toggleRect = new Rect(cell_.x + _childIndent, cell_.y + 2f, _favoriteToggleWidth, cell_.height - 4f);
            bool favorite = ShortcutsFavorites.IsFavorite(entry_.id);
            bool now = EditorGUI.Toggle(toggleRect, favorite);
            if (now != favorite) FavoriteToggleRequested?.Invoke(entry_);
            float badgeWidth = entry_.isOverridden ? _badgeWidth : 0f;
            float labelX = toggleRect.xMax + 4f;
            Rect labelRect = new Rect(labelX, cell_.y + 1f, Mathf.Max(0f, cell_.xMax - labelX - badgeWidth - 4f), cell_.height - 2f);
            EditorGUI.LabelField(labelRect, entry_.displayName);
            if (!entry_.isOverridden) return;
            Rect badgeRect = new Rect(cell_.xMax - badgeWidth - 2f, cell_.y + 1f, badgeWidth, cell_.height - 2f);
            EditorGUI.LabelField(badgeRect, "已自定义", EditorStyles.centeredGreyMiniLabel);
        }

        private void ApplyAvailableWidth(float availableWidth_)
        {
            if (availableWidth_ <= 0f) return;
            MultiColumnHeaderState.Column[] columns = multiColumnHeader.state.columns;
            float keyWidth = Mathf.Clamp(availableWidth_ * 0.28f, _minKeyColumnWidth, _keyColumnWidth);
            float rest = Mathf.Max(0f, availableWidth_ - keyWidth);
            float nameWidth = rest * 0.5f;
            columns[_nameColumn].width = nameWidth;
            columns[_keyColumn].width = keyWidth;
            columns[_idColumn].width = rest - nameWidth;
            columns[_nameColumn].minWidth = Mathf.Min(_minNameColumnWidth, nameWidth);
            columns[_keyColumn].minWidth = keyWidth;
            columns[_idColumn].minWidth = Mathf.Min(_minIdColumnWidth, rest - nameWidth);
        }

        private static GUIStyle KeyStyle => _keyStyle ??= CreateKeyStyle();

        private static GUIStyle IdStyle => _idStyle ??= CreateIdStyle();

        private static GUIStyle CreateKeyStyle()
        {
            var style = new GUIStyle(EditorStyles.label);
            if (EditorGUIUtility.Load("Fonts/RobotoMono/RobotoMono-Regular.ttf") is Font font) style.font = font;
            return style;
        }

        private static GUIStyle CreateIdStyle()
        {
            var style = new GUIStyle(EditorStyles.miniLabel);
            style.normal.textColor = new Color(0.6f, 0.6f, 0.6f);
            return style;
        }

        private static Rect Inset(Rect rect_) => new Rect(rect_.x + 2f, rect_.y + 1f, rect_.width - 4f, rect_.height - 2f);
    }
}
