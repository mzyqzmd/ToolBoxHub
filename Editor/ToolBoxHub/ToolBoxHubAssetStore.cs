using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub
{
    /// <summary>
    /// ToolBoxHub 配置资产统一入口：集中处理路径、目录创建、加载与默认值补全。
    /// </summary>
    internal static class ToolBoxHubAssetStore
    {
        private const string _dataRoot = "Assets/Editor/ToolBoxHub";

        public static T LoadOrCreate<T>(string relativePath_, Func<T> factory_, Action<T> initializer_ = null) where T : ScriptableObject
        {
            string path = $"{_dataRoot}/{relativePath_}";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                EnsureParentFolder(path);
                asset = factory_();
                AssetDatabase.CreateAsset(asset, path);
            }
            initializer_?.Invoke(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static void EnsureParentFolder(string path_)
        {
            string parent = Path.GetDirectoryName(path_)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent) || AssetDatabase.IsValidFolder(parent)) return;

            string[] parts = parent.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
