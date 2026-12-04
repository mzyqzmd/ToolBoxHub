using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace ToolBoxHub.Shortcuts
{
    /// <summary>
    /// 快捷键速查面板页：分类折叠列表、按快捷键或功能名称搜索与收藏置顶；只读，不提供改键。
    /// </summary>
    public sealed class ShortcutsWindow : EditorWindow
    {
        private const float _treeHeight = 460f;
        private const float _treeMinHeight = 200f;
        private const float _officialButtonWidth = 150f;

        private static readonly string[] _modeLabels = { "按快捷键", "按功能名称" };

        [SerializeField] private TreeViewState _treeViewState;
        [SerializeField] private MultiColumnHeaderState _headerState;

        private ShortcutsTreeView _tree;
        private List<ShortcutEntry> _entries = new();
        private List<ShortcutEntry> _filtered = new();
        private string _searchText = string.Empty;
        private EShortcutSearchMode _searchMode = EShortcutSearchMode.ByKey;
        private string _appliedSearch;
        private EShortcutSearchMode _appliedMode;
        private bool _filterDirty = true;
        private bool _subscribed;
        private float _availableWidth;

        private void OnEnable() => Initialize();

        private void OnDisable() => Unsubscribe();

        private void OnDestroy() => Unsubscribe();

        private void OnGUI() => DrawContent();

        #region 面板绘制
        /// <summary>订阅收藏变化，并强制下次绘制时重建快照。</summary>
        public void Initialize()
        {
            Unsubscribe();
            _subscribed = true;
            ShortcutsFavorites.Changed += OnExternalChanged;
            ShortcutsCommands.MarkDirty();
            _filterDirty = true;
        }

        public void DrawContent(float availableWidth_ = -1f)
        {
            _availableWidth = availableWidth_;
            EnsureTree();
            List<ShortcutEntry> snapshot = ShortcutsCommands.GetSnapshot();
            if (!ReferenceEquals(snapshot, _entries))
            {
                _entries = snapshot;
                _filterDirty = true;
            }
            DrawToolbar();
            EditorGUILayout.Space(4);
            ApplyFilterIfNeeded();
            DrawList();
            DrawFooter();
        }
        #endregion

        #region 顶栏与列表绘制
        private void DrawToolbar()
        {
            float width = GetDrawWidth();
            float modeWidth = Mathf.Clamp(width * 0.3f, 120f, 190f);
            float buttonWidth = Mathf.Clamp(width * 0.3f, 110f, _officialButtonWidth);
            EditorGUILayout.BeginHorizontal();
            _searchText = EditorGUILayout.TextField(_searchText, GUILayout.MinWidth(0));
            _searchMode = (EShortcutSearchMode)GUILayout.Toolbar((int)_searchMode, _modeLabels, EditorStyles.toolbarButton, GUILayout.Width(modeWidth));
            if (GUILayout.Button("打开官方快捷键窗口", EditorStyles.toolbarButton, GUILayout.Width(buttonWidth)))
                ShortcutsCommands.OpenOfficialShortcutsWindow();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawList()
        {
            Rect rect = GUILayoutUtility.GetRect(0f, _treeHeight, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0), GUILayout.MinHeight(_treeMinHeight));
            EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.08f));
            _tree?.OnGUI(rect);
        }

        private void DrawFooter()
        {
            EditorGUILayout.LabelField($"显示 {_filtered.Count} / {_entries.Count} 条", EditorStyles.miniLabel);
            if (ShortcutsCommands.UnavailableCount > 0)
                EditorGUILayout.HelpBox($"有 {ShortcutsCommands.UnavailableCount} 条在当前 Unity 版本不可用（中文名表待维护）。", MessageType.Warning);
        }
        #endregion

        #region 过滤与列表
        private void EnsureTree()
        {
            if (_tree != null) return;
            _treeViewState ??= new TreeViewState();
            if (_headerState == null || _headerState.columns.Length != 3) _headerState = ShortcutsTreeView.CreateHeaderState();
            _tree = new ShortcutsTreeView(_treeViewState, _headerState);
            _tree.FavoriteToggleRequested += OnFavoriteToggleRequested;
        }

        private void ApplyFilterIfNeeded()
        {
            if (!_filterDirty && _appliedSearch == _searchText && _appliedMode == _searchMode) return;
            _filterDirty = false;
            _appliedSearch = _searchText;
            _appliedMode = _searchMode;
            _filtered = ShortcutsCommands.Filter(_entries, _searchText, _searchMode);
            _tree?.SetEntries(_filtered, true);
        }

        private void OnFavoriteToggleRequested(ShortcutEntry entry_)
        {
            ShortcutsFavorites.Toggle(entry_.id);
            _filterDirty = true;
            foreach (EditorWindow window in Resources.FindObjectsOfTypeAll<EditorWindow>()) window.Repaint();
        }

        private void OnExternalChanged() => _filterDirty = true;

        private void Unsubscribe()
        {
            if (_subscribed)
            {
                _subscribed = false;
                ShortcutsFavorites.Changed -= OnExternalChanged;
            }
            if (_tree == null) return;
            _tree.FavoriteToggleRequested -= OnFavoriteToggleRequested;
            _tree = null;
        }

        private float GetDrawWidth() => _availableWidth >= 0f ? _availableWidth : EditorGUIUtility.currentViewWidth - 32f;
        #endregion
    }
}
