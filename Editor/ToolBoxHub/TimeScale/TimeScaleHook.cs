using UnityEditor;

namespace ToolBoxHub.TimeScale
{
    /// <summary>
    /// 时间缩放钩子：[InitializeOnLoad] 退出 Play 时恢复默认倍速，避免下次调试残留慢动作。
    /// </summary>
    [InitializeOnLoad]
    public static class TimeScaleHook
    {
        static TimeScaleHook()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnBeforeAssemblyReload()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state_)
        {
            if (state_ == PlayModeStateChange.ExitingPlayMode) TimeScaleCommands.Restore();
        }
    }
}
