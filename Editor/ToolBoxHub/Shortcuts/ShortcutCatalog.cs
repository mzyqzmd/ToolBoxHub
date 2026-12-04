using System;
using System.Collections.Generic;

namespace ToolBoxHub.Shortcuts
{
    /// <summary>快捷键中文功能名表：官方 ID 到中文名的静态映射，并提供官方 ID 的显示清洗。</summary>
    public static class ShortcutCatalog
    {
        private const string _mainMenuPrefix = "Main Menu/";

        private static readonly (string Id, string Name)[] _entries =
        {
            ("3D Viewport/Fly Mode Backward", "飞行模式后退"),
            ("3D Viewport/Fly Mode Down", "飞行模式下降"),
            ("3D Viewport/Fly Mode Forward", "飞行模式前进"),
            ("3D Viewport/Fly Mode Left", "飞行模式左移"),
            ("3D Viewport/Fly Mode Right", "飞行模式右移"),
            ("3D Viewport/Fly Mode Up", "飞行模式上升"),

            ("Android/Patch Package And Run", "修补并运行（Android）"),

            ("Animation/First Keyframe", "跳到首个关键帧"),
            ("Animation/Frame All", "全部显示"),
            ("Animation/Key Modified", "为已修改属性打关键帧"),
            ("Animation/Key Selected", "为选中属性打关键帧"),
            ("Animation/Last Keyframe", "跳到末个关键帧"),
            ("Animation/Next Frame", "下一帧"),
            ("Animation/Next Keyframe", "下一个关键帧"),
            ("Animation/Play Animation", "播放动画"),
            ("Animation/Previous Frame", "上一帧"),
            ("Animation/Previous Keyframe", "上一个关键帧"),
            ("Animation/Ripple (Clutch)", "波纹编辑（按住）"),
            ("Animation/Show Curves", "显示曲线"),
            ("Animation/Toggle Ripple", "切换波纹编辑"),

            ("Curve Editor/Frame All", "全部显示（曲线编辑器）"),

            ("Edit/CopyInsert", "复制（插入）"),
            ("Edit/Delete", "删除"),
            ("Edit/PasteInsert", "粘贴（插入）"),

            ("Grid/Decrease Grid Size", "减小网格尺寸"),
            ("Grid/Increase Grid Size", "增大网格尺寸"),
            ("Grid/Push To Grid", "吸附到网格"),

            ("Main Menu/Assets/Copy Path", "复制资源路径"),
            ("Main Menu/Assets/Create/TextMeshPro/Font Asset", "创建 TextMeshPro 字体资源"),
            ("Main Menu/Assets/Generate Lighting", "生成光照"),
            ("Main Menu/Assets/Properties...", "资源属性"),
            ("Main Menu/Assets/Refresh", "刷新资源"),

            ("Main Menu/Component/Add...", "添加组件"),

            ("Main Menu/Edit/Copy", "复制"),
            ("Main Menu/Edit/Cut", "剪切"),
            ("Main Menu/Edit/Deselect All", "取消全部选择"),
            ("Main Menu/Edit/Duplicate", "创建副本"),
            ("Main Menu/Edit/Find", "查找"),
            ("Main Menu/Edit/Frame Selected in Window under Cursor", "在鼠标所在窗口中聚焦选中项"),
            ("Main Menu/Edit/Invert Selection", "反选"),
            ("Main Menu/Edit/Lock View to Selected", "锁定视图到选中项"),
            ("Main Menu/Edit/Paste", "粘贴"),
            ("Main Menu/Edit/Paste As Child", "粘贴为子物体"),
            ("Main Menu/Edit/Pause", "暂停"),
            ("Main Menu/Edit/Play", "播放"),
            ("Main Menu/Edit/Redo", "重做"),
            ("Main Menu/Edit/Search/Search All...", "全局搜索"),
            ("Main Menu/Edit/Select All", "全选"),
            ("Main Menu/Edit/Select Children", "选择子物体"),
            ("Main Menu/Edit/Select Prefab Root", "选择预制体根节点"),
            ("Main Menu/Edit/Selection/Load Selection 0", "载入选择集 0"),
            ("Main Menu/Edit/Selection/Load Selection 1", "载入选择集 1"),
            ("Main Menu/Edit/Selection/Load Selection 2", "载入选择集 2"),
            ("Main Menu/Edit/Selection/Load Selection 3", "载入选择集 3"),
            ("Main Menu/Edit/Selection/Load Selection 4", "载入选择集 4"),
            ("Main Menu/Edit/Selection/Load Selection 5", "载入选择集 5"),
            ("Main Menu/Edit/Selection/Load Selection 6", "载入选择集 6"),
            ("Main Menu/Edit/Selection/Load Selection 7", "载入选择集 7"),
            ("Main Menu/Edit/Selection/Load Selection 8", "载入选择集 8"),
            ("Main Menu/Edit/Selection/Load Selection 9", "载入选择集 9"),
            ("Main Menu/Edit/Selection/Save Selection 0", "保存选择集 0"),
            ("Main Menu/Edit/Selection/Save Selection 1", "保存选择集 1"),
            ("Main Menu/Edit/Selection/Save Selection 2", "保存选择集 2"),
            ("Main Menu/Edit/Selection/Save Selection 3", "保存选择集 3"),
            ("Main Menu/Edit/Selection/Save Selection 4", "保存选择集 4"),
            ("Main Menu/Edit/Selection/Save Selection 5", "保存选择集 5"),
            ("Main Menu/Edit/Selection/Save Selection 6", "保存选择集 6"),
            ("Main Menu/Edit/Selection/Save Selection 7", "保存选择集 7"),
            ("Main Menu/Edit/Selection/Save Selection 8", "保存选择集 8"),
            ("Main Menu/Edit/Selection/Save Selection 9", "保存选择集 9"),
            ("Main Menu/Edit/Step", "单步执行"),
            ("Main Menu/Edit/Undo", "撤销"),
            ("Main Menu/Edit/Undo History", "撤销历史"),

            ("Main Menu/File/Build And Run", "构建并运行"),
            ("Main Menu/File/Build Settings...", "构建设置"),
            ("Main Menu/File/New Scene", "新建场景"),
            ("Main Menu/File/Open Scene", "打开场景"),
            ("Main Menu/File/Save", "保存"),
            ("Main Menu/File/Save As...", "另存为"),

            ("Main Menu/GameObject/Align With View", "与视图对齐"),
            ("Main Menu/GameObject/Create Empty", "创建空物体"),
            ("Main Menu/GameObject/Create Empty Child", "创建空子物体"),
            ("Main Menu/GameObject/Create Empty Parent", "创建空父物体"),
            ("Main Menu/GameObject/Move To View", "移动到视图"),
            ("Main Menu/GameObject/Set as first sibling", "设为第一个同级"),
            ("Main Menu/GameObject/Set as last sibling", "设为最后一个同级"),
            ("Main Menu/GameObject/Toggle Active State", "切换激活状态"),

            ("Main Menu/Window/Analysis/IMGUI Debugger", "IMGUI 调试器"),
            ("Main Menu/Window/Analysis/Profiler", "Profiler 性能分析器"),
            ("Main Menu/Window/Animation/Animation", "动画窗口"),
            ("Main Menu/Window/Audio/Audio Mixer", "音频混合器"),
            ("Main Menu/Window/General/Console", "控制台"),
            ("Main Menu/Window/General/Game", "Game 视图"),
            ("Main Menu/Window/General/Hierarchy", "Hierarchy 层级窗口"),
            ("Main Menu/Window/General/Inspector", "Inspector 检查器"),
            ("Main Menu/Window/General/Project", "Project 项目窗口"),
            ("Main Menu/Window/General/Scene", "Scene 场景视图"),
            ("Main Menu/Window/General/Services", "Services 服务窗口"),
            ("Main Menu/Window/MCP for Unity/Toggle MCP Window", "切换 MCP for Unity 窗口"),
            ("Main Menu/Window/Next Window", "下一个窗口"),
            ("Main Menu/Window/Previous Window", "上一个窗口"),
            ("Main Menu/Window/Rendering/Lighting", "光照窗口"),

            ("Overlays/Show Overlay Menu", "显示叠加层菜单"),
            ("Overlays/Toggle All Overlays", "切换全部叠加层"),

            ("ParticleSystem/Forward", "前进（粒子系统）"),
            ("ParticleSystem/Play", "播放（粒子系统）"),
            ("ParticleSystem/Restart", "重新开始（粒子系统）"),
            ("ParticleSystem/Reverse", "倒放（粒子系统）"),
            ("ParticleSystem/Stop", "停止（粒子系统）"),

            ("Profiling/Profiler/RecordToggle", "切换 Profiler 录制"),

            ("Project Browser/Create/Folder", "新建文件夹"),

            ("Scene Picking/Toggle Picking On Selection And Descendants", "切换选中项及子项可拾取"),

            ("Scene View/Locked Pan Focus Tool", "锁定聚焦平移工具"),
            ("Scene View/Locked Pan Tool", "锁定平移工具"),
            ("Scene View/Pan Focus Tool", "聚焦平移工具"),
            ("Scene View/Picking Additive", "加选拾取"),
            ("Scene View/Picking Normal", "普通拾取"),
            ("Scene View/Picking Subtractive", "减选拾取"),
            ("Scene View/Rect Selection Additive", "框选加选"),
            ("Scene View/Rect Selection Normal", "框选"),
            ("Scene View/Rect Selection Subtractive", "框选减选"),
            ("Scene View/Temporary FPS Tool", "临时 FPS 工具"),
            ("Scene View/Temporary Orbit Tool", "临时环绕工具"),
            ("Scene View/Temporary Pan Tool 1", "临时平移工具 1"),
            ("Scene View/Temporary Pan Tool 2", "临时平移工具 2"),
            ("Scene View/Temporary Pan Tool 3", "临时平移工具 3"),
            ("Scene View/Temporary Pan Tool 4", "临时平移工具 4"),
            ("Scene View/Temporary Pan Tool for 2D Mode 1", "2D 模式临时平移工具 1"),
            ("Scene View/Temporary Pan Tool for 2D Mode 2", "2D 模式临时平移工具 2"),
            ("Scene View/Temporary Zoom Tool 1", "临时缩放工具 1"),
            ("Scene View/Temporary Zoom Tool 2", "临时缩放工具 2"),
            ("Scene View/Toggle 2D Mode", "切换 2D 模式"),
            ("Scene View/Toggle Vertex Snapping", "切换顶点吸附"),
            ("Scene View/Vertex Snapping", "顶点吸附"),

            ("Scene Visibility/Toggle Isolation On Selection And Descendants", "隔离选中项及子项"),
            ("Scene Visibility/Toggle Selection And Descendants Visibility", "切换选中项及子项可见性"),

            ("Search/Toggle Sync Search View", "切换同步搜索视图"),

            ("ShaderGraph/ShaderGraph: Save", "保存（ShaderGraph）"),
            ("ShaderGraph/ShaderGraph: Save As...", "另存为（ShaderGraph）"),

            ("Snap/Toggle Grid Snap", "切换网格吸附"),

            ("Stage/Enter Prefab Mode", "进入预制体模式"),

            ("Terrain/Decrease Brush Opacity", "减小笔刷不透明度"),
            ("Terrain/Detail Brush", "细节笔刷"),
            ("Terrain/Grow Brush Size", "增大笔刷尺寸"),
            ("Terrain/Increase Brush Opacity", "增大笔刷不透明度"),
            ("Terrain/Next Brush", "下一个笔刷"),
            ("Terrain/Next Detail", "下一个细节"),
            ("Terrain/Paint Holes", "绘制孔洞"),
            ("Terrain/Paint Texture", "绘制纹理"),
            ("Terrain/Previous Brush", "上一个笔刷"),
            ("Terrain/Previous Detail", "上一个细节"),
            ("Terrain/Raise or Lower Terrain", "升高或降低地形"),
            ("Terrain/Set Height", "设置高度"),
            ("Terrain/Shrink Brush Size", "缩小笔刷尺寸"),
            ("Terrain/Smooth Height", "平滑高度"),
            ("Terrain/Stamp Terrain", "印章地形"),
            ("Terrain/Tree Brush", "树木笔刷"),

            ("Timeline/Editing/Split", "分割片段"),
            ("Timeline/Editing/TrimEnd", "修剪结尾"),
            ("Timeline/Editing/TrimStart", "修剪开头"),
            ("Timeline/FrameAll", "全部显示"),
            ("Timeline/GotoEnd", "跳到末尾"),
            ("Timeline/GotoStart", "跳到开头"),
            ("Timeline/Jog", "拖动预览"),
            ("Timeline/MatchContent", "匹配内容"),
            ("Timeline/MoveDown", "向下移动"),
            ("Timeline/MoveLeft", "向左移动"),
            ("Timeline/MoveRight", "向右移动"),
            ("Timeline/MoveUp", "向上移动"),
            ("Timeline/NextFrame", "下一帧"),
            ("Timeline/NextKey", "下一个关键帧"),
            ("Timeline/Play", "播放"),
            ("Timeline/PrevFrame", "上一帧"),
            ("Timeline/PrevKey", "上一个关键帧"),
            ("Timeline/SelectDown", "向下扩展选择"),
            ("Timeline/SelectLeft", "向左扩展选择"),
            ("Timeline/SelectRight", "向右扩展选择"),
            ("Timeline/SelectUp", "向上扩展选择"),
            ("Timeline/ToggleClipTrackArea", "切换片段轨道区域"),
            ("Timeline/ToggleLock", "切换锁定"),
            ("Timeline/ToggleMute", "切换静音"),
            ("Timeline/ZoomIn", "放大"),
            ("Timeline/ZoomOut", "缩小"),

            ("Tools/Move", "移动工具"),
            ("Tools/Rect", "矩形工具"),
            ("Tools/Rotate", "旋转工具"),
            ("Tools/Scale", "缩放工具"),
            ("Tools/Toggle Pivot Orientation", "切换枢轴朝向"),
            ("Tools/Toggle Pivot Position", "切换枢轴位置"),
            ("Tools/Transform", "变换工具"),
            ("Tools/View", "视图工具"),

            ("TrailRenderer/Play", "播放（拖尾）"),
            ("TrailRenderer/Restart", "重新开始（拖尾）"),
            ("TrailRenderer/Stop", "停止（拖尾）"),

            ("URP/Decal: Handle changing pivot position and UVs", "贴花：调整枢轴位置与 UV"),
            ("URP/Decal: Handle changing size cropping UV", "贴花：调整裁剪 UV 尺寸"),
            ("URP/Decal: Handle changing size stretching UV", "贴花：调整拉伸 UV 尺寸"),
            ("URP/Decal: Handle swap between cropping and stretching UV", "贴花：切换裁剪与拉伸 UV"),
            ("URP/Decal: Stop Editing", "贴花：停止编辑"),

            ("UVCS/ShowIncomingChangesView", "显示传入更改视图"),
            ("UVCS/ShowPendingChangesView", "显示待提交更改视图"),

            ("Version Control/Submit Changeset (from Changeset Window)", "提交变更集（变更集窗口）"),
            ("VersionControl/RefreshWindow", "刷新版本控制窗口"),

            ("Window/Capture frame with RenderDoc", "用 RenderDoc 捕获帧"),
            ("Window/Maximize View", "最大化视图"),
            ("Window/UI Toolkit/Debugger", "UI Toolkit 调试器")
        };

        private static readonly Dictionary<string, string> _displayNames = BuildDisplayNames();

        /// <summary>表中登记的全部官方 ID，用于统计当前 Unity 版本下不可用的条目。</summary>
        public static IEnumerable<string> AllIds => _displayNames.Keys;

        #region 中文功能名查询
        /// <summary>查询官方 ID 对应的中文功能名。</summary>
        public static bool TryGetDisplayName(string id_, out string name_) => _displayNames.TryGetValue(id_, out name_);

        /// <summary>去掉官方 ID 中的主菜单前缀，得到用于展示的英文名。</summary>
        public static string CleanEnglishName(string id_)
        {
            if (string.IsNullOrEmpty(id_)) return string.Empty;
            return id_.StartsWith(_mainMenuPrefix, StringComparison.Ordinal) ? id_.Substring(_mainMenuPrefix.Length) : id_;
        }
        #endregion

        private static Dictionary<string, string> BuildDisplayNames()
        {
            var map = new Dictionary<string, string>(_entries.Length, StringComparer.Ordinal);
            foreach (var (id, name) in _entries) map[id] = name;
            return map;
        }
    }
}
