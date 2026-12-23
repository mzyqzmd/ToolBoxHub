using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.RuntimeTimer
{
    /// <summary>
    /// 运行时计时器面板：正计时与倒计时上下并存，各自独立显示与控制，含倒计时时长设定与时间缩放开关。
    /// </summary>
    public class RuntimeTimerPanel
    {
        private const float _presetButtonWidth = 52f;
        private const float _presetSpacing = 4f;
        private const int _timeFontSize = 36;

        private static readonly double[] _presets = { 10d, 30d, 60d, 180d, 300d };
        private static readonly string[] _presetLabels = { "10s", "30s", "1m", "3m", "5m" };

        private GUIStyle _timeStyle;

        #region 面板绘制
        public void DrawContent(float availableWidth_ = -1f)
        {
            bool isPlaying = EditorApplication.isPlaying;
            if (!isPlaying)
                EditorGUILayout.HelpBox("请先进入 Play 模式，再开始计时。", MessageType.Info);

            DrawAffectedByTimeScaleToggle();

            using (new EditorGUI.DisabledGroupScope(!isPlaying))
            {
                EditorGUILayout.Space(8);
                DrawStopwatchSection();

                EditorGUILayout.Space(10);
                DrawCountdownSection(availableWidth_);
            }
        }
        #endregion

        private void DrawStopwatchSection()
        {
            EditorGUILayout.LabelField("正计时", EditorStyles.boldLabel);
            DrawTimeDisplay(false);
            DrawControlButtons(false);
        }

        private void DrawCountdownSection(float availableWidth_)
        {
            EditorGUILayout.LabelField("倒计时", EditorStyles.boldLabel);
            DrawTimeDisplay(true);
            DrawControlButtons(true);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("倒计时时长", EditorStyles.boldLabel);
            DrawDurationControls(availableWidth_);
        }

        private void DrawTimeDisplay(bool isCountdown_)
        {
            _timeStyle ??= new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = _timeFontSize,
                alignment = TextAnchor.MiddleCenter
            };
            Color previous = GUI.color;
            GUI.color = isCountdown_ && RuntimeTimerController.IsWarning ? new Color(0.9f, 0.2f, 0.2f) : previous;
            GUILayout.Label(RuntimeTimerController.FormatTime(RuntimeTimerController.DisplaySeconds(isCountdown_)), _timeStyle, GUILayout.Height(48f));
            GUI.color = previous;
        }

        private void DrawAffectedByTimeScaleToggle()
        {
            SO_RuntimeTimerConfig config = SO_RuntimeTimerConfig.Instance;
            EditorGUI.BeginChangeCheck();
            bool affected = EditorGUILayout.ToggleLeft("受游戏内时间缩放影响", config.AffectedByTimeScale);
            if (EditorGUI.EndChangeCheck())
                RuntimeTimerCommands.SetAffectedByTimeScale(affected);
        }

        private void DrawControlButtons(bool isCountdown_)
        {
            EditorGUILayout.BeginHorizontal();
            bool running = RuntimeTimerController.IsRunning(isCountdown_);
            bool countdownFinished = isCountdown_ && RuntimeTimerController.IsCountdownFinished;
            string mainLabel = running ? "暂停" : countdownFinished ? "重置" : RuntimeTimerController.HasStarted(isCountdown_) ? "继续" : "开始";
            if (GUILayout.Button(mainLabel))
            {
                if (running) RuntimeTimerCommands.Pause(isCountdown_);
                else if (countdownFinished) RuntimeTimerCommands.Reset(isCountdown_);
                else RuntimeTimerCommands.Start(isCountdown_);
            }
            if (GUILayout.Button("重置"))
                RuntimeTimerCommands.Reset(isCountdown_);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawDurationControls(float availableWidth_)
        {
            EditorGUILayout.LabelField("自定义秒数");
            double duration = SO_RuntimeTimerConfig.Instance.CustomSeconds;
            EditorGUI.BeginChangeCheck();
            duration = EditorGUILayout.DoubleField(duration, GUILayout.MinWidth(0));
            if (EditorGUI.EndChangeCheck())
                RuntimeTimerCommands.SetDuration(duration);

            EditorGUILayout.Space(4);
            DrawPresets(availableWidth_);
        }

        private void DrawPresets(float availableWidth_)
        {
            float width = availableWidth_ >= 0f ? availableWidth_ : EditorGUIUtility.currentViewWidth - 32f;
            int perRow = Mathf.Max(1, Mathf.FloorToInt((width + _presetSpacing) / (_presetButtonWidth + _presetSpacing)));
            for (int i = 0; i < _presets.Length; i += perRow)
            {
                EditorGUILayout.BeginHorizontal();
                int end = Mathf.Min(i + perRow, _presets.Length);
                for (int j = i; j < end; j++)
                {
                    if (GUILayout.Button(_presetLabels[j], GUILayout.Width(_presetButtonWidth)))
                        RuntimeTimerCommands.SetDuration(_presets[j]);
                }
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();
            }
        }
    }
}
