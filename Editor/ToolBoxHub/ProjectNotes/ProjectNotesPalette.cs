using UnityEngine;

namespace ToolBoxHub.ProjectNotes
{
    /// <summary>
    /// 标签色点配色：默认标签固定色，自定义标签按标签名确定性哈希取色。
    /// </summary>
    public static class ProjectNotesPalette
    {
        private static readonly Color _todoColor = new Color32(0xF1, 0x4C, 0x4C, 0xFF);
        private static readonly Color _tipColor = new Color32(0x37, 0x94, 0xFF, 0xFF);
        private static readonly Color _noteColor = new Color32(0x4E, 0xC9, 0xB0, 0xFF);
        private static readonly Color[] _customColors =
        {
            new Color32(0xCC, 0xA7, 0x00, 0xFF),
            new Color32(0xC5, 0x86, 0xC0, 0xFF),
            new Color32(0x6A, 0x99, 0x55, 0xFF)
        };

        #region 标签配色
        public static Color GetTagColor(string tag_)
        {
            if (tag_ == "TODO") return _todoColor;
            if (tag_ == "Tip") return _tipColor;
            if (tag_ == "Note") return _noteColor;
            if (string.IsNullOrEmpty(tag_)) return _customColors[0];
            unchecked
            {
                int hash = 17;
                for (int i = 0; i < tag_.Length; i++)
                    hash = hash * 31 + tag_[i];
                return _customColors[(hash & 0x7fffffff) % _customColors.Length];
            }
        }
        #endregion
    }
}
