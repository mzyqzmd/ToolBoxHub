using System;

namespace ToolBoxHub.Shortcuts
{
    /// <summary>单条快捷键快照：官方 ID、中文功能名、清洗后的英文名、按键文本与分类信息。</summary>
    [Serializable]
    public sealed class ShortcutEntry
    {
        public string id;
        public string displayName;
        public string englishName;
        public string bindingText;
        public bool isOverridden;
        public string categoryName;
        public int categoryOrder;
        public string[] keyTokens;
    }
}
