using UnityEditor;

namespace ToolBoxHub.RuntimeTimer
{
    /// <summary>
    /// 运行时计时器钩子：[InitializeOnLoad] 启动帧推进、进入 Play 同步配置、退出 Play 清零，域重载前注销事件。
    /// </summary>
    [InitializeOnLoad]
    public static class RuntimeTimerHook
    {
        static RuntimeTimerHook()
        {
            RuntimeTimerController.Initialize();
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
        }

        private static void OnBeforeAssemblyReload()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            RuntimeTimerController.Shutdown();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state_)
        {
            if (state_ == PlayModeStateChange.EnteredPlayMode)
                RuntimeTimerController.SyncConfig();
            else if (state_ == PlayModeStateChange.ExitingPlayMode)
                RuntimeTimerController.ApplyResetAll();
        }
    }
}
