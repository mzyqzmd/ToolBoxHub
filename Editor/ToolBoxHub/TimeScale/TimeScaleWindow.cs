using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.TimeScale
{
    /// <summary>
    /// 时间缩放面板：Play 模式下通过滑块、预设与恢复按钮调整运行时倍速。
    /// </summary>
    public class TimeScaleWindow : EditorWindow
    {
        private const float _presetButtonWidth = 46f;
        private const float _presetSpacing = 4f;

        private static readonly float[] _presets = { 0f, 0.25f, 0.5f, 1f, 2f, 4f, 8f, 10f };

        private void OnGUI() => DrawContent();

        #region 面板绘制
        public void DrawContent(float availableWidth_ = -1f)
        {
            float scale = Time.timeScale;
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField($"当前倍速：{scale:0.##}x", EditorStyles.boldLabel);
            if (!EditorApplication.isPlaying)
                EditorGUILayout.HelpBox("请先进入 Play 模式，再调整时间缩放。", MessageType.Info);
            else if (Mathf.Approximately(scale, 0f))
                EditorGUILayout.HelpBox("当前倍速为 0，游戏处于暂停状态。", MessageType.Warning);

            using (new EditorGUI.DisabledGroupScope(!EditorApplication.isPlaying))
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("倍速控制", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("时间缩放");
                EditorGUI.BeginChangeCheck();
                scale = EditorGUILayout.Slider(scale, 0f, 10f, GUILayout.MinWidth(0));
                if (EditorGUI.EndChangeCheck())
                    TimeScaleCommands.SetScale(scale);

                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("预设倍速", EditorStyles.boldLabel);
                DrawPresets(availableWidth_);

                EditorGUILayout.Space(8);
                if (GUILayout.Button("恢复正常速度 (1x)"))
                    TimeScaleCommands.Restore();
            }
        }
        #endregion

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
                    float preset = _presets[j];
                    if (GUILayout.Button($"{preset:0.##}x", GUILayout.Width(_presetButtonWidth)))
                        TimeScaleCommands.SetScale(preset);
                }
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();
            }
        }
    }
}
