using UnityEngine;

namespace ToolBoxHub.ComponentNav
{
    /// <summary>导航条单个条目：对应 Inspector 组件编辑器列表中的一个下标。</summary>
    public struct ComponentNavEntry
    {
        public int editorIndex;      // ActiveEditorTracker 下标，跳转与折叠的唯一键
        public string displayName;
        public Texture icon;
        public bool isExpanded;
        public bool isMissingScript;
        public Component component;
    }
}
