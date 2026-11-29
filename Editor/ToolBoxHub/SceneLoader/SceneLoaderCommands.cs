using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ToolBoxHub.SceneLoader
{
    /// <summary>
    /// 场景切换命令：唯一的切换入口，统一校验 Play 状态、条目有效性与未保存改动。
    /// </summary>
    public static class SceneLoaderCommands
    {
        #region 切换场景
        public static bool SwitchScene(SceneEntry entry_)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return false;
            if (entry_ == null || entry_.scene == null) return false;
            string path = AssetDatabase.GetAssetPath(entry_.scene);
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)) return false;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            return true;
        }
        #endregion

        #region 同步构建场景
        public static bool SyncBuildScenes()
        {
            var config = SO_SceneLoaderConfig.Instance;
            if (!config.AddMissingBuildScenes()) return false;
            config.Save();
            SceneLoaderToolbar.RefreshLabel();
            return true;
        }
        #endregion

        #region 配置入口
        public static void OpenConfigPanel() => ToolBoxHubWindow.OpenSceneLoader();
        #endregion
    }
}
