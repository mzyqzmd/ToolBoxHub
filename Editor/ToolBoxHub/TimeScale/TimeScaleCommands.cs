using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.TimeScale
{
    /// <summary>
    /// 时间缩放命令层：统一设置与恢复运行时倍速，内部负责范围钳制。
    /// </summary>
    public static class TimeScaleCommands
    {
        private const float _minScale = 0f;
        private const float _maxScale = 10f;
        private const float _defaultScale = 1f;

        #region 倍速操作
        public static void SetScale(float scale_)
        {
            if (!EditorApplication.isPlaying) return;
            Time.timeScale = Mathf.Clamp(scale_, _minScale, _maxScale);
        }

        public static void Restore() => Time.timeScale = _defaultScale;
        #endregion
    }
}
