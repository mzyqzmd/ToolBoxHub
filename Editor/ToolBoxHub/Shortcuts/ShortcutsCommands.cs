using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace ToolBoxHub.Shortcuts
{
    /// <summary>快捷键数据采集与过滤：枚举已绑定条目生成快照，并提供唯一的搜索与筛选入口。</summary>
    public static class ShortcutsCommands
    {
        private const string _officialShortcutsMenu = "Edit/Shortcuts...";
        private const int _initialCapacity = 256;

        private static readonly char[] _tokenSeparators = { '+', ' ', '\t' };

        private static List<ShortcutEntry> _snapshot;
        private static bool _dirty = true;
        private static bool _subscribed;
        private static bool _warned;
        private static int _unavailableCount;

        /// <summary>中文名表中在当前 Unity 会话下未匹配到官方 ID 的条目数量。</summary>
        public static int UnavailableCount => _unavailableCount;

        #region 快照
        /// <summary>获取当前已绑定快捷键的快照；绑定或 profile 变化后下次调用自动重建。</summary>
        public static List<ShortcutEntry> GetSnapshot()
        {
            EnsureSubscribed();
            if (_dirty || _snapshot == null)
            {
                _dirty = false;
                _snapshot = BuildSnapshot();
            }
            return _snapshot;
        }

        public static void MarkDirty() => _dirty = true;

        /// <summary>打开 Unity 官方快捷键窗口，改键请在该窗口内完成。</summary>
        public static void OpenOfficialShortcutsWindow() => EditorApplication.ExecuteMenuItem(_officialShortcutsMenu);
        #endregion

        #region 搜索与筛选
        /// <summary>按关键字过滤条目：按快捷键模式要求输入的每个片段都出现在按键文本中，按功能名称模式做子串匹配。</summary>
        public static List<ShortcutEntry> Filter(List<ShortcutEntry> source_, string keyword_, EShortcutSearchMode mode_)
        {
            var result = new List<ShortcutEntry>(source_.Count);
            string text = keyword_ == null ? string.Empty : keyword_.Trim();
            string[] tokens = mode_ == EShortcutSearchMode.ByKey ? Tokenize(text) : Array.Empty<string>();
            foreach (ShortcutEntry entry in source_)
            {
                if (text.Length > 0 && !Matches(entry, text, tokens, mode_)) continue;
                result.Add(entry);
            }
            return result;
        }
        #endregion

        private static List<ShortcutEntry> BuildSnapshot()
        {
            var entries = new List<ShortcutEntry>(_initialCapacity);
            var available = new HashSet<string>(StringComparer.Ordinal);
            _unavailableCount = 0;
            try
            {
                IShortcutManager manager = ShortcutManager.instance;
                foreach (string id in manager.GetAvailableShortcutIds())
                {
                    available.Add(id);
                    string bindingText = manager.GetShortcutBinding(id).ToString();
                    if (string.IsNullOrEmpty(bindingText)) continue;
                    entries.Add(CreateEntry(manager, id, bindingText));
                }
            }
            catch (Exception exception)
            {
                WarnOnce(exception);
            }
            foreach (string id in ShortcutCatalog.AllIds)
                if (!available.Contains(id)) _unavailableCount++;
            entries.Sort(CompareEntries);
            return entries;
        }

        private static ShortcutEntry CreateEntry(IShortcutManager manager_, string id_, string bindingText_)
        {
            var entry = new ShortcutEntry
            {
                id = id_,
                englishName = ShortcutCatalog.CleanEnglishName(id_),
                bindingText = bindingText_,
                isOverridden = manager_.IsShortcutOverridden(id_),
                keyTokens = Tokenize(bindingText_)
            };
            entry.displayName = ShortcutCatalog.TryGetDisplayName(id_, out string name) ? name : entry.englishName;
            ShortcutContextMap.TryGetCategory(id_, out entry.categoryName, out entry.categoryOrder);
            return entry;
        }

        private static int CompareEntries(ShortcutEntry a_, ShortcutEntry b_)
        {
            if (a_.categoryOrder != b_.categoryOrder) return a_.categoryOrder.CompareTo(b_.categoryOrder);
            int byCategory = string.Compare(a_.categoryName, b_.categoryName, StringComparison.Ordinal);
            return byCategory != 0 ? byCategory : string.Compare(a_.englishName, b_.englishName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool Matches(ShortcutEntry entry_, string keyword_, string[] tokens_, EShortcutSearchMode mode_)
        {
            if (mode_ == EShortcutSearchMode.ByKey)
            {
                foreach (string token in tokens_)
                    if (Array.IndexOf(entry_.keyTokens, token) < 0) return false;
                return true;
            }
            return entry_.displayName.IndexOf(keyword_, StringComparison.OrdinalIgnoreCase) >= 0
                || entry_.englishName.IndexOf(keyword_, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string[] Tokenize(string text_)
        {
            if (string.IsNullOrEmpty(text_)) return Array.Empty<string>();
            string[] parts = text_.Split(_tokenSeparators, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++) parts[i] = parts[i].ToLowerInvariant();
            return parts;
        }

        private static void EnsureSubscribed()
        {
            if (_subscribed) return;
            _subscribed = true;
            IShortcutManager manager = ShortcutManager.instance;
            manager.shortcutBindingChanged += _ => _dirty = true;
            manager.activeProfileChanged += _ => _dirty = true;
        }

        private static void WarnOnce(Exception exception_)
        {
            if (_warned) return;
            _warned = true;
            Debug.LogWarning($"[Shortcuts] 读取快捷键失败：{exception_.Message}");
        }
    }
}
