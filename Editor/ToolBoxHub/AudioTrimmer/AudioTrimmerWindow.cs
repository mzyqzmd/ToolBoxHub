using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.AudioTrimmer
{
    /// <summary>
    /// 音频裁剪窗口：拖入 AudioClip、设定选区、试听并导出 WAV（可嵌入工具箱面板）。
    /// </summary>
    public sealed class AudioTrimmerWindow : EditorWindow
    {
        private const float _waveformHeight = 120f;
        private const float _waveformLeftPadding = 8f;
        private const float _waveformRightPadding = 12f;
        private const int _noHandle = 0;
        private const int _startHandle = 1;
        private const int _endHandle = 2;

        private AudioTrimmerClipData _data;
        private AudioClip _sourceClip;
        private AudioTrimmerPreviewController _previewController;
        private int _startSample;
        private int _endSample;
        private float _startSeconds;
        private float _endSeconds;
        private bool _loop;
        private string _exportFolder = "Assets";
        private string _status = string.Empty;
        private bool _statusIsError;
        private int _activeHandle = _noHandle;
        private float _dragOffsetX;
        private System.Action _repaintHost;

        #region 生命周期
        private void OnEnable() => Initialize();

        private void OnDisable() => StopPreview();

        private void OnDestroy() => StopPreview();

        private void OnGUI() => DrawContent();

        public void Initialize(System.Action repaintHost_ = null)
        {
            _repaintHost = repaintHost_;
            _previewController ??= new AudioTrimmerPreviewController(RequestRepaint);
        }
        #endregion

        #region 绘制
        public void DrawContent(float availableWidth_ = -1f)
        {
            HandleDragAndDrop();
            if (_data != null && !AudioTrimmerCommands.IsValidSource(_sourceClip)) LoadClip(null);
            DrawResourceField();
            if (_data == null)
            {
                EditorGUILayout.HelpBox("拖入音频资源后即可裁剪。压缩音频请先将 Load Type 设为 Decompress On Load。", MessageType.Info);
                DrawStatus();
                return;
            }
            DrawClipInfo();
            DrawWaveform();
            DrawRangeFields();
            DrawPreviewControls();
            DrawExportControls();
            DrawStatus();
        }

        private void DrawResourceField()
        {
            AudioClip clip = (AudioClip)EditorGUILayout.ObjectField("音频资源", _sourceClip, typeof(AudioClip), false);
            if (clip != _sourceClip) LoadClip(clip);
        }

        private void DrawClipInfo()
        {
            float duration = AudioTrimmerSampleReader.SampleToSeconds(_data.SampleFrames, _data);
            EditorGUILayout.LabelField("信息", $"{_data.Frequency} Hz · {_data.Channels} 声道 · {duration:F3} 秒 · {_data.SampleFrames} 采样帧");
        }

        private void DrawWaveform()
        {
            Rect rect = GUILayoutUtility.GetRect(0f, _waveformHeight, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0));
            float leftPadding = Mathf.Min(_waveformLeftPadding, Mathf.Max(0f, rect.width - 1f));
            float rightPadding = Mathf.Min(_waveformRightPadding, Mathf.Max(0f, rect.width - leftPadding - 1f));
            rect = new Rect(rect.xMin + leftPadding, rect.yMin, Mathf.Max(1f, rect.width - leftPadding - rightPadding), rect.height);
            int playhead = _previewController.IsPlaying ? _previewController.PositionSample : _startSample;
            AudioTrimmerWaveformDrawer.Draw(rect, _data, _startSample, _endSample, playhead, _previewController.IsPlaying);
            AudioTrimmerWaveformDrawer.AddHandleCursorRects(rect, _data, _startSample, _endSample);
            HandleWaveformDrag(rect);
        }

        private void DrawRangeFields()
        {
            EditorGUILayout.BeginHorizontal();
            float start = EditorGUILayout.FloatField("起点（秒）", _startSeconds);
            float end = EditorGUILayout.FloatField("终点（秒）", _endSeconds);
            EditorGUILayout.EndHorizontal();
            if (!Mathf.Approximately(start, _startSeconds) || !Mathf.Approximately(end, _endSeconds)) ApplySeconds(start, end);
        }

        private void DrawPreviewControls()
        {
            if (!AudioTrimmerPreviewController.IsSupported)
                EditorGUILayout.HelpBox("当前 Unity 版本不提供编辑器音频预览接口，试听不可用，波形与导出不受影响。", MessageType.Warning);

            EditorGUILayout.BeginHorizontal();
            bool loop = EditorGUILayout.ToggleLeft("循环", _loop, GUILayout.Width(60f));
            if (loop != _loop)
            {
                _loop = loop;
                if (_previewController.IsPlaying) StartPreview();
            }
            string label = _previewController.IsPlaying ? "停止试听" : "试听";
            GUI.enabled = AudioTrimmerPreviewController.IsSupported;
            if (GUILayout.Button(label, GUILayout.Width(100f)))
            {
                if (_previewController.IsPlaying) StopPreview();
                else StartPreview();
            }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawExportControls()
        {
            EditorGUILayout.LabelField("导出文件名", AudioTrimmerCommands.GetExportFileName(_data));
            _exportFolder = EditorGUILayout.TextField("导出目录", _exportFolder);
            if (GUILayout.Button("导出 WAV", GUILayout.Width(120f))) Export();
        }

        private void DrawStatus()
        {
            Color previous = GUI.color;
            GUI.color = _statusIsError ? new Color(0.94f, 0.32f, 0.32f) : Color.white;
            EditorGUILayout.LabelField(_status, EditorStyles.boldLabel, GUILayout.MinWidth(0));
            GUI.color = previous;
        }
        #endregion

        #region 操作
        private void LoadClip(AudioClip clip_)
        {
            _activeHandle = _noHandle;
            _dragOffsetX = 0f;
            StopPreview();
            _sourceClip = clip_;
            if (clip_ == null)
            {
                _data = null;
                SetStatus(string.Empty, false);
                return;
            }
            if (!AudioTrimmerCommands.TryLoad(clip_, out AudioTrimmerClipData data, out string error))
            {
                _data = null;
                SetStatus(error, true);
                return;
            }
            _data = data;
            _startSample = 0;
            _endSample = data.SampleFrames;
            SyncSeconds();
            _exportFolder = AudioTrimmerCommands.GetDefaultExportFolder(data);
            SetStatus($"已加载 \"{clip_.name}\"。", false);
        }

        private void ApplySeconds(float startSeconds_, float endSeconds_)
        {
            int start = AudioTrimmerSampleReader.SecondsToSample(startSeconds_, _data);
            int end = AudioTrimmerSampleReader.SecondsToSample(endSeconds_, _data);
            if (end <= start) end = Mathf.Min(_data.SampleFrames, start + 1);
            if (end <= start) start = Mathf.Max(0, end - 1);
            _startSample = start;
            _endSample = end;
            SyncSeconds();
            StopPreview();
        }

        private void SyncSeconds() => (_startSeconds, _endSeconds) = (
            AudioTrimmerSampleReader.SampleToSeconds(_startSample, _data),
            AudioTrimmerSampleReader.SampleToSeconds(_endSample, _data));

        private void HandleWaveformDrag(Rect rect_)
        {
            Event currentEvent = Event.current;
            switch (currentEvent.type)
            {
                case EventType.MouseDown:
                    if (currentEvent.button != 0) return;
                    _activeHandle = AudioTrimmerWaveformDrawer.HitTest(rect_, _data, _startSample, _endSample, currentEvent.mousePosition);
                    if (_activeHandle == _noHandle) return;
                    int sample = _activeHandle == _startHandle ? _startSample : _endSample;
                    _dragOffsetX = currentEvent.mousePosition.x - AudioTrimmerWaveformDrawer.GetX(rect_, _data, sample);
                    StopPreview();
                    currentEvent.Use();
                    break;
                case EventType.MouseDrag:
                    if (_activeHandle == _noHandle) return;
                    ApplySample(_activeHandle, AudioTrimmerWaveformDrawer.SampleFromX(rect_, _data, currentEvent.mousePosition.x - _dragOffsetX));
                    currentEvent.Use();
                    break;
                case EventType.MouseUp:
                    _activeHandle = _noHandle;
                    _dragOffsetX = 0f;
                    break;
            }
        }

        private void ApplySample(int handle_, int sample_)
        {
            if (handle_ == _startHandle)
                _startSample = Mathf.Clamp(sample_, 0, _endSample - 1);
            else if (handle_ == _endHandle)
                _endSample = Mathf.Clamp(sample_, _startSample + 1, _data.SampleFrames);
            SyncSeconds();
            RequestRepaint();
        }

        private void HandleDragAndDrop()
        {
            Event currentEvent = Event.current;
            if (currentEvent.type != EventType.DragUpdated && currentEvent.type != EventType.DragPerform) return;
            Object[] references = DragAndDrop.objectReferences;
            if (references.Length == 0 || references[0] is not AudioClip clip) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (currentEvent.type != EventType.DragPerform || clip == _data?.Clip) return;
            LoadClip(clip);
            currentEvent.Use();
        }

        private void StartPreview()
        {
            _previewController.Play(_data.Clip, _startSample, _endSample, _loop);
            SetStatus(_previewController.IsPlaying ? "正在试听。" : "试听启动失败。", !_previewController.IsPlaying);
        }

        private void StopPreview()
        {
            if (_previewController == null || !_previewController.IsPlaying) return;
            _previewController.Stop();
            RequestRepaint();
        }

        private void RequestRepaint()
        {
            Repaint();
            _repaintHost?.Invoke();
        }

        private void Export()
        {
            if (!AudioTrimmerCommands.TryExport(_data, _startSample, _endSample, _exportFolder, out string exportedPath_, out string error))
            {
                SetStatus(error, true);
                return;
            }
            SetStatus($"已导出 \"{exportedPath_}\"。", false);
        }

        private void SetStatus(string message_, bool isError_)
        {
            _status = message_;
            _statusIsError = isError_;
        }
        #endregion
    }
}
