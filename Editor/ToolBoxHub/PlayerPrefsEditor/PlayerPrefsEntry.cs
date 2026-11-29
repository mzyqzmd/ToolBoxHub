using System;

namespace ToolBoxHub.PlayerPrefsEditor
{
    /// <summary>单条 PlayerPrefs 数据：显示键名、注册表原名、类型与可编辑值。</summary>
    [Serializable]
    public sealed class PlayerPrefsEntry
    {
        public string key;
        public string rawKey;
        public EPlayerPrefsValueType type;
        public string value;
        public string originalValue;

        public bool IsDirty => value != originalValue;
    }
}
