using System.IO;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.AudioTrimmer
{
    /// <summary>音频裁剪命令入口：统一加载、校验、导出与资源定位。</summary>
    public static class AudioTrimmerCommands
    {
        #region 数据与校验
        public static bool IsValidSource(AudioClip clip_)
        {
            if (clip_ == null) return false;
            string path = AssetDatabase.GetAssetPath(clip_);
            return !string.IsNullOrEmpty(path) && path.StartsWith("Assets/", System.StringComparison.Ordinal) &&
                   AssetDatabase.LoadAssetAtPath<AudioClip>(path) != null;
        }

        public static bool TryLoad(AudioClip clip_, out AudioTrimmerClipData data_, out string error_)
        {
            data_ = null;
            if (!IsValidSource(clip_))
            {
                error_ = "音频资源无效或已被移除，请重新拖入。";
                return false;
            }
            return AudioTrimmerSampleReader.TryRead(clip_, out data_, out error_);
        }

        public static bool IsValidRange(AudioTrimmerClipData data_, int startSample_, int endSample_) =>
            AudioTrimmerSampleReader.IsValidRange(data_, startSample_, endSample_);

        public static string GetDefaultExportFolder(AudioTrimmerClipData data_)
        {
            string directory = Path.GetDirectoryName(data_.AssetPath);
            return string.IsNullOrEmpty(directory) ? "Assets" : directory.Replace('\\', '/');
        }

        public static string GetExportFileName(AudioTrimmerClipData data_) =>
            Path.GetFileNameWithoutExtension(data_.AssetPath) + "_trimmed.wav";
        #endregion

        #region 导出
        public static bool TryExport(AudioTrimmerClipData data_, int startSample_, int endSample_, string folder_, out string exportedPath_, out string error_)
        {
            exportedPath_ = string.Empty;
            error_ = string.Empty;
            if (!IsValidRange(data_, startSample_, endSample_))
            {
                error_ = "裁剪范围无效。";
                return false;
            }

            string folder = NormalizeFolder(folder_);
            if (!AssetDatabase.IsValidFolder(folder))
            {
                error_ = $"导出目录 \"{folder_}\" 不是有效的 Assets 子目录。";
                return false;
            }

            string fileName = GetExportFileName(data_);
            string assetPath = folder + "/" + fileName;
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath.Replace('/', Path.DirectorySeparatorChar)));
            if (File.Exists(fullPath) && !EditorUtility.DisplayDialog("覆盖导出文件", $"文件 \"{assetPath}\" 已存在，是否覆盖？", "覆盖", "取消"))
            {
                error_ = "已取消导出。";
                return false;
            }

            string tempPath = fullPath + ".tmp";
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
                if (!AudioTrimmerWavWriter.TryWrite(data_, startSample_, endSample_, tempPath, out error_)) return false;
                if (File.Exists(fullPath)) File.Delete(fullPath);
                File.Move(tempPath, fullPath);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.Refresh();
                Object imported = AssetDatabase.LoadAssetAtPath<Object>(assetPath);
                if (imported != null) EditorGUIUtility.PingObject(imported);
                exportedPath_ = assetPath;
                return true;
            }
            catch (System.Exception exception)
            {
                error_ = $"导出失败：{exception.Message}";
                return false;
            }
            finally
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }

        private static string NormalizeFolder(string folder_)
        {
            string folder = string.IsNullOrWhiteSpace(folder_) ? "Assets" : folder_.Trim().Replace('\\', '/').TrimEnd('/');
            return folder.StartsWith("Assets/", System.StringComparison.Ordinal) || folder == "Assets" ? folder : string.Empty;
        }
        #endregion
    }
}
