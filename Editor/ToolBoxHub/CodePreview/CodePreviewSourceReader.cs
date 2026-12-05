using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.CodePreview
{
    /// <summary>
    /// 代码预览源读取器：统一按资源磁盘路径读取源码，避免依赖导入对象类型。
    /// </summary>
    public static class CodePreviewSourceReader
    {
        private static readonly Dictionary<int, string> _pathCache = new Dictionary<int, string>();

        #region 对外入口
        /// <summary>
        /// 读取目标对象对应的源码文本；优先磁盘源文件，失败时回退 TextAsset.text。
        /// </summary>
        public static string Read(UnityEngine.Object target_)
        {
            if (target_ == null) return string.Empty;
            if (target_ is AssetImporter importer) return ReadByPath(importer.assetPath);
            string source = ReadByPath(ResolveAssetPath(target_));
            if (!string.IsNullOrEmpty(source)) return source;
            return target_ is TextAsset asset ? asset.text ?? string.Empty : string.Empty;
        }
        #endregion

        private static string ResolveAssetPath(UnityEngine.Object target_)
        {
            string path = AssetDatabase.GetAssetPath(target_);
            if (IsPhysicalAssetPath(path)) return path;
            string fallback = FindGeneratedAssetPath(target_);
            return string.IsNullOrEmpty(fallback) ? path : fallback;
        }

        private static bool IsPhysicalAssetPath(string assetPath_)
        {
            return !string.IsNullOrEmpty(assetPath_) && File.Exists(ToFullPath(assetPath_));
        }

        private static string ReadByPath(string assetPath_)
        {
            if (string.IsNullOrEmpty(assetPath_)) return string.Empty;
            string fullPath = ToFullPath(assetPath_);
            if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath)) return string.Empty;
            try
            {
                return File.ReadAllText(fullPath, Encoding.UTF8);
            }
            catch (IOException)
            {
                return string.Empty;
            }
            catch (UnauthorizedAccessException)
            {
                return string.Empty;
            }
            catch (ArgumentException)
            {
                return string.Empty;
            }
        }

        private static string ToFullPath(string assetPath_)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            if (assetPath_.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                return Path.GetFullPath(Path.Combine(projectRoot, assetPath_));
            UnityEditor.PackageManager.PackageInfo package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(assetPath_);
            if (package == null) return string.Empty;
            string packageRoot = Path.IsPathRooted(package.resolvedPath)
                ? package.resolvedPath
                : Path.GetFullPath(Path.Combine(projectRoot, package.resolvedPath));
            string relative = assetPath_.Substring(package.name.Length + 1);
            return Path.GetFullPath(Path.Combine(packageRoot, relative));
        }

        private static string FindGeneratedAssetPath(UnityEngine.Object target_)
        {
            int instanceId = target_.GetInstanceID();
            if (_pathCache.TryGetValue(instanceId, out string cached) && IsPhysicalAssetPath(cached)) return cached;
            string[] paths = AssetDatabase.GetAllAssetPaths();
            foreach (string path in paths)
            {
                if (!IsGraphAssetPath(path)) continue;
                foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset != target_) continue;
                    _pathCache[instanceId] = path;
                    return path;
                }
            }
            return string.Empty;
        }

        private static bool IsGraphAssetPath(string path_)
            => path_.EndsWith(".shadergraph", StringComparison.OrdinalIgnoreCase)
               || path_.EndsWith(".shadersubgraph", StringComparison.OrdinalIgnoreCase);
    }
}
