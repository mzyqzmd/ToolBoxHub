using System;
using System.Collections.Generic;

namespace ToolBoxHub.Shortcuts
{
    /// <summary>分类映射：官方 ID 前缀到中文分类名与排序权重，未知前缀回退为原文。</summary>
    public static class ShortcutContextMap
    {
        private const string _mainMenuPrefix = "Main Menu/";
        private const int _fallbackOrder = 900;

        private static readonly Dictionary<string, (string Name, int Order)> _categories = new(StringComparer.Ordinal)
        {
            { "Main Menu/File", ("主菜单 · 文件", 10) },
            { "Main Menu/Edit", ("主菜单 · 编辑", 11) },
            { "Main Menu/Assets", ("主菜单 · 资产", 12) },
            { "Main Menu/GameObject", ("主菜单 · GameObject", 13) },
            { "Main Menu/Component", ("主菜单 · 组件", 14) },
            { "Main Menu/Window", ("主菜单 · 窗口", 15) },
            { "Scene View", ("场景视图", 20) },
            { "Tools", ("工具栏", 21) },
            { "3D Viewport", ("视口飞行", 22) },
            { "Grid", ("网格", 23) },
            { "Snap", ("吸附", 24) },
            { "Overlays", ("叠加层", 25) },
            { "Scene Visibility", ("场景可见性", 26) },
            { "Scene Picking", ("场景拾取", 27) },
            { "Hierarchy View", ("层级窗口", 30) },
            { "Project Browser", ("项目窗口", 31) },
            { "Animation", ("动画", 32) },
            { "Curve Editor", ("曲线编辑器", 33) },
            { "Timeline", ("时间轴", 34) },
            { "Terrain", ("地形", 35) },
            { "ParticleSystem", ("粒子系统", 36) },
            { "TrailRenderer", ("拖尾渲染", 37) },
            { "Profiling", ("性能分析", 38) },
            { "Search", ("搜索", 39) },
            { "Stage", ("预制体阶段", 40) },
            { "ShaderGraph", ("ShaderGraph", 41) },
            { "URP", ("URP", 42) },
            { "UVCS", ("Unity 版本控制", 43) },
            { "Version Control", ("版本控制", 44) },
            { "VersionControl", ("版本控制（窗口）", 45) },
            { "Android", ("Android", 46) },
            { "Edit", ("文本编辑", 47) },
            { "Window", ("通用窗口", 48) }
        };

        #region 分类映射
        /// <summary>解析官方 ID 的中文分类名与排序权重。</summary>
        public static bool TryGetCategory(string id_, out string name_, out int order_)
        {
            string key = GetCategoryKey(id_);
            if (_categories.TryGetValue(key, out var category))
            {
                name_ = category.Name;
                order_ = category.Order;
                return true;
            }
            name_ = key;
            order_ = _fallbackOrder;
            return false;
        }
        #endregion

        private static string GetCategoryKey(string id_)
        {
            if (string.IsNullOrEmpty(id_)) return string.Empty;
            if (!id_.StartsWith(_mainMenuPrefix, StringComparison.Ordinal)) return GetFirstSegment(id_);
            int start = _mainMenuPrefix.Length;
            int end = id_.IndexOf('/', start);
            return end < 0 ? id_ : id_.Substring(0, end);
        }

        private static string GetFirstSegment(string id_)
        {
            int end = id_.IndexOf('/');
            return end < 0 ? id_ : id_.Substring(0, end);
        }
    }
}
