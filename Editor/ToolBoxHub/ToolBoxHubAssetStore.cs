using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub
{
    /// <summary>
    /// ToolBoxHub 配置资产统一入口：集中处理路径、加载、默认值补全与延迟落盘。
    /// </summary>
    internal static class ToolBoxHubAssetStore
    {
        private const string _dataRoot = "Assets/Editor/ToolBoxHub";
        private static readonly Dictionary<string, ScriptableObject> _pendingAssets = new();

        public static T LoadOrCreate<T>(string relativePath_, Func<T> factory_, Action<T> initializer_ = null) where T : ScriptableObject
        {
            string path = $"{_dataRoot}/{relativePath_}";
            if (AssetDatabase.LoadAssetAtPath<T>(path) is T existing)
            {
                initializer_?.Invoke(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }
            if (_pendingAssets.TryGetValue(path, out ScriptableObject pending) && pending is T cached)
                return cached;

            T asset = factory_();
            initializer_?.Invoke(asset);
            _pendingAssets[path] = asset;
            EditorApplication.delayCall += () => PersistAsset(path, asset);
            return asset;
        }

        private static void PersistAsset(string path_, ScriptableObject asset_)
        {
            if (!asset_) return;
            _pendingAssets.Remove(path_);
            if (AssetDatabase.LoadMainAssetAtPath(path_) != null) return;
            EnsureParentFolder(path_);
            AssetDatabase.CreateAsset(asset_, path_);
            AssetDatabase.SaveAssets();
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
