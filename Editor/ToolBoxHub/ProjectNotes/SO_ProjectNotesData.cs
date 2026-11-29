using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.ProjectNotes
{
    /// <summary>
    /// 项目笔记数据源：懒加载单例，统一负责笔记与标签增删改、默认标签迁移与持久化。
    /// </summary>
    public class SO_ProjectNotesData : ScriptableObject
    {
        private const string _initialDefaultTag = "Note";
        private const string _defaultNewTitle = "新笔记";
        private static readonly string[] _defaultTags = { "TODO", "Tip", _initialDefaultTag };

        [SerializeField] private string _defaultTag = _initialDefaultTag;
        [SerializeField] private List<ProjectNoteEntry> _notes = new();
        [SerializeField] private List<string> _tags = new();

        private static SO_ProjectNotesData _instance;

        public IReadOnlyList<ProjectNoteEntry> Notes => _notes;
        public IReadOnlyList<string> Tags => _tags;
        public string DefaultTag => _defaultTag;
        public string DefaultNewTitle => _defaultNewTitle;

        public static SO_ProjectNotesData Instance
        {
            get
            {
                if (_instance) return _instance;
                return _instance = ToolBoxHubAssetStore.LoadOrCreate(
                    "ProjectNotes/SO_ProjectNotesData.asset",
                    () => CreateInstance<SO_ProjectNotesData>(),
                    config_ => config_.SeedDefaultTags());
            }
        }

        #region 笔记与标签变更
        public ProjectNoteEntry AddNote(string tag_)
        {
            var note = new ProjectNoteEntry { title = _defaultNewTitle, tag = tag_ };
            _notes.Add(note);
            MarkDirty();
            return note;
        }

        public void RemoveNote(ProjectNoteEntry note_)
        {
            if (note_ == null) return;
            _notes.Remove(note_);
            MarkDirty();
        }

        public void RemoveNotes(IReadOnlyList<ProjectNoteEntry> notes_)
        {
            if (notes_ == null || notes_.Count == 0) return;
            for (int i = _notes.Count - 1; i >= 0; i--)
                if (ContainsNote(notes_, _notes[i])) _notes.RemoveAt(i);
            MarkDirty();
        }

        public void SetNotesPinned(IReadOnlyList<ProjectNoteEntry> notes_, bool isPinned_)
        {
            if (notes_ == null || notes_.Count == 0) return;
            foreach (var note in _notes)
                if (ContainsNote(notes_, note)) note.isPinned = isPinned_;
            MarkDirty();
        }

        public void SetNotesTag(IReadOnlyList<ProjectNoteEntry> notes_, string tag_)
        {
            if (notes_ == null || notes_.Count == 0) return;
            foreach (var note in _notes)
                if (ContainsNote(notes_, note)) note.tag = tag_;
            MarkDirty();
        }

        public void SetNoteTitle(ProjectNoteEntry note_, string title_)
        {
            if (note_ == null || note_.title == title_) return;
            note_.title = title_;
            MarkDirty();
        }

        public void SetNoteBody(ProjectNoteEntry note_, string body_)
        {
            if (note_ == null || note_.body == body_) return;
            note_.body = body_;
            MarkDirty();
        }

        public void SetNoteTag(ProjectNoteEntry note_, string tag_)
        {
            if (note_ == null || note_.tag == tag_) return;
            note_.tag = tag_;
            MarkDirty();
        }

        public void SetNotePinned(ProjectNoteEntry note_, bool isPinned_)
        {
            if (note_ == null || note_.isPinned == isPinned_) return;
            note_.isPinned = isPinned_;
            MarkDirty();
        }

        public bool AddTag(string name_)
        {
            string name = name_?.Trim();
            if (string.IsNullOrEmpty(name) || _tags.Contains(name)) return false;
            _tags.Add(name);
            MarkDirty();
            return true;
        }

        public bool RenameTag(string oldName_, string newName_)
        {
            string newName = newName_?.Trim();
            if (string.IsNullOrEmpty(newName) || newName == oldName_ || _tags.Contains(newName)) return false;
            int index = _tags.IndexOf(oldName_);
            if (index < 0) return false;
            _tags[index] = newName;
            foreach (var note in _notes)
                if (note.tag == oldName_) note.tag = newName;
            if (oldName_ == _defaultTag) _defaultTag = newName;
            MarkDirty();
            return true;
        }

        public bool RemoveTag(string name_)
        {
            if (name_ == _defaultTag || !_tags.Remove(name_)) return false;
            foreach (var note in _notes)
                if (note.tag == name_) note.tag = _defaultTag;
            MarkDirty();
            return true;
        }

        public void MarkDirty() => EditorUtility.SetDirty(this);

        public void Save()
        {
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }
        #endregion

        private void SeedDefaultTags()
        {
            bool added = false;
            foreach (var tag in _defaultTags)
                if (!_tags.Contains(tag)) { _tags.Add(tag); added = true; }
            if (added) MarkDirty();
        }

        private static bool ContainsNote(IReadOnlyList<ProjectNoteEntry> notes_, ProjectNoteEntry note_)
        {
            foreach (var item in notes_)
                if (item == note_) return true;
            return false;
        }
    }
}
