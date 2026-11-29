using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace ToolBoxHub.PlayerPrefsEditor
{
    /// <summary>
    /// PlayerPrefs Editor 窗口：扫描、新增、编辑与删除本地 PlayerPrefs 参数。
    /// </summary>
    public sealed class PlayerPrefsEditorWindow : EditorWindow
    {
        private const float _minWindowWidth = 640f;

        [SerializeField] private TreeViewState _treeViewState;
        [SerializeField] private MultiColumnHeaderState _headerState;

        private List<PlayerPrefsEntry> _entries = new();
        private PlayerPrefsTreeView _tree;
        private float _availableWidth;
        private string _newKey = string.Empty;
        private EPlayerPrefsValueType _newType = EPlayerPrefsValueType.Int;
        private string _newValue = string.Empty;
        private string _status = string.Empty;
        private bool _statusIsError;
        private bool _needsRefresh;

        #region 窗口生命周期
        private void OnEnable()
        {
            minSize = new Vector2(_minWindowWidth, 320f);
            Initialize();
        }

        private void OnDisable() => UnsubscribeTree();

        private void OnDestroy() => UnsubscribeTree();

        private void OnGUI() => DrawContent();

        public void Initialize()
        {
            UnsubscribeTree();
            _needsRefresh = true;
        }
        #endregion

        #region 绘制
        public void DrawContent(float availableWidth_ = -1f)
        {
            _availableWidth = availableWidth_;
            EnsureTree();
            if (_needsRefresh) Refresh("已加载 PlayerPrefs 参数。");
            DrawPlatformNotice();
            EditorGUILayout.Space(4);
            DrawToolbar();
            EditorGUILayout.Space(4);
            DrawNewEntry();
            EditorGUILayout.Space(6);
            DrawList();
            EditorGUILayout.Space(4);
            DrawFooter();
        }

        private void EnsureTree()
        {
            if (_tree != null) return;
            _treeViewState ??= new TreeViewState();
            if (_headerState == null || _headerState.columns.Length != 4) _headerState = PlayerPrefsTreeView.CreateHeaderState();
            _tree = new PlayerPrefsTreeView(_treeViewState, _headerState);
            _tree.ApplyRequested += ApplyEntry;
            _tree.DeleteRequested += DeleteEntry;
        }

        private void DrawPlatformNotice()
        {
            if (!PlayerPrefsRegistryReader.IsSupported)
                EditorGUILayout.HelpBox("仅支持 Windows 编辑器；其他平台不提供枚举与写入。", MessageType.Warning);
        }

        private void DrawToolbar()
        {
            bool interactable = PlayerPrefsRegistryReader.IsSupported;
            float width = GetDrawWidth();
            float countWidth = Mathf.Min(56f, width * 0.16f);
            float buttonWidth = Mathf.Max(64f, Mathf.Min(180f, width - countWidth - 8f));
            string label = buttonWidth < 140f ? "刷新" : "刷新（丢弃未应用修改）";
            GUI.enabled = interactable;
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(label, GUILayout.Width(buttonWidth))) Refresh("已刷新，未应用的修改已丢弃。");
            EditorGUILayout.LabelField($"{_entries.Count} 项", EditorStyles.miniLabel, GUILayout.Width(countWidth));
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            GUI.enabled = true;
        }

        private void DrawNewEntry()
        {
            bool interactable = PlayerPrefsRegistryReader.IsSupported;
            float width = GetDrawWidth();
            float labelWidth = Mathf.Min(40f, width * 0.1f);
            float typeWidth = Mathf.Min(80f, width * 0.2f);
            float addWidth = Mathf.Min(60f, width * 0.15f);
            float valueWidth = Mathf.Min(80f, width * 0.2f);
            float keyWidth = Mathf.Max(24f, width - labelWidth - typeWidth - addWidth - valueWidth - 8f);
            GUI.enabled = interactable;
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("新增", EditorStyles.boldLabel, GUILayout.Width(labelWidth));
            _newKey = EditorGUILayout.TextField(_newKey, GUILayout.Width(keyWidth));
            _newType = (EPlayerPrefsValueType)EditorGUILayout.EnumPopup(_newType, GUILayout.Width(typeWidth));
            _newValue = EditorGUILayout.TextField(_newValue, GUILayout.Width(valueWidth));
            bool canAdd = !string.IsNullOrWhiteSpace(_newKey) && !_newKey.StartsWith("unity.", StringComparison.OrdinalIgnoreCase);
            if (GUILayout.Button("新增", GUILayout.Width(addWidth)) && canAdd) AddEntry();
            EditorGUILayout.EndHorizontal();
            GUI.enabled = true;
        }

        private void DrawList()
        {
            Rect rect = GUILayoutUtility.GetRect(0f, 240f, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0), GUILayout.MinHeight(160f));
            EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.08f));
            _tree?.OnGUI(rect);
        }

        private void DrawFooter()
        {
            Color previous = GUI.color;
            GUI.color = _statusIsError ? new Color(0.94f, 0.32f, 0.32f) : Color.white;
            EditorGUILayout.LabelField(_status, EditorStyles.boldLabel, GUILayout.MinWidth(0));
            GUI.color = previous;
        }

        private float GetDrawWidth() => _availableWidth >= 0f ? _availableWidth : EditorGUIUtility.currentViewWidth - 32f;
        #endregion

        #region 操作
        private void Refresh(string message_)
        {
            _needsRefresh = false;
            _entries = PlayerPrefsEditorCommands.Scan(out string error);
            if (string.IsNullOrEmpty(error)) SetStatus(message_, false);
            else SetStatus(error, true);
            _tree?.SetEntries(_entries, PlayerPrefsRegistryReader.IsSupported);
        }

        private void AddEntry()
        {
            if (!PlayerPrefsEditorCommands.TryAdd(_newKey, _newType, _newValue, out _, out string error))
            {
                SetStatus(error, true);
                return;
            }
            string addedKey = _newKey;
            _newKey = string.Empty;
            _newValue = string.Empty;
            Refresh($"已新增键 \"{addedKey}\"。");
        }

        private void ApplyEntry(PlayerPrefsEntry entry_)
        {
            if (!PlayerPrefsEditorCommands.TryApply(entry_, out string error))
            {
                SetStatus(error, true);
                return;
            }
            SetStatus($"已保存 \"{entry_.key}\"。", false);
        }

        private void DeleteEntry(PlayerPrefsEntry entry_)
        {
            if (!EditorUtility.DisplayDialog("删除 PlayerPrefs 键", $"确定删除 \"{entry_.key}\"？此操作不可撤销。", "删除", "取消")) return;
            PlayerPrefsEditorCommands.Delete(entry_.key);
            Refresh($"已删除 \"{entry_.key}\"。");
        }

        private void SetStatus(string message_, bool isError_)
        {
            _status = message_;
            _statusIsError = isError_;
        }

        private void UnsubscribeTree()
        {
            if (_tree == null) return;
            _tree.ApplyRequested -= ApplyEntry;
            _tree.DeleteRequested -= DeleteEntry;
            _tree = null;
        }
        #endregion
    }
}
