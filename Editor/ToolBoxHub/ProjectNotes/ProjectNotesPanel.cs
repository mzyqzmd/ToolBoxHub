using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.ProjectNotes
{
    /// <summary>
    /// 项目笔记面板：左侧管理筛选与列表，右侧编辑笔记详情或管理标签。
    /// </summary>
    public class ProjectNotesPanel
    {
        private const float _leftWidth = 240f;
        private const double _saveDelay = 0.2;
        private const string _savedStatus = "已保存";
        private const string _savingStatus = "保存中…";
        private const string _failedStatus = "保存失败";
        private const string _titleControl = "ProjectNotesTitle";
        private const string _newTagControl = "ProjectNotesNewTag";

        private readonly HashSet<string> _selectedTags = new();
        private readonly HashSet<ProjectNoteEntry> _selectedNotes = new();
        private readonly Dictionary<string, string> _renameEdits = new();

        private SO_ProjectNotesData _data;
        private ProjectNoteEntry _selectedNote;
        private Vector2 _leftScroll;
        private Vector2 _rightScroll;
        private int _batchTagIndex;
        private int _lastSelectedIndex = -1;
        private string _newTagName = string.Empty;
        private string _activeRenameTag;
        private string _saveStatus = _savedStatus;
        private double _dirtyAt;
        private bool _dirty;
        private bool _showTagManagement;
        private bool _focusTitle;
        private System.Action _repaintHost;

        #region 面板生命周期
        /// <summary>
        /// 初始化数据源与保存调度，可重复调用。
        /// </summary>
        public void Initialize(System.Action repaintHost_ = null)
        {
            _repaintHost = repaintHost_;
            if (_data == null) _data = SO_ProjectNotesData.Instance;
            EditorApplication.update -= TickSave;
            EditorApplication.update += TickSave;
        }

        /// <summary>
        /// 退订保存调度并落盘未保存的修改，可重复调用。
        /// </summary>
        public void Dispose()
        {
            EditorApplication.update -= TickSave;
            FlushSave();
        }
        #endregion

        #region 面板绘制
        /// <summary>
        /// 绘制项目笔记内容，供 ToolBoxHub 统一面板复用。
        /// </summary>
        public void DrawContent(float availableWidth_ = -1f)
        {
            if (_data == null) Initialize(_repaintHost);
            float width = availableWidth_ >= 0f ? availableWidth_ : EditorGUIUtility.currentViewWidth - 32f;
            float leftWidth = Mathf.Min(_leftWidth, Mathf.Max(120f, width * 0.45f));

            DrawStatusBar();
            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));
            DrawLeftPanel(leftWidth);
            DrawRightPanel(Mathf.Max(120f, width - leftWidth));
            EditorGUILayout.EndHorizontal();
        }
        #endregion

        private void DrawLeftPanel(float width_)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(width_));
            if (GUILayout.Button("+ 新建笔记", EditorStyles.toolbarButton)) CreateNote();

            bool tagManagement = _showTagManagement;
            EditorGUI.BeginChangeCheck();
            tagManagement = GUILayout.Toggle(tagManagement, "标签管理", EditorStyles.toolbarButton);
            if (EditorGUI.EndChangeCheck() && tagManagement)
            {
                _showTagManagement = true;
                _selectedNote = null;
                _selectedNotes.Clear();
            }
            else if (!tagManagement && _showTagManagement) _showTagManagement = false;

            EditorGUILayout.Space(2f);
            DrawFilters(width_);
            _leftScroll = EditorGUILayout.BeginScrollView(_leftScroll, false, false, GUILayout.ExpandHeight(true));
            List<ProjectNoteEntry> visibleNotes = GetVisibleNotes();
            for (int i = 0; i < visibleNotes.Count; i++)
                DrawNoteRow(visibleNotes[i], i, visibleNotes);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawFilters(float width_)
        {
            EditorGUILayout.BeginHorizontal();
            bool all = GUILayout.Toggle(_selectedTags.Count == 0, "全部", EditorStyles.toolbarButton, GUILayout.Width(40f));
            if (all && _selectedTags.Count > 0) _selectedTags.Clear();

            float used = 40f;
            foreach (var tag in _data.Tags)
            {
                float buttonWidth = Mathf.Min(88f, EditorStyles.toolbarButton.CalcSize(new GUIContent(tag)).x + 12f);
                if (used > 0f && used + buttonWidth > width_ - 4f)
                {
                    GUILayout.FlexibleSpace();
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                    used = 0f;
                }
                bool selected = GUILayout.Toggle(_selectedTags.Contains(tag), tag, EditorStyles.toolbarButton, GUILayout.Width(buttonWidth));
                if (selected) _selectedTags.Add(tag);
                else _selectedTags.Remove(tag);
                used += buttonWidth;
            }
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawNoteRow(ProjectNoteEntry note_, int index_, IReadOnlyList<ProjectNoteEntry> visibleNotes_)
        {
            Rect rect = GUILayoutUtility.GetRect(18f, 22f, GUILayout.ExpandWidth(true));
            bool selected = !_showTagManagement && _selectedNotes.Contains(note_);
            if (selected) EditorGUI.DrawRect(rect, new Color(0.17f, 0.36f, 0.55f, 0.65f));
            Event currentEvent = Event.current;
            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && rect.Contains(currentEvent.mousePosition))
            {
                FlushSave();
                SelectNote(note_, index_, visibleNotes_, currentEvent.shift, currentEvent.control || currentEvent.command);
                currentEvent.Use();
                _repaintHost?.Invoke();
            }

            float x = rect.x + 4f;
            if (note_.isPinned)
            {
                GUI.Label(new Rect(x, rect.y, 16f, rect.height), "★");
                x += 16f;
            }
            GUI.Label(new Rect(x, rect.y, rect.width - x - 20f, rect.height), string.IsNullOrEmpty(note_.title) ? "(未命名)" : note_.title);
            EditorGUI.DrawRect(new Rect(rect.xMax - 14f, rect.y + 7f, 8f, 8f), ProjectNotesPalette.GetTagColor(note_.tag));
        }

        private void DrawRightPanel(float width_)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(width_), GUILayout.ExpandHeight(true));
            _rightScroll = EditorGUILayout.BeginScrollView(_rightScroll, false, false, GUILayout.ExpandHeight(true));
            if (_showTagManagement) DrawTagManagement();
            else if (_selectedNotes.Count > 1) DrawBatchPanel();
            else if (_selectedNote != null && ContainsNote(_selectedNote)) DrawNoteDetail(_selectedNote);
            else EditorGUILayout.HelpBox("选择笔记，或点击「+ 新建笔记」开始记录；按住 Shift 可连续多选。", MessageType.Info);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawNoteDetail(ProjectNoteEntry note_)
        {
            EditorGUILayout.LabelField("笔记详情", EditorStyles.boldLabel);
            EditorGUILayout.Space(2f);
            EditorGUILayout.BeginHorizontal();
            bool pinned = EditorGUILayout.ToggleLeft("置顶", note_.isPinned, GUILayout.Width(60f));
            if (pinned != note_.isPinned)
            {
                _data.SetNotePinned(note_, pinned);
                RequestSave();
            }
            int currentIndex = IndexOfTag(note_.tag);
            int nextIndex = EditorGUILayout.Popup(currentIndex, GetTagNames());
            if (nextIndex != currentIndex && nextIndex >= 0)
            {
                var tags = GetTagNames();
                _data.SetNoteTag(note_, tags[nextIndex]);
                RequestSave();
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("删除笔记", GUILayout.Width(72f))) DeleteNote(note_);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4f);
            EditorGUI.BeginChangeCheck();
            GUI.SetNextControlName(_titleControl);
            string title = EditorGUILayout.TextField("标题", note_.title);
            if (EditorGUI.EndChangeCheck())
            {
                _data.SetNoteTitle(note_, title);
                RequestSave();
            }
            if (_focusTitle)
            {
                EditorGUI.FocusTextInControl(_titleControl);
                _focusTitle = false;
            }

            EditorGUI.BeginChangeCheck();
            string body = EditorGUILayout.TextArea(note_.body, GUILayout.MinHeight(160f), GUILayout.ExpandHeight(true));
            if (EditorGUI.EndChangeCheck())
            {
                _data.SetNoteBody(note_, body);
                RequestSave();
            }
        }

        private void DrawBatchPanel()
        {
            EditorGUILayout.LabelField($"批量操作（已选 {_selectedNotes.Count} 条）", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Shift 点击选择连续范围，Ctrl/Command 点击增减单条。", MessageType.Info);
            EditorGUILayout.Space(4f);

            EditorGUILayout.LabelField("置顶与标签", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("全部置顶")) PinSelectedNotes(true);
            if (GUILayout.Button("取消置顶")) PinSelectedNotes(false);
            EditorGUILayout.EndHorizontal();

            string[] tags = GetTagNames();
            _batchTagIndex = Mathf.Clamp(_batchTagIndex, 0, tags.Length - 1);
            _batchTagIndex = EditorGUILayout.Popup("设置标签", _batchTagIndex, tags);
            if (GUILayout.Button("应用标签")) TagSelectedNotes(tags[_batchTagIndex]);

            EditorGUILayout.Space(6f);
            if (GUILayout.Button("删除选中笔记")) DeleteSelectedNotes();
        }

        private void DrawTagManagement()
        {
            EditorGUILayout.LabelField("标签管理", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox($"「{_data.DefaultTag}」为默认标签，不可删除。重命名后按回车或点击别处生效。", MessageType.Info);

            foreach (var tag in new List<string>(_data.Tags))
            {
                EditorGUILayout.BeginHorizontal();
                string controlName = GetTagControlName(tag);
                string edit = _renameEdits.ContainsKey(tag) ? _renameEdits[tag] : tag;
                GUI.SetNextControlName(controlName);
                EditorGUI.BeginChangeCheck();
                edit = EditorGUILayout.TextField(edit, GUILayout.MinWidth(80f));
                if (EditorGUI.EndChangeCheck()) _renameEdits[tag] = edit;
                if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return && GUI.GetNameOfFocusedControl() == controlName)
                {
                    CommitRename(tag);
                    Event.current.Use();
                }
                using (new EditorGUI.DisabledGroupScope(tag == _data.DefaultTag))
                {
                    if (GUILayout.Button("删除", GUILayout.Width(44f))) DeleteTag(tag);
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("新增标签", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            GUI.SetNextControlName(_newTagControl);
            _newTagName = EditorGUILayout.TextField(_newTagName, GUILayout.MinWidth(80f));
            if (GUILayout.Button("添加", GUILayout.Width(44f))) AddTag();
            EditorGUILayout.EndHorizontal();
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return && GUI.GetNameOfFocusedControl() == _newTagControl)
            {
                AddTag();
                Event.current.Use();
            }

            SyncRenameFocus();
        }

        private void SelectNote(ProjectNoteEntry note_, int index_, IReadOnlyList<ProjectNoteEntry> visibleNotes_, bool shift_, bool additive_)
        {
            if (shift_ && _lastSelectedIndex >= 0 && _lastSelectedIndex < visibleNotes_.Count)
            {
                _selectedNotes.Clear();
                int from = Mathf.Min(_lastSelectedIndex, index_);
                int to = Mathf.Max(_lastSelectedIndex, index_);
                for (int i = from; i <= to; i++) _selectedNotes.Add(visibleNotes_[i]);
            }
            else if (additive_)
            {
                if (_selectedNotes.Contains(note_)) _selectedNotes.Remove(note_);
                else _selectedNotes.Add(note_);
                _lastSelectedIndex = index_;
            }
            else
            {
                _selectedNotes.Clear();
                _selectedNotes.Add(note_);
                _lastSelectedIndex = index_;
            }
            _selectedNote = _selectedNotes.Count == 1 ? note_ : null;
            _showTagManagement = false;
        }

        private void CreateNote()
        {
            string tag = _selectedTags.Count > 0 ? GetFirstSelectedTag() : _data.DefaultTag;
            ProjectNoteEntry note = _data.AddNote(tag);
            _selectedNotes.Clear();
            _selectedNotes.Add(note);
            _selectedNote = note;
            _lastSelectedIndex = -1;
            _showTagManagement = false;
            _focusTitle = true;
            RequestSave();
        }

        private void DeleteNote(ProjectNoteEntry note_)
        {
            string title = string.IsNullOrEmpty(note_.title) ? "未命名笔记" : note_.title;
            if (!EditorUtility.DisplayDialog("删除笔记", $"确定删除「{title}」吗？此操作不可撤销。", "删除", "取消")) return;
            _data.RemoveNote(note_);
            _selectedNotes.Remove(note_);
            if (_selectedNote == note_) _selectedNote = null;
            _lastSelectedIndex = -1;
            RequestSave();
        }

        private void PinSelectedNotes(bool isPinned_)
        {
            _data.SetNotesPinned(GetSelectedNotes(), isPinned_);
            RequestSave();
        }

        private void TagSelectedNotes(string tag_)
        {
            _data.SetNotesTag(GetSelectedNotes(), tag_);
            RequestSave();
        }

        private void DeleteSelectedNotes()
        {
            List<ProjectNoteEntry> notes = GetSelectedNotes();
            if (notes.Count == 0) return;
            if (!EditorUtility.DisplayDialog("批量删除笔记", $"确定删除选中的 {notes.Count} 条笔记吗？此操作不可撤销。", "删除", "取消")) return;
            _data.RemoveNotes(notes);
            _selectedNotes.Clear();
            _selectedNote = null;
            _lastSelectedIndex = -1;
            RequestSave();
        }

        private void AddTag()
        {
            if (!_data.AddTag(_newTagName)) return;
            _newTagName = string.Empty;
            RequestSave();
        }

        private void DeleteTag(string tag_)
        {
            if (!_data.RemoveTag(tag_)) return;
            _selectedTags.Remove(tag_);
            _renameEdits.Remove(tag_);
            if (_activeRenameTag == tag_) _activeRenameTag = null;
            RequestSave();
        }

        private void CommitRename(string oldTag_)
        {
            string edited = _renameEdits.ContainsKey(oldTag_) ? _renameEdits[oldTag_] : oldTag_;
            _renameEdits.Remove(oldTag_);
            string newTag = edited?.Trim();
            if (string.IsNullOrEmpty(newTag) || newTag == oldTag_) return;
            if (!_data.RenameTag(oldTag_, newTag))
            {
                _renameEdits[oldTag_] = oldTag_;
                return;
            }
            if (_selectedTags.Remove(oldTag_)) _selectedTags.Add(newTag);
            if (_activeRenameTag == oldTag_) _activeRenameTag = null;
            RequestSave();
        }

        private void SyncRenameFocus()
        {
            string focused = GUI.GetNameOfFocusedControl();
            if (!string.IsNullOrEmpty(_activeRenameTag) && focused != GetTagControlName(_activeRenameTag))
                CommitRename(_activeRenameTag);
            _activeRenameTag = GetTagByControlName(focused);
        }

        private void RequestSave()
        {
            _dirty = true;
            _dirtyAt = EditorApplication.timeSinceStartup;
            _saveStatus = _savingStatus;
        }

        private void TickSave()
        {
            if (!_dirty || EditorApplication.timeSinceStartup - _dirtyAt < _saveDelay) return;
            FlushSave();
        }

        private void FlushSave()
        {
            if (!_dirty || _data == null) return;
            _dirty = false;
            try
            {
                _data.Save();
                _saveStatus = _savedStatus;
            }
            catch (System.Exception)
            {
                _saveStatus = _failedStatus;
                Debug.LogError("项目笔记保存失败。");
            }
            _repaintHost?.Invoke();
        }

        private void DrawStatusBar() => EditorGUILayout.LabelField($"保存状态：{_saveStatus}");

        private List<ProjectNoteEntry> GetSelectedNotes()
        {
            var result = new List<ProjectNoteEntry>();
            foreach (var note in _data.Notes)
                if (_selectedNotes.Contains(note)) result.Add(note);
            return result;
        }

        private List<ProjectNoteEntry> GetVisibleNotes()
        {
            var result = new List<ProjectNoteEntry>();
            foreach (var note in _data.Notes)
                if (IsVisible(note) && note.isPinned) result.Add(note);
            foreach (var note in _data.Notes)
                if (IsVisible(note) && !note.isPinned) result.Add(note);
            return result;
        }

        private bool IsVisible(ProjectNoteEntry note_) => _selectedTags.Count == 0 || _selectedTags.Contains(note_.tag);

        private bool ContainsNote(ProjectNoteEntry note_)
        {
            foreach (var item in _data.Notes)
                if (item == note_) return true;
            return false;
        }

        private string[] GetTagNames()
        {
            var result = new string[_data.Tags.Count];
            for (int i = 0; i < _data.Tags.Count; i++) result[i] = _data.Tags[i];
            return result;
        }

        private int IndexOfTag(string tag_)
        {
            for (int i = 0; i < _data.Tags.Count; i++)
                if (_data.Tags[i] == tag_) return i;
            return -1;
        }

        private string GetFirstSelectedTag()
        {
            foreach (var tag in _data.Tags)
                if (_selectedTags.Contains(tag)) return tag;
            return _data.DefaultTag;
        }

        private static string GetTagControlName(string tag_) => "ProjectNotesTagRename_" + tag_;

        private string GetTagByControlName(string controlName_)
        {
            if (string.IsNullOrEmpty(controlName_)) return null;
            foreach (var tag in _data.Tags)
                if (controlName_ == GetTagControlName(tag)) return tag;
            return null;
        }
    }
}
