using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;
#if UNITY_EDITOR_WIN
using Microsoft.Win32;
#endif

namespace ToolBoxHub.PlayerPrefsEditor
{
    /// <summary>Windows 编辑器 PlayerPrefs 注册表只读扫描与值解析。</summary>
    public static class PlayerPrefsRegistryReader
    {
        public static bool IsSupported => Application.platform == RuntimePlatform.WindowsEditor;

        public static string RegistryPath => $@"Software\Unity\UnityEditor\{PlayerSettings.companyName}\{PlayerSettings.productName}";

        #region 注册表扫描
        public static bool TryRead(out List<PlayerPrefsEntry> entries_, out string error_)
        {
            entries_ = new List<PlayerPrefsEntry>();
            error_ = string.Empty;
#if UNITY_EDITOR_WIN
            if (!IsSupported)
            {
                error_ = "当前平台不支持注册表扫描，仅 Windows 编辑器可用。";
                return false;
            }

            string path = RegistryPath;
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(path))
            {
                if (key == null)
                {
                    error_ = $"未找到注册表项 HKCU\\{path}，当前工程尚无 PlayerPrefs 数据。";
                    return false;
                }

                foreach (string rawName in key.GetValueNames())
                {
                    if (string.IsNullOrEmpty(rawName)) continue;
                    if (rawName.StartsWith("unity.", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!TryGetDisplayName(rawName, out string displayName)) continue;
                    if (!TryDecode(key.GetValue(rawName), key.GetValueKind(rawName), out EPlayerPrefsValueType type, out string value)) continue;
                    entries_.Add(new PlayerPrefsEntry
                    {
                        key = displayName,
                        rawKey = rawName,
                        type = type,
                        value = value,
                        originalValue = value
                    });
                }
            }

            entries_.Sort((a_, b_) => string.Compare(a_.key, b_.key, StringComparison.OrdinalIgnoreCase));
            return true;
#else
            error_ = "当前平台不支持注册表扫描，仅 Windows 编辑器可用。";
            return false;
#endif
        }
        #endregion

        #region 键名与值解析
        private static bool TryGetDisplayName(string rawName_, out string displayName_)
        {
            displayName_ = rawName_;
            int index = rawName_.LastIndexOf("_h", StringComparison.Ordinal);
            if (index <= 0 || index + 2 >= rawName_.Length) return false;
            for (int i = index + 2; i < rawName_.Length; i++)
                if (!char.IsDigit(rawName_[i])) return false;
            displayName_ = rawName_.Substring(0, index);
            return displayName_.Length > 0;
        }

#if UNITY_EDITOR_WIN
        private static bool TryDecode(object rawValue_, RegistryValueKind kind_, out EPlayerPrefsValueType type_, out string value_)
        {
            type_ = EPlayerPrefsValueType.String;
            value_ = string.Empty;
            switch (kind_)
            {
                case RegistryValueKind.DWord:
                case RegistryValueKind.QWord:
                    type_ = EPlayerPrefsValueType.Int;
                    value_ = rawValue_ == null ? "0" : Convert.ToInt64(rawValue_, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                    return true;
                case RegistryValueKind.Binary:
                    return TryDecodeBinary(rawValue_ as byte[], out type_, out value_);
                case RegistryValueKind.String:
                case RegistryValueKind.ExpandString:
                    value_ = rawValue_ == null ? string.Empty : rawValue_.ToString();
                    return true;
                default:
                    value_ = rawValue_ == null ? string.Empty : rawValue_.ToString();
                    return true;
            }
        }

        private static bool TryDecodeBinary(byte[] bytes_, out EPlayerPrefsValueType type_, out string value_)
        {
            type_ = EPlayerPrefsValueType.String;
            value_ = string.Empty;
            if (bytes_ == null || bytes_.Length == 0) return true;
            if (IsLikelyFloat(bytes_))
            {
                type_ = EPlayerPrefsValueType.Float;
                value_ = BitConverter.ToSingle(bytes_, 0).ToString("R", CultureInfo.InvariantCulture);
                return true;
            }
            value_ = Encoding.UTF8.GetString(bytes_).TrimEnd('\0');
            return true;
        }

        private static bool IsLikelyFloat(byte[] bytes_)
        {
            if (bytes_.Length != 4) return false;
            if (bytes_[3] != 0) return true;
            for (int i = 0; i < 3; i++)
                if (bytes_[i] < 0x20 || bytes_[i] > 0x7E) return true;
            return false;
        }
#endif
        #endregion
    }
}
