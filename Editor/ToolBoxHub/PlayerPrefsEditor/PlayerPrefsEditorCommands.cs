using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ToolBoxHub.PlayerPrefsEditor
{
    /// <summary>PlayerPrefs 命令：统一扫描、读取、新增、修改与删除入口。</summary>
    public static class PlayerPrefsEditorCommands
    {
        #region 读取
        public static List<PlayerPrefsEntry> Scan(out string error_)
        {
            PlayerPrefsRegistryReader.TryRead(out List<PlayerPrefsEntry> entries, out error_);
            return entries;
        }
        #endregion

        #region 写入
        public static bool TryAdd(string key_, EPlayerPrefsValueType type_, string value_, out PlayerPrefsEntry entry_, out string error_)
        {
            entry_ = null;
            error_ = string.Empty;
            if (string.IsNullOrWhiteSpace(key_))
            {
                error_ = "键名不能为空。";
                return false;
            }
            if (key_.StartsWith("unity.", StringComparison.OrdinalIgnoreCase))
            {
                error_ = "键名不能以 unity. 开头。";
                return false;
            }
            if (PlayerPrefs.HasKey(key_))
            {
                error_ = "键已存在，请使用行内编辑。";
                return false;
            }
            if (!TryParseValue(value_, type_, out object parsed, out error_)) return false;

            WriteValue(key_, type_, parsed);
            PlayerPrefs.Save();
            entry_ = new PlayerPrefsEntry
            {
                key = key_,
                rawKey = key_,
                type = type_,
                value = value_,
                originalValue = value_
            };
            return true;
        }

        public static bool TryApply(PlayerPrefsEntry entry_, out string error_)
        {
            error_ = string.Empty;
            if (!TryParseValue(entry_.value, entry_.type, out object parsed, out error_)) return false;
            WriteValue(entry_.key, entry_.type, parsed);
            PlayerPrefs.Save();
            entry_.originalValue = entry_.value;
            return true;
        }

        public static void Delete(string key_)
        {
            PlayerPrefs.DeleteKey(key_);
            PlayerPrefs.Save();
        }
        #endregion

        #region 值解析
        private static bool TryParseValue(string value_, EPlayerPrefsValueType type_, out object parsed_, out string error_)
        {
            parsed_ = null;
            error_ = string.Empty;
            switch (type_)
            {
                case EPlayerPrefsValueType.Int:
                    if (int.TryParse(value_, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue))
                    {
                        parsed_ = intValue;
                        return true;
                    }
                    error_ = "请输入有效整数。";
                    return false;
                case EPlayerPrefsValueType.Float:
                    if (float.TryParse(value_, NumberStyles.Float, CultureInfo.InvariantCulture, out float floatValue))
                    {
                        parsed_ = floatValue;
                        return true;
                    }
                    error_ = "请输入有效浮点数。";
                    return false;
                default:
                    parsed_ = value_ ?? string.Empty;
                    return true;
            }
        }

        private static void WriteValue(string key_, EPlayerPrefsValueType type_, object value_)
        {
            switch (type_)
            {
                case EPlayerPrefsValueType.Int:
                    PlayerPrefs.SetInt(key_, (int)value_);
                    break;
                case EPlayerPrefsValueType.Float:
                    PlayerPrefs.SetFloat(key_, (float)value_);
                    break;
                default:
                    PlayerPrefs.SetString(key_, (string)value_);
                    break;
            }
        }
        #endregion
    }
}
