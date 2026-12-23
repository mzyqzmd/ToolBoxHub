using UnityEditor;

namespace ToolBoxHub.RuntimeTimer
{
    /// <summary>
    /// 运行时计时器命令层：统一 Play 校验、参数钳制与配置写回。
    /// </summary>
    public static class RuntimeTimerCommands
    {
        private const double _minDuration = 0.01d;
        private const double _maxDuration = 36000d;

        #region 计时控制
        public static void Start(bool isCountdown_)
        {
            if (!EditorApplication.isPlaying) return;
            RuntimeTimerController.ApplyStart(isCountdown_);
        }

        public static void Pause(bool isCountdown_)
        {
            if (!EditorApplication.isPlaying) return;
            RuntimeTimerController.ApplyPause(isCountdown_);
        }

        public static void Reset(bool isCountdown_)
        {
            if (!EditorApplication.isPlaying) return;
            RuntimeTimerController.ApplyReset(isCountdown_);
        }

        public static void SetDuration(double seconds_)
        {
            if (!EditorApplication.isPlaying) return;
            double duration = ClampDuration(seconds_);
            SO_RuntimeTimerConfig.Instance.CustomSeconds = duration;
            SO_RuntimeTimerConfig.Instance.Save();
            RuntimeTimerController.ApplyDuration(duration);
        }

        public static void SetAffectedByTimeScale(bool affected_)
        {
            SO_RuntimeTimerConfig.Instance.AffectedByTimeScale = affected_;
            SO_RuntimeTimerConfig.Instance.Save();
        }
        #endregion

        private static double ClampDuration(double seconds_) => double.IsNaN(seconds_)
            ? 30d
            : System.Math.Min(_maxDuration, System.Math.Max(_minDuration, seconds_));
    }
}
