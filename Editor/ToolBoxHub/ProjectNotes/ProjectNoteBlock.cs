using System;

namespace ToolBoxHub.ProjectNotes
{
    /// <summary>
    /// 单条笔记块数据：类型、文本或图片资源路径。
    /// </summary>
    [Serializable]
    public sealed class ProjectNoteBlock
    {
        public ENoteBlockType type;
        public string text = string.Empty;
        public string imagePath = string.Empty;
        public float height;
    }
}
