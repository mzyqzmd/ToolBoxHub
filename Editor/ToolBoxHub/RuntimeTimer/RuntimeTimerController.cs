using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.RuntimeTimer
{
    /// <summary>
    /// 运行时计时器静态控制器：独立持有正计时与倒计时两套状态，负责帧推进、格式化与预警判定。
    /// </summary>
    public static class RuntimeTimerController
    {
        private const double _maxFrameDelta = 1d;
        private const double _warningRatio = 0.05d;

        private static bool _isSubscribed;
        private static double _lastStartupTime;
        private static bool _stopwatchRunning;
        private static double _stopwatchElapsed;
        private static bool _countdownRunning;
        private static double _countdownRemaining;
        private static double _targetSeconds = 30d;

        public static double TargetSeconds => _targetSeconds;
        public static bool IsWarning => _countdownRemaining < _targetSeconds * _warningRatio;
        public static bool IsCountdownFinished => !_countdownRunning && _countdownRemaining <= 0d;

        #region 生命周期
        public static void Initialize()
        {
            if (_isSubscribed) return;
            _isSubscribed = true;
            _lastStartupTime = EditorApplication.timeSinceStartup;
            SyncConfig();
            EditorApplication.update += Tick;
        }

        public static void SyncConfig()
        {
            _targetSeconds = SO_RuntimeTimerConfig.Instance.CustomSeconds;
            _countdownRemaining = _targetSeconds;
        }

        public static void Shutdown()
        {
            if (!_isSubscribed) return;
            _isSubscribed = false;
            EditorApplication.update -= Tick;
        }
        #endregion

        #region 帧推进
        private static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            double delta = now - _lastStartupTime;
            _lastStartupTime = now;
            if (!_stopwatchRunning && !_countdownRunning) return;
            if (delta <= 0d || delta > _maxFrameDelta) return;

            double step = SO_RuntimeTimerConfig.Instance.AffectedByTimeScale ? Time.deltaTime : delta;
            if (step <= 0d) return;

            if (_stopwatchRunning) _stopwatchElapsed += step;
            if (_countdownRunning)
            {
                _countdownRemaining = System.Math.Max(0d, _countdownRemaining - step);
                if (_countdownRemaining <= 0d) _countdownRunning = false;
            }
            RequestRepaint();
        }
        #endregion

        #region 状态读取
        public static bool IsRunning(bool isCountdown_) => isCountdown_ ? _countdownRunning : _stopwatchRunning;

        public static double DisplaySeconds(bool isCountdown_) => isCountdown_ ? _countdownRemaining : _stopwatchElapsed;

        public static bool HasStarted(bool isCountdown_) => isCountdown_
            ? _countdownRemaining < _targetSeconds
            : _stopwatchElapsed > 0d;
        #endregion

        #region 状态写入
        public static void ApplyStart(bool isCountdown_)
        {
            if (isCountdown_)
            {
                if (_countdownRemaining <= 0d) _countdownRemaining = _targetSeconds;
                _countdownRunning = true;
            }
            else _stopwatchRunning = true;
        }

        public static void ApplyPause(bool isCountdown_)
        {
            if (isCountdown_) _countdownRunning = false;
            else _stopwatchRunning = false;
        }

        public static void ApplyReset(bool isCountdown_)
        {
            if (isCountdown_)
            {
                _countdownRunning = false;
                _countdownRemaining = _targetSeconds;
            }
            else
            {
                _stopwatchRunning = false;
                _stopwatchElapsed = 0d;
            }
        }

        public static void ApplyResetAll()
        {
            ApplyReset(false);
            ApplyReset(true);
        }

        public static void ApplyDuration(double seconds_)
        {
            _targetSeconds = seconds_;
            ApplyReset(true);
        }
        #endregion

        #region 显示与重绘
        public static string FormatTime(double seconds_)
        {
            seconds_ = System.Math.Max(0d, seconds_);
            int totalCentis = (int)(seconds_ * 100d);
            int centis = totalCentis % 100;
            int totalSeconds = totalCentis / 100;
            int seconds = totalSeconds % 60;
            int totalMinutes = totalSeconds / 60;
            int minutes = totalMinutes % 60;
            int hours = totalMinutes / 60;
            return hours > 0
                ? $"{hours:00}:{minutes:00}:{seconds:00}.{centis:00}"
                : $"{minutes:00}:{seconds:00}.{centis:00}";
        }

        public static void RequestRepaint()
        {
            foreach (var window in Resources.FindObjectsOfTypeAll<ToolBoxHubWindow>())
                window.Repaint();
        }
        #endregion
    }
}
