using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.ProjectNotes
{
    /// <summary>
    /// 项目笔记面板：左侧管理筛选与列表，右侧编辑笔记详情或管理标签。
    /// </summary>
    public class ProjectNotesPanel
    {
        private const float _splitterWidth = 4f;
        private const float _minPanelWidth = 120f;
        private const double _saveDelay = 0.2;
        private const string _savedStatus = "已保存";
        private const string _savingStatus = "保存中…";
        private const string _failedStatus = "保存失败";
        private const string _titleControl = "ProjectNotesTitle";
        private const string _newTagControl = "ProjectNotesNewTag";
        private const float _imageWidthReserve = 30f;
        private const float _minImageHeight = 60f;
        private const float _maxImageHeight = 600f;

        private readonly ProjectNoteImageViewer _imageViewer = new();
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
        private ProjectNoteBlock _draggingBlock;
        private int _draggingNoteIndex = -1;
        private int _dragTargetIndex = -1;
        private ProjectNoteBlock _resizingBlock;
        private float _resizeStartY;
        private float _resizeStartHeight;
        private float _imageContentWidth;
        private GUIStyle _textBlockStyle;
        private readonly List<Rect> _blockHandleRects = new();
        private readonly List<Rect> _blockRects = new();

        public ProjectNoteImageViewer ImageViewer => _imageViewer;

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
            _imageViewer.Close();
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
            float leftWidth = Mathf.Clamp(_data.LeftWidth, _minPanelWidth,
                Mathf.Max(_minPanelWidth, width - _minPanelWidth - _splitterWidth));
            float rightWidth = Mathf.Max(_minPanelWidth, width - leftWidth - _splitterWidth);

            DrawStatusBar();
            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));
            DrawLeftPanel(leftWidth);
            DrawSplitter(leftWidth, width);
            DrawRightPanel(rightWidth);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSplitter(float leftWidth_, float totalWidth_)
        {
            Rect rect = GUILayoutUtility.GetRect(_splitterWidth, 1f,
                GUILayout.Width(_splitterWidth), GUILayout.MaxWidth(_splitterWidth), GUILayout.ExpandHeight(true));
            EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.35f));
            Event currentEvent = Event.current;
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            switch (currentEvent.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (!rect.Contains(currentEvent.mousePosition)) break;
                    GUIUtility.hotControl = controlId;
                    currentEvent.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != controlId) break;
                    float maxWidth = Mathf.Max(_minPanelWidth, totalWidth_ - _minPanelWidth - _splitterWidth);
                    float next = Mathf.Clamp(leftWidth_ + currentEvent.delta.x, _minPanelWidth, maxWidth);
                    if (!Mathf.Approximately(next, leftWidth_))
                    {
                        _data.SetLeftWidth(next);
                        RequestSave();
                    }

                    currentEvent.Use();
                    _repaintHost?.Invoke();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != controlId) break;
                    GUIUtility.hotControl = 0;
                    currentEvent.Use();
                    break;
            }

            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeHorizontal);
        }

        #endregion

        private void DrawLeftPanel(float width_)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(width_), GUILayout.MaxWidth(width_),
                GUILayout.ExpandHeight(true));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ 新建笔记", EditorStyles.toolbarButton)) CreateNote();
            if (GUILayout.Button("清理未引用图片", EditorStyles.toolbarButton)) CleanUnusedImages();
            EditorGUILayout.EndHorizontal();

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
            bool all = GUILayout.Toggle(_selectedTags.Count == 0, "全部", EditorStyles.toolbarButton,
                GUILayout.Width(40f));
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

                bool selected = GUILayout.Toggle(_selectedTags.Contains(tag), tag, EditorStyles.toolbarButton,
                    GUILayout.Width(buttonWidth));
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
            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 &&
                rect.Contains(currentEvent.mousePosition))
            {
                FlushSave();
                SelectNote(note_, index_, visibleNotes_, currentEvent.shift,
                    currentEvent.control || currentEvent.command);
                currentEvent.Use();
                _repaintHost?.Invoke();
            }

            float x = rect.x + 4f;
            if (note_.isPinned)
            {
                GUI.Label(new Rect(x, rect.y, 16f, rect.height), "★");
                x += 16f;
            }

            GUI.Label(new Rect(x, rect.y, rect.width - x - 20f, rect.height),
                string.IsNullOrEmpty(note_.title) ? "(未命名)" : note_.title);
            EditorGUI.DrawRect(new Rect(rect.xMax - 14f, rect.y + 7f, 8f, 8f),
                ProjectNotesPalette.GetTagColor(note_.tag));
        }

        private void DrawRightPanel(float width_)
        {
            _imageContentWidth = Mathf.Max(100f, width_ - _imageWidthReserve);
            EditorGUILayout.BeginVertical(GUILayout.Width(width_), GUILayout.MaxWidth(width_),
                GUILayout.ExpandHeight(true));
            _rightScroll = EditorGUILayout.BeginScrollView(_rightScroll, false, false, GUILayout.ExpandHeight(true),
                GUILayout.MaxWidth(width_));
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

            _data.EnsureBlocks(note_);
            EditorGUILayout.Space(2f);
            DrawBlockList(note_);
            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ 文本块", EditorStyles.toolbarButton)) AddBlock(note_, ENoteBlockType.Text);
            if (GUILayout.Button("+ 图片", EditorStyles.toolbarButton)) AddBlock(note_, ENoteBlockType.Image);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            HandleImageDrop(note_);
        }

        private void DrawBlockList(ProjectNoteEntry note_)
        {
            List<ProjectNoteBlock> blocks = note_.blocks;
            _blockHandleRects.Clear();
            _blockRects.Clear();
            for (int i = 0; i < blocks.Count; i++)
                DrawBlock(note_, blocks[i], i, blocks.Count);
            HandleBlockDrag(note_);
            DrawBlockDropIndicator();
        }

        private void DrawBlock(ProjectNoteEntry note_, ProjectNoteBlock block_, int index_, int blockCount_)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            float headerHeight = EditorGUIUtility.singleLineHeight;
            Rect handleRect =
                GUILayoutUtility.GetRect(16f, headerHeight, GUILayout.Width(16f), GUILayout.Height(headerHeight));
            GUI.Label(handleRect, "≡", EditorStyles.centeredGreyMiniLabel);
            _blockHandleRects.Add(handleRect);
            HandleBlockDragStart(block_, index_, handleRect);
            EditorGUILayout.LabelField(block_.type == ENoteBlockType.Text ? "文本块" : "图片块", EditorStyles.miniBoldLabel,
                GUILayout.Width(52f), GUILayout.Height(headerHeight));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("上移", EditorStyles.miniButton, GUILayout.Width(40f)))
                MoveBlock(note_, block_, index_ - 1);
            if (GUILayout.Button("下移", EditorStyles.miniButton, GUILayout.Width(40f)))
                MoveBlock(note_, block_, index_ + 1);
            using (new EditorGUI.DisabledScope(blockCount_ <= 1))
            {
                GUIContent deleteContent = new("删除", blockCount_ <= 1 ? "至少保留一个块" : "删除该块");
                if (GUILayout.Button(deleteContent, EditorStyles.miniButton, GUILayout.Width(40f)))
                    DeleteBlock(note_, block_);
            }

            EditorGUILayout.EndHorizontal();

            float height = block_.height > 0f ? block_.height : _data.GetDefaultBlockHeight(block_.type);
            if (block_.type == ENoteBlockType.Text)
            {
                DrawTextBlock(block_, height);
                DrawBlockResizer(block_);
            }
            else DrawImageBlock(block_);

            EditorGUILayout.EndVertical();
            _blockRects.Add(GUILayoutUtility.GetLastRect());
        }

        private void DrawTextBlock(ProjectNoteBlock block_, float height_)
        {
            _textBlockStyle ??= new GUIStyle(EditorStyles.textArea) { wordWrap = true };
            Rect rect = GUILayoutUtility.GetRect(100f, height_, GUILayout.ExpandWidth(true));
            EditorGUI.BeginChangeCheck();
            string text = EditorGUI.TextArea(rect, block_.text, _textBlockStyle);
            if (EditorGUI.EndChangeCheck()) _data.SetBlockText(block_, text);
        }

        private void DrawImageBlock(ProjectNoteBlock block_)
        {
            Texture2D texture = string.IsNullOrEmpty(block_.imagePath)
                ? null
                : AssetDatabase.LoadAssetAtPath<Texture2D>(block_.imagePath);
            if (!texture)
            {
                EditorGUILayout.HelpBox($"图片不存在：{block_.imagePath}", MessageType.Warning);
                return;
            }

            float height = Mathf.Clamp(_imageContentWidth * texture.height / Mathf.Max(1f, texture.width),
                _minImageHeight, _maxImageHeight);
            Rect rect = GUILayoutUtility.GetRect(100f, height, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, new Color(0.12f, 0.12f, 0.12f, 1f));
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
            HandleImageDoubleClick(rect, texture);
        }

        private void HandleImageDoubleClick(Rect rect_, Texture2D texture_)
        {
            Event currentEvent = Event.current;
            if (currentEvent.type != EventType.MouseDown || currentEvent.button != 0 ||
                currentEvent.clickCount < 2) return;
            if (!rect_.Contains(currentEvent.mousePosition)) return;
            _imageViewer.Open(texture_);
            currentEvent.Use();
            _repaintHost?.Invoke();
        }

        private void DrawBlockResizer(ProjectNoteBlock block_)
        {
            Rect rect = GUILayoutUtility.GetRect(100f, 6f, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, new Color(0.35f, 0.35f, 0.35f, 1f));
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeVertical);
            Event currentEvent = Event.current;
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            switch (currentEvent.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (!rect.Contains(currentEvent.mousePosition)) break;
                    _resizingBlock = block_;
                    _resizeStartY = currentEvent.mousePosition.y;
                    _resizeStartHeight = block_.height > 0f ? block_.height : _data.GetDefaultBlockHeight(block_.type);
                    GUIUtility.hotControl = controlId;
                    currentEvent.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != controlId || _resizingBlock != block_) break;
                    _data.SetBlockHeight(block_, _resizeStartHeight + currentEvent.mousePosition.y - _resizeStartY);
                    currentEvent.Use();
                    _repaintHost?.Invoke();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != controlId) break;
                    GUIUtility.hotControl = 0;
                    _resizingBlock = null;
                    currentEvent.Use();
                    break;
            }
        }

        private void AddBlock(ProjectNoteEntry note_, ENoteBlockType type_)
        {
            if (type_ == ENoteBlockType.Image)
            {
                string path = EditorUtility.OpenFilePanel("选择图片", "", "png,jpg,jpeg,bmp,tga,psd,webp");
                if (string.IsNullOrEmpty(path)) return;
                string assetPath = ProjectNoteImageImporter.Import(path);
                if (string.IsNullOrEmpty(assetPath))
                {
                    Debug.LogError("项目笔记图片导入失败。");
                    return;
                }

                _data.AddImageBlock(note_, note_.blocks.Count, assetPath);
            }
            else _data.AddTextBlock(note_, note_.blocks.Count);

            RequestSave();
        }

        private void DeleteBlock(ProjectNoteEntry note_, ProjectNoteBlock block_)
        {
            bool deleteFile = false;
            if (block_.type == ENoteBlockType.Image)
            {
                if (!ConfirmDeleteImageBlock(note_, block_, out deleteFile)) return;
            }
            else if (!EditorUtility.DisplayDialog("删除文本块", "确定删除该文本块吗？", "删除", "取消")) return;

            string imagePath = block_.type == ENoteBlockType.Image ? block_.imagePath : null;
            if (!_data.RemoveBlock(note_, block_)) return;
            if (_resizingBlock == block_) _resizingBlock = null;
            if (deleteFile && !_data.IsImageReferenced(imagePath, note_, block_))
                ProjectNoteImageImporter.Delete(imagePath);
            RequestSave();
        }

        private bool ConfirmDeleteImageBlock(ProjectNoteEntry note_, ProjectNoteBlock block_, out bool deleteFile_)
        {
            deleteFile_ = false;
            string imagePath = block_.imagePath;
            if (_data.IsImageReferenced(imagePath, note_, block_))
            {
                EditorUtility.DisplayDialog("删除图片块",
                    "该图片仍被其他笔记引用，将只移除当前图片块，图片文件保留。", "确定");
                return true;
            }

            int choice = EditorUtility.DisplayDialogComplex("删除图片块",
                "删除图片块将同时删除对应图片文件，删除后不会备份、无法恢复。\n如选择“只删块保留文件”，可在 Assets/Editor/ToolBoxHub/ProjectNotes/Images/ 找到图片。",
                "删除块和文件", "只删块保留文件", "取消");
            if (choice == 2) return false;
            deleteFile_ = choice == 0;
            return true;
        }

        private void MoveBlock(ProjectNoteEntry note_, ProjectNoteBlock block_, int targetIndex_)
        {
            if (!_data.MoveBlock(note_, block_, targetIndex_)) return;
            RequestSave();
        }

        private void HandleBlockDragStart(ProjectNoteBlock block_, int index_, Rect handleRect_)
        {
            Event currentEvent = Event.current;
            if (currentEvent.type != EventType.MouseDown || currentEvent.button != 0 ||
                !handleRect_.Contains(currentEvent.mousePosition)) return;
            _draggingBlock = block_;
            _draggingNoteIndex = index_;
            _dragTargetIndex = index_;
            currentEvent.Use();
        }

        private void HandleBlockDrag(ProjectNoteEntry note_)
        {
            Event currentEvent = Event.current;
            if (_draggingBlock == null || note_.blocks.IndexOf(_draggingBlock) < 0)
            {
                _draggingBlock = null;
                return;
            }

            if (currentEvent.type == EventType.MouseDrag)
            {
                _dragTargetIndex = GetDropIndex(currentEvent.mousePosition.y);
                currentEvent.Use();
                _repaintHost?.Invoke();
            }
            else if (currentEvent.type == EventType.MouseUp)
            {
                int target = _dragTargetIndex >= 0 ? _dragTargetIndex : _draggingNoteIndex;
                MoveBlock(note_, _draggingBlock, target);
                _draggingBlock = null;
                currentEvent.Use();
            }
        }

        private int GetDropIndex(float mouseY_)
        {
            for (int i = 0; i < _blockHandleRects.Count; i++)
                if (mouseY_ < _blockHandleRects[i].center.y)
                    return i;
            return _blockHandleRects.Count - 1;
        }

        private void DrawBlockDropIndicator()
        {
            if (_draggingBlock == null || _dragTargetIndex < 0 || _dragTargetIndex >= _blockRects.Count) return;
            Rect rect = _blockRects[_dragTargetIndex];
            float y = _dragTargetIndex == _blockRects.Count - 1 ? rect.yMax : rect.y;
            EditorGUI.DrawRect(new Rect(rect.x, y - 1f, rect.width, 2f), new Color(0.17f, 0.55f, 0.85f));
        }

        private void HandleImageDrop(ProjectNoteEntry note_)
        {
            Event currentEvent = Event.current;
            if (currentEvent.type != EventType.DragUpdated && currentEvent.type != EventType.DragPerform) return;
            string path = GetDraggedImagePath();
            if (string.IsNullOrEmpty(path)) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (currentEvent.type != EventType.DragPerform)
            {
                currentEvent.Use();
                return;
            }

            currentEvent.Use();
            string assetPath = ProjectNoteImageImporter.Import(path, IsAssetPath(path));
            if (string.IsNullOrEmpty(assetPath))
            {
                Debug.LogError("项目笔记图片导入失败。");
                return;
            }

            _data.AddImageBlock(note_, note_.blocks.Count, assetPath);
            RequestSave();
        }

        private static string GetDraggedImagePath()
        {
            foreach (Object reference in DragAndDrop.objectReferences)
            {
                if (reference is not Texture2D) continue;
                string assetPath = AssetDatabase.GetAssetPath(reference);
                if (!string.IsNullOrEmpty(assetPath)) return assetPath;
            }

            foreach (string path in DragAndDrop.paths)
                if (IsImageExtension(path))
                    return path;
            return null;
        }

        private static bool IsAssetPath(string path_) =>
            path_?.StartsWith("Assets/", System.StringComparison.OrdinalIgnoreCase) == true;

        private static bool IsImageExtension(string path_)
        {
            if (string.IsNullOrEmpty(path_)) return false;
            string extension = Path.GetExtension(path_).ToLowerInvariant();
            return extension is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".tga" or ".psd" or ".webp";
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
                string edit = _renameEdits.GetValueOrDefault(tag, tag);
                GUI.SetNextControlName(controlName);
                EditorGUI.BeginChangeCheck();
                edit = EditorGUILayout.TextField(edit, GUILayout.MinWidth(80f));
                if (EditorGUI.EndChangeCheck()) _renameEdits[tag] = edit;
                if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return &&
                    GUI.GetNameOfFocusedControl() == controlName)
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
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return &&
                GUI.GetNameOfFocusedControl() == _newTagControl)
            {
                AddTag();
                Event.current.Use();
            }

            SyncRenameFocus();
        }

        private void SelectNote(ProjectNoteEntry note_, int index_, IReadOnlyList<ProjectNoteEntry> visibleNotes_,
            bool shift_, bool additive_)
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
                if (!_selectedNotes.Add(note_)) _selectedNotes.Remove(note_);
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
            if (!EditorUtility.DisplayDialog("删除笔记", $"确定删除「{title}」吗？笔记及其下未被其他笔记引用的图片将被删除，不备份、不可恢复。", "删除", "取消"))
                return;
            List<string> imagePaths = _data.GetImagePaths(note_);
            _data.RemoveNote(note_);
            DeleteUnreferencedImages(imagePaths);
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
            if (!EditorUtility.DisplayDialog("批量删除笔记", $"确定删除选中的 {notes.Count} 条笔记吗？笔记及其下未被其他笔记引用的图片将被删除，不备份、不可恢复。",
                    "删除", "取消")) return;
            var imagePaths = new List<string>();
            foreach (var note in notes)
            foreach (string path in _data.GetImagePaths(note))
                if (!imagePaths.Contains(path))
                    imagePaths.Add(path);
            _data.RemoveNotes(notes);
            DeleteUnreferencedImages(imagePaths);
            _selectedNotes.Clear();
            _selectedNote = null;
            _lastSelectedIndex = -1;
            RequestSave();
        }

        private void DeleteUnreferencedImages(IReadOnlyList<string> imagePaths_)
        {
            foreach (string path in imagePaths_)
                if (!_data.IsImageReferenced(path))
                    ProjectNoteImageImporter.Delete(path);
        }

        private void CleanUnusedImages()
        {
            List<string> candidates = ProjectNoteImageImporter.ScanImages();
            var unused = new List<string>();
            foreach (string path in candidates)
                if (!_data.IsImageReferenced(path))
                    unused.Add(path);
            if (unused.Count == 0)
            {
                EditorUtility.DisplayDialog("清理未引用图片", "没有未引用的图片。", "确定");
                return;
            }

            string detail = string.Join("\n", unused);
            if (!EditorUtility.DisplayDialog("清理未引用图片",
                    $"发现 {unused.Count} 张未引用的图片，删除后不会备份、不可恢复：\n{detail}", "删除", "取消")) return;
            foreach (string path in unused) ProjectNoteImageImporter.Delete(path);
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
                if (_selectedNotes.Contains(note))
                    result.Add(note);
            return result;
        }

        private List<ProjectNoteEntry> GetVisibleNotes()
        {
            var result = new List<ProjectNoteEntry>();
            foreach (var note in _data.Notes)
                if (IsVisible(note) && note.isPinned)
                    result.Add(note);
            foreach (var note in _data.Notes)
                if (IsVisible(note) && !note.isPinned)
                    result.Add(note);
            return result;
        }

        private bool IsVisible(ProjectNoteEntry note_) => _selectedTags.Count == 0 || _selectedTags.Contains(note_.tag);

        private bool ContainsNote(ProjectNoteEntry note_)
        {
            foreach (var item in _data.Notes)
                if (item == note_)
                    return true;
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
                if (_data.Tags[i] == tag_)
                    return i;
            return -1;
        }

        private string GetFirstSelectedTag()
        {
            foreach (var tag in _data.Tags)
                if (_selectedTags.Contains(tag))
                    return tag;
            return _data.DefaultTag;
        }

        private static string GetTagControlName(string tag_) => "ProjectNotesTagRename_" + tag_;

        private string GetTagByControlName(string controlName_)
        {
            if (string.IsNullOrEmpty(controlName_)) return null;
            foreach (var tag in _data.Tags)
                if (controlName_ == GetTagControlName(tag))
                    return tag;
            return null;
        }
    }
}