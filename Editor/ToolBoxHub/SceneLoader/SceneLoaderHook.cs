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

        private static int _registerAttempts;

        static SceneLoaderHook()
        {
            EditorApplication.update -= TryRegisterToolbar;
            EditorApplication.update += TryRegisterToolbar;
            EditorBuildSettings.sceneListChanged -= OnSceneListChanged;
            EditorBuildSettings.sceneListChanged += OnSceneListChanged;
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

        private static void OnSceneListChanged() => SceneLoaderCommands.SyncBuildScenes();

        private static void OnBeforeAssemblyReload()
        {
            StopRetrying();
            EditorBuildSettings.sceneListChanged -= OnSceneListChanged;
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

        private static void OnSceneOpened(Scene scene_, OpenSceneMode mode_) => SceneLoaderToolbar.RefreshLabel();

        private static void OnPlayModeStateChanged(PlayModeStateChange state_) => SceneLoaderToolbar.RefreshLabel();
    }
}
