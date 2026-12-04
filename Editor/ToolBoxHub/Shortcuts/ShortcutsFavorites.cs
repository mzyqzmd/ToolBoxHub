using System;
using System.Collections.Generic;
using UnityEditor;

namespace ToolBoxHub.Shortcuts
{
    /// <summary>收藏的快捷键集合：读写 EditorPrefs，变更时通知面板刷新。</summary>
    public static class ShortcutsFavorites
    {
        private const string _prefKey = "ToolBoxHub.Shortcuts.Favorites";

        private static HashSet<string> _ids;

        public static event Action Changed;

        public static bool IsFavorite(string id_) => Ids.Contains(id_);

        #region 收藏读写
        /// <summary>切换某条快捷键的收藏状态并落盘。</summary>
        public static void Toggle(string id_)
        {
            if (string.IsNullOrEmpty(id_)) return;
            if (!Ids.Remove(id_)) Ids.Add(id_);
            Save();
            Changed?.Invoke();
        }
        #endregion

        private static HashSet<string> Ids => _ids ??= Load();

        private static HashSet<string> Load()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            string value = EditorPrefs.GetString(_prefKey, string.Empty);
            if (string.IsNullOrEmpty(value)) return ids;
            foreach (string part in value.Split('|'))
                if (!string.IsNullOrEmpty(part)) ids.Add(Uri.UnescapeDataString(part));
            return ids;
        }

        private static void Save()
        {
            var parts = new string[Ids.Count];
            int index = 0;
            foreach (string id in Ids) parts[index++] = Uri.EscapeDataString(id);
            EditorPrefs.SetString(_prefKey, string.Join("|", parts));
        }
    }
}
