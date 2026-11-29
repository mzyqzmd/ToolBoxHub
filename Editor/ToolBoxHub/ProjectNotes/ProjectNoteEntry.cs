using System;

namespace ToolBoxHub.ProjectNotes
{
    /// <summary>
    /// 单条项目笔记数据：标题、正文、标签与置顶标记。
    /// </summary>
    [Serializable]
    public sealed class ProjectNoteEntry
    {
        public string title = "新笔记";
        public string body = string.Empty;
        public string tag = "Note";
        public bool isPinned;
    }
}
