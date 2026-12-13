using System;
using System.Collections.Generic;

namespace ToolBoxHub.ProjectNotes
{
    /// <summary>
    /// 单条项目笔记数据：标题、正文块、标签与置顶标记。body 保留用于旧数据迁移。
    /// </summary>
    [Serializable]
    public sealed class ProjectNoteEntry
    {
        public string title = "新笔记";
        public string body = string.Empty;
        public List<ProjectNoteBlock> blocks = new();
        public string tag = "Note";
        public bool isPinned;
    }
}
