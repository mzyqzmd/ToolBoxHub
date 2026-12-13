using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.ProjectNotes
{
    /// <summary>
    /// 项目笔记图片导入工具：把外部图片或项目内图片复制到 Images 目录并返回资源路径。
    /// </summary>
    public static class ProjectNoteImageImporter
    {
        private const string _imagesFolder = "Assets/Editor/ToolBoxHub/ProjectNotes/Images";

        /// <summary>
        /// 导入图片到项目 Images 目录，成功返回 Assets 相对路径，失败返回 null。
        /// </summary>
        public static string Import(string sourcePath_, bool isAssetPath_ = false)
        {
            if (string.IsNullOrEmpty(sourcePath_)) return null;
            string fullSourcePath = GetFullPath(sourcePath_, isAssetPath_);
            if (!File.Exists(fullSourcePath)) return null;

            string extension = Path.GetExtension(fullSourcePath);
            if (string.IsNullOrEmpty(extension)) return null;

            EnsureFolder(_imagesFolder);
            string assetPath = $"{_imagesFolder}/{Guid.NewGuid().ToString("N")}{extension.ToLowerInvariant()}";
            string fullTargetPath = GetFullPath(assetPath, true);
            try
            {
                File.Copy(fullSourcePath, fullSourcePath == fullTargetPath ? fullTargetPath + ".copy" : fullTargetPath, true);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.Refresh();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) != null ? assetPath : null;
            }
            catch (Exception exception)
            {
                Debug.LogError($"项目笔记图片导入失败：{exception.Message}");
                return null;
            }
        }

        /// <summary>
        /// 删除 Images 目录下的图片资源及其元文件，路径不在该目录下时拒绝删除。
        /// </summary>
        public static bool Delete(string assetPath_)
        {
            if (!IsImagesAsset(assetPath_)) return false;
            if (AssetDatabase.LoadMainAssetAtPath(assetPath_) == null) return true;
            if (!AssetDatabase.DeleteAsset(assetPath_))
            {
                Debug.LogError($"项目笔记图片删除失败：{assetPath_}");
                return false;
            }
            AssetDatabase.Refresh();
            return true;
        }

        /// <summary>
        /// 扫描 Images 目录，返回该目录下全部图片资源路径。
        /// </summary>
        public static List<string> ScanImages()
        {
            var result = new List<string>();
            if (!AssetDatabase.IsValidFolder(_imagesFolder)) return result;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { _imagesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (IsImagesAsset(path)) result.Add(path);
            }
            return result;
        }

        private static bool IsImagesAsset(string path_) =>
            !string.IsNullOrEmpty(path_) && path_.StartsWith(_imagesFolder + "/", StringComparison.OrdinalIgnoreCase);

        private static string GetFullPath(string path_, bool isAssetPath_)
        {
            if (isAssetPath_ || path_.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                return Path.GetFullPath(Path.Combine(Application.dataPath, "..", path_.Replace('/', Path.DirectorySeparatorChar)));
            return Path.GetFullPath(path_);
        }

        private static void EnsureFolder(string folder_)
        {
            if (AssetDatabase.IsValidFolder(folder_)) return;
            string[] parts = folder_.Split('/');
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
