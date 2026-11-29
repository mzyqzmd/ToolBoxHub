using System.Collections.Generic;
using ToolBoxHub.AssetRenamer;
using ToolBoxHub.AudioTrimmer;
using ToolBoxHub.CodePreview;
using ToolBoxHub.DependencyGraph;
using ToolBoxHub.FolderColor;
using ToolBoxHub.HierarchyIcons;
using ToolBoxHub.PlayerPrefsEditor;
using ToolBoxHub.ProjectNotes;
using ToolBoxHub.SceneLoader;
using ToolBoxHub.TimeScale;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub
{
    /// <summary>
    /// 工具箱统一面板：左侧按操作场所分类导航，右侧复用各工具绘制或提供跳转入口。
    /// </summary>
    public sealed class ToolBoxHubWindow : EditorWindow
    {
        private const float _splitterWidth = 2f;
        private const string _sceneLoaderToolName = "场景切换";

        private List<ToolBoxHubTool> _tools;
        private SceneLoaderPanel _sceneLoaderPanel;
        private ProjectNotesWindow _projectNotes;
        private HierarchyIconsWindow _hierarchyIcons;
        private AssetRenamerWindow _assetRenamer;
        private DependencyGraphWindow _dependencyGraph;
        private CodePreviewWindow _codePreview;
        private PlayerPrefsEditorWindow _playerPrefsEditor;
        private AudioTrimmerWindow _audioTrimmer;
        private TimeScaleWindow _timeScale;
        private int _selectedIndex;
        private Vector2 _contentScroll;
        private float _navWidth = 180f;
        private bool _needsNavWidth;

        private void OnEnable()
        {
            minSize = new Vector2(640f, 480f);
            _sceneLoaderPanel = new SceneLoaderPanel();
            _projectNotes = CreateInstance<ProjectNotesWindow>();
            _projectNotes.Initialize();
            _hierarchyIcons = CreateInstance<HierarchyIconsWindow>();
            _assetRenamer = CreateInstance<AssetRenamerWindow>();
            _dependencyGraph = CreateInstance<DependencyGraphWindow>();
            _codePreview = CreateInstance<CodePreviewWindow>();
            _playerPrefsEditor = CreateInstance<PlayerPrefsEditorWindow>();
            _audioTrimmer = CreateInstance<AudioTrimmerWindow>();
            _timeScale = CreateInstance<TimeScaleWindow>();
            _assetRenamer.Initialize();
            _dependencyGraph.Initialize();
            _codePreview.Initialize();
            _playerPrefsEditor.Initialize();
            _audioTrimmer.Initialize(Repaint);
            _tools = BuildTools();
            _needsNavWidth = true;
        }

        private void OnDisable() => DestroyTools();

        private void OnDestroy() => DestroyTools();

        private void OnGUI()
        {
            if (_needsNavWidth)
            {
                _navWidth = GetAutoNavWidth();
                _needsNavWidth = false;
            }
            _navWidth = ClampNavWidth(_navWidth);
            Rect navRect = new Rect(0f, 0f, _navWidth, position.height);
            Rect splitterRect = new Rect(_navWidth, 0f, _splitterWidth, position.height);
            Rect contentRect = new Rect(_navWidth + _splitterWidth, 0f, Mathf.Max(0f, position.width - _navWidth - _splitterWidth), position.height);

            GUILayout.BeginArea(navRect);
            DrawNavigation();
            GUILayout.EndArea();

            DrawSplitter(splitterRect);

            GUILayout.BeginArea(contentRect);
            DrawContent(contentRect.width);
            GUILayout.EndArea();
        }

        [MenuItem("ToolBoxHub/工具箱面板")]
        public static void Open() => GetWindow<ToolBoxHubWindow>("工具箱面板");

        #region 配置面板入口
        public static void OpenSceneLoader()
        {
            var window = GetWindow<ToolBoxHubWindow>("工具箱面板");
            window.SelectTool(EToolCategory.SceneWorkflow, _sceneLoaderToolName);
        }
        #endregion

        private void DrawSplitter(Rect rect_)
        {
            EditorGUIUtility.AddCursorRect(rect_, MouseCursor.ResizeHorizontal);
            EditorGUI.DrawRect(rect_, new Color(0f, 0f, 0f, 0.35f));

            Event currentEvent = Event.current;
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            switch (currentEvent.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (!rect_.Contains(currentEvent.mousePosition)) break;
                    GUIUtility.hotControl = controlId;
                    currentEvent.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != controlId) break;
                    _navWidth = ClampNavWidth(currentEvent.mousePosition.x);
                    currentEvent.Use();
                    Repaint();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != controlId) break;
                    GUIUtility.hotControl = 0;
                    currentEvent.Use();
                    break;
            }
        }

        private void DrawNavigation()
        {
            if (_tools == null) return;
            EditorGUILayout.BeginVertical(GUILayout.Width(_navWidth));
            EToolCategory? previous = null;
            for (int i = 0; i < _tools.Count; i++)
            {
                var tool = _tools[i];
                if (previous == null || tool.Category != previous.Value)
                {
                    previous = tool.Category;
                    EditorGUILayout.Space(6);
                    EditorGUILayout.LabelField(GetCategoryName(tool.Category), EditorStyles.boldLabel);
                }
                bool selected = GUILayout.Toggle(i == _selectedIndex, tool.Name, EditorStyles.toolbarButton, GUILayout.Width(_navWidth));
                if (selected && _selectedIndex != i)
                {
                    _selectedIndex = i;
                    _contentScroll = Vector2.zero;
                }
            }
            EditorGUILayout.EndVertical();
        }

        private void DrawContent(float contentWidth_)
        {
            Vector2 scroll = _contentScroll;
            scroll = EditorGUILayout.BeginScrollView(scroll, false, false, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0));
            _contentScroll = scroll;
            EditorGUILayout.BeginVertical(GUILayout.MinWidth(0));
            if (_tools == null || _tools.Count == 0)
            {
                EditorGUILayout.EndVertical();
                EditorGUILayout.EndScrollView();
                return;
            }
            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, _tools.Count - 1);
            var tool = _tools[_selectedIndex];
            EditorGUILayout.LabelField(tool.Name, EditorStyles.boldLabel);
            if (!string.IsNullOrEmpty(tool.Description)) EditorGUILayout.HelpBox(tool.Description, MessageType.Info);
            EditorGUILayout.Space(4);
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Clamp(contentWidth_ * 0.32f, 60f, 160f);
            try
            {
                tool.DrawAction?.Invoke();
            }
            finally
            {
                EditorGUIUtility.labelWidth = previousLabelWidth;
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndScrollView();
        }

        private void DrawFolderColor()
        {
            if (GUILayout.Button("打开染色面板")) FolderColorWizard.Open();
        }

        private void DrawSceneLoader() => _sceneLoaderPanel.DrawContent();

        private void DrawTransformEnhancer()
        {
            EditorGUILayout.HelpBox("选中 GameObject 后，在 Inspector 的 Transform 面板下方使用随机旋转、随机缩放、复位、复制与粘贴按钮。", MessageType.Info);
        }

        private List<ToolBoxHubTool> BuildTools() => new()
        {
            new ToolBoxHubTool("项目笔记", EToolCategory.ProjectNotes,
                "在当前项目内记录待办、提醒与开发笔记，支持标签筛选、置顶和自动保存。", () => _projectNotes.DrawContent(GetContentWidth())),
            new ToolBoxHubTool("文件夹染色", EToolCategory.ProjectAssets,
                "在 Project 窗口右键文件夹 → Assets/FolderColor/染色，再点击色块递归染色。请先选中文件夹，再点下方按钮。", DrawFolderColor),
            new ToolBoxHubTool("资源重命名", EToolCategory.ProjectAssets,
                "对 Project 中选中的资产按前缀、后缀、查找替换、序号与大小写规则批量重命名。", () => _assetRenamer.DrawContent(GetContentWidth())),
            new ToolBoxHubTool("依赖分析", EToolCategory.ProjectAssets,
                "分析资产的正向依赖与反向引用，点击结果项可在 Project 中定位。", () => _dependencyGraph.DrawContent(GetContentWidth())),
            new ToolBoxHubTool("PlayerPrefs 编辑", EToolCategory.ProjectAssets,
                "查看、新增、修改与删除 Windows 编辑器本地 PlayerPrefs 参数，写入统一走 PlayerPrefs API。", () => _playerPrefsEditor.DrawContent(GetContentWidth())),
            new ToolBoxHubTool("音频裁剪", EToolCategory.ProjectAssets,
                "拖入音频资源后查看波形、拖拽选区、试听并导出 16-bit PCM WAV 文件。", () => _audioTrimmer.DrawContent(GetContentWidth())),
            new ToolBoxHubTool("层级图标", EToolCategory.EditorViews,
                "在 Hierarchy 每行右侧绘制组件图标，支持自定义图标与 22 条常用预设。", () => _hierarchyIcons.DrawContent(GetContentWidth())),
            new ToolBoxHubTool("代码预览", EToolCategory.EditorViews,
                "把 TextAsset、MonoScript、Shader 的 Inspector 替换为带行号与语法高亮的只读代码区。", () => _codePreview.DrawContent(GetContentWidth())),
            new ToolBoxHubTool(_sceneLoaderToolName, EToolCategory.SceneWorkflow,
                "在此维护场景列表，并通过主工具栏下拉快速切换常用场景。", DrawSceneLoader),
            new ToolBoxHubTool("Transform 增强", EToolCategory.SceneWorkflow,
                "在 Transform 面板下方增加旋转与缩放随机、复位、复制与粘贴按钮，支持多选和一次撤销。", DrawTransformEnhancer),
            new ToolBoxHubTool("时间缩放", EToolCategory.RuntimeDebug,
                "Play 模式下调整游戏运行时倍速：滑块、预设按钮与一键恢复；退出 Play 自动恢复 1。", () => _timeScale.DrawContent(GetContentWidth()))
        };

        private float ClampNavWidth(float width_) => Mathf.Clamp(width_, 0f, Mathf.Max(0f, position.width - _splitterWidth));

        private void SelectTool(EToolCategory category_, string name_)
        {
            if (_tools == null) return;
            for (int i = 0; i < _tools.Count; i++)
            {
                if (_tools[i].Category != category_ || _tools[i].Name != name_) continue;
                _selectedIndex = i;
                _contentScroll = Vector2.zero;
                return;
            }
        }

        private float GetAutoNavWidth()
        {
            float width = 0f;
            foreach (var tool in _tools)
            {
                width = Mathf.Max(width, EditorStyles.toolbarButton.CalcSize(new GUIContent(tool.Name)).x + 24f);
                width = Mathf.Max(width, EditorStyles.boldLabel.CalcSize(new GUIContent(GetCategoryName(tool.Category))).x + 24f);
            }
            return ClampNavWidth(width);
        }

        private float GetContentWidth() => Mathf.Max(0f, position.width - _navWidth - _splitterWidth - 32f);

        private static string GetCategoryName(EToolCategory category_) => category_ switch
        {
            EToolCategory.General => "通用",
            EToolCategory.ProjectNotes => "项目笔记",
            EToolCategory.ProjectAssets => "Project 资产管理",
            EToolCategory.EditorViews => "编辑器视图增强",
            EToolCategory.SceneWorkflow => "场景工作流",
            EToolCategory.RuntimeDebug => "运行时调试",
            _ => category_.ToString()
        };

        private void DestroyTools()
        {
            _sceneLoaderPanel?.ApplyPendingChanges();
            _sceneLoaderPanel = null;
            if (_projectNotes) DestroyImmediate(_projectNotes);
            if (_hierarchyIcons) DestroyImmediate(_hierarchyIcons);
            if (_assetRenamer) DestroyImmediate(_assetRenamer);
            if (_dependencyGraph) DestroyImmediate(_dependencyGraph);
            if (_codePreview) DestroyImmediate(_codePreview);
            if (_playerPrefsEditor) DestroyImmediate(_playerPrefsEditor);
            if (_audioTrimmer) DestroyImmediate(_audioTrimmer);
            if (_timeScale) DestroyImmediate(_timeScale);
        }
    }
}
