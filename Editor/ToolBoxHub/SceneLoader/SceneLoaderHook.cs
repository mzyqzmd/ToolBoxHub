using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace ToolBoxHub.SceneLoader
{
    /// <summary>
    /// 场景切换钩子：[InitializeOnLoad] 等待工具栏就绪、监听构建场景变化并管理重载清理。
    /// </summary>
    [InitializeOnLoad]
    public static class SceneLoaderHook
    {
        private const int _maxRegisterAttempts = 300;
        private const int _buildSceneCheckInterval = 30;

        private static int _registerAttempts;
        private static int _checkCounter;
        private static string _buildSceneSignature;

        static SceneLoaderHook()
        {
            _buildSceneSignature = GetBuildSceneSignature();
            EditorApplication.update -= TryRegisterToolbar;
            EditorApplication.update += TryRegisterToolbar;
            EditorApplication.update -= CheckBuildScenes;
            EditorApplication.update += CheckBuildScenes;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void TryRegisterToolbar()
        {
            if (SceneLoaderToolbar.Register())
            {
                StopRetrying();
                return;
            }
            if (++_registerAttempts >= _maxRegisterAttempts) StopRetrying();
        }

        private static void CheckBuildScenes()
        {
            if (++_checkCounter < _buildSceneCheckInterval) return;
            _checkCounter = 0;
            string signature = GetBuildSceneSignature();
            if (signature == _buildSceneSignature) return;
            _buildSceneSignature = signature;
            SceneLoaderCommands.SyncBuildScenes();
        }

        private static void OnBeforeAssemblyReload()
        {
            StopRetrying();
            EditorApplication.update -= CheckBuildScenes;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            SceneLoaderToolbar.Unregister();
        }

        private static void StopRetrying()
        {
            EditorApplication.update -= TryRegisterToolbar;
            _registerAttempts = 0;
        }

        private static string GetBuildSceneSignature()
        {
            var builder = new StringBuilder();
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene != null) builder.Append(scene.path).Append(scene.enabled ? "1" : "0").Append(';');
            return builder.ToString();
        }

        private static void OnSceneOpened(Scene scene_, OpenSceneMode mode_) => SceneLoaderToolbar.RefreshLabel();

        private static void OnPlayModeStateChanged(PlayModeStateChange state_) => SceneLoaderToolbar.RefreshLabel();
    }
}
