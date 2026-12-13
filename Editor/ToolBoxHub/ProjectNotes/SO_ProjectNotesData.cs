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
        private const float _defaultTextHeight = 160f;
        private const float _defaultImageHeight = 180f;
        private static readonly string[] _defaultTags = { "TODO", "Tip", _initialDefaultTag };

        [SerializeField] private string _defaultTag = _initialDefaultTag;
        [SerializeField] private List<ProjectNoteEntry> _notes = new();
        [SerializeField] private List<string> _tags = new();
        [SerializeField] private float _leftWidth = 240f;

        private static SO_ProjectNotesData _instance;

        public IReadOnlyList<ProjectNoteEntry> Notes => _notes;
        public IReadOnlyList<string> Tags => _tags;
        public string DefaultTag => _defaultTag;
        public string DefaultNewTitle => _defaultNewTitle;
        public float LeftWidth => _leftWidth;

        public static SO_ProjectNotesData Instance
        {
            get
            {
                if (_instance) return _instance;
                return _instance = ToolBoxHubAssetStore.LoadOrCreate(
                    "ProjectNotes/SO_ProjectNotesData.asset",
                    () => CreateInstance<SO_ProjectNotesData>(),
                    config_ => { config_.SeedDefaultTags(); config_.MigrateLegacyBodies(); });
            }
        }

        #region 笔记与标签变更
        public ProjectNoteEntry AddNote(string tag_)
        {
            var note = new ProjectNoteEntry { title = _defaultNewTitle, tag = tag_ };
            note.blocks.Add(new ProjectNoteBlock { type = ENoteBlockType.Text, height = _defaultTextHeight });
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

        public void SetLeftWidth(float width_)
        {
            float width = Mathf.Clamp(width_, 120f, 600f);
            if (Mathf.Approximately(_leftWidth, width)) return;
            _leftWidth = width;
            MarkDirty();
        }

        public void EnsureBlocks(ProjectNoteEntry note_)
        {
            if (note_ == null || (note_.blocks != null && note_.blocks.Count > 0)) return;
            note_.blocks ??= new List<ProjectNoteBlock>();
            note_.blocks.Add(new ProjectNoteBlock { type = ENoteBlockType.Text, text = note_.body ?? string.Empty, height = _defaultTextHeight });
        }

        public ProjectNoteBlock AddTextBlock(ProjectNoteEntry note_, int index_)
        {
            if (note_ == null) return null;
            EnsureBlocks(note_);
            var block = new ProjectNoteBlock { type = ENoteBlockType.Text, height = _defaultTextHeight };
            InsertBlock(note_, block, index_);
            return block;
        }

        public ProjectNoteBlock AddImageBlock(ProjectNoteEntry note_, int index_, string imagePath_)
        {
            if (note_ == null || string.IsNullOrEmpty(imagePath_)) return null;
            EnsureBlocks(note_);
            var block = new ProjectNoteBlock { type = ENoteBlockType.Image, imagePath = imagePath_, height = _defaultImageHeight };
            InsertBlock(note_, block, index_);
            return block;
        }

        public void SetBlockText(ProjectNoteBlock block_, string text_)
        {
            if (block_ == null || block_.type != ENoteBlockType.Text || block_.text == text_) return;
            block_.text = text_;
            MarkDirty();
        }

        public void SetBlockHeight(ProjectNoteBlock block_, float height_)
        {
            if (block_ == null) return;
            float height = Mathf.Clamp(height_, 60f, 600f);
            if (Mathf.Approximately(block_.height, height)) return;
            block_.height = height;
            MarkDirty();
        }

        public float GetDefaultBlockHeight(ENoteBlockType type_) =>
            type_ == ENoteBlockType.Image ? _defaultImageHeight : _defaultTextHeight;

        public bool RemoveBlock(ProjectNoteEntry note_, ProjectNoteBlock block_)
        {
            if (note_?.blocks == null || block_ == null) return false;
            if (!note_.blocks.Remove(block_)) return false;
            if (note_.blocks.Count == 0) note_.blocks.Add(new ProjectNoteBlock { type = ENoteBlockType.Text });
            MarkDirty();
            return true;
        }

        public bool MoveBlock(ProjectNoteEntry note_, ProjectNoteBlock block_, int targetIndex_)
        {
            if (note_?.blocks == null || block_ == null) return false;
            int from = note_.blocks.IndexOf(block_);
            if (from < 0) return false;
            int to = Mathf.Clamp(targetIndex_, 0, note_.blocks.Count - 1);
            if (from == to) return false;
            note_.blocks.RemoveAt(from);
            note_.blocks.Insert(to, block_);
            MarkDirty();
            return true;
        }

        public bool IsImageReferenced(string imagePath_, ProjectNoteEntry excludedNote_ = null, ProjectNoteBlock excludedBlock_ = null)
        {
            if (string.IsNullOrEmpty(imagePath_)) return false;
            foreach (var note in _notes)
            {
                if (note == excludedNote_ || note.blocks == null) continue;
                foreach (var block in note.blocks)
                    if (block != excludedBlock_ && block.type == ENoteBlockType.Image && block.imagePath == imagePath_) return true;
            }
            return false;
        }

        public List<string> GetImagePaths(ProjectNoteEntry note_)
        {
            var result = new List<string>();
            if (note_?.blocks == null) return result;
            foreach (var block in note_.blocks)
                if (block.type == ENoteBlockType.Image && !string.IsNullOrEmpty(block.imagePath) && !result.Contains(block.imagePath))
                    result.Add(block.imagePath);
            return result;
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

        private static void InsertBlock(ProjectNoteEntry note_, ProjectNoteBlock block_, int index_)
        {
            if (note_.blocks == null) note_.blocks = new List<ProjectNoteBlock>();
            int target = Mathf.Clamp(index_, 0, note_.blocks.Count);
            note_.blocks.Insert(target, block_);
        }

        private void MigrateLegacyBodies()
        {
            bool migrated = false;
            foreach (var note in _notes)
            {
                if (note.blocks == null || note.blocks.Count == 0)
                {
                    EnsureBlocks(note);
                    migrated = true;
                    continue;
                }
                foreach (var block in note.blocks)
                {
                    if (block.height > 0f) continue;
                    block.height = GetDefaultBlockHeight(block.type);
                    migrated = true;
                }
            }
            if (migrated) MarkDirty();
        }

        private static bool ContainsNote(IReadOnlyList<ProjectNoteEntry> notes_, ProjectNoteEntry note_)
        {
            foreach (var item in notes_)
                if (item == note_) return true;
            return false;
        }
    }
}
