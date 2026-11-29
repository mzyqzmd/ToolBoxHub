using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.AudioTrimmer
{
    /// <summary>编辑器音频预览控制器：通过 AudioUtil 反射播放在线试听并同步播放头。</summary>
    public sealed class AudioTrimmerPreviewController
    {
        private static readonly Type _audioUtilType = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
        private static readonly MethodInfo _playMethod = GetMethod("PlayPreviewClip", typeof(AudioClip), typeof(int), typeof(bool));
        private static readonly MethodInfo _stopMethod = GetMethod("StopAllPreviewClips");
        private static readonly MethodInfo _isPlayingMethod = GetIsPlayingMethod();
        private static readonly MethodInfo _positionMethod = GetMethod("GetPreviewClipSamplePosition", typeof(AudioClip));

        private readonly Action _repaint;

        private AudioClip _clip;
        private int _startSample;
        private int _endSample;
        private bool _loop;
        private double _startedAt;
        private bool _subscribed;

        public AudioTrimmerPreviewController(Action repaint_)
        {
            _repaint = repaint_;
        }

        public static bool IsSupported => _audioUtilType != null && _playMethod != null && _stopMethod != null && _isPlayingMethod != null;

        public bool IsPlaying
        {
            get
            {
                if (!_subscribed || _clip == null || _isPlayingMethod == null) return false;
                object result = Invoke(_isPlayingMethod, _isPlayingMethod.GetParameters().Length == 0 ? null : new object[] { _clip });
                return result is bool playing && playing;
            }
        }

        public int PositionSample
        {
            get
            {
                if (!IsPlaying || _clip == null) return _startSample;
                return Mathf.Clamp(GetPlaybackSample(), _startSample, _endSample);
            }
        }

        #region 试听控制
        public void Play(AudioClip clip_, int startSample_, int endSample_, bool loop_)
        {
            Stop();
            if (!IsSupported || clip_ == null || startSample_ < 0 || endSample_ <= startSample_) return;
            _clip = clip_;
            _startSample = startSample_;
            _endSample = endSample_;
            _loop = loop_;
            PlayFromSelection();
            _subscribed = true;
            EditorApplication.update += OnUpdate;
        }

        public void Stop()
        {
            if (_subscribed) EditorApplication.update -= OnUpdate;
            _subscribed = false;
            _clip = null;
            Invoke(_stopMethod, null);
        }
        #endregion

        private void PlayFromSelection()
        {
            Invoke(_stopMethod, null);
            Invoke(_playMethod, new object[] { _clip, _startSample, false });
            _startedAt = EditorApplication.timeSinceStartup;
        }

        private void OnUpdate()
        {
            if (IsPlaying && PositionSample < _endSample)
            {
                _repaint?.Invoke();
                return;
            }
            if (_loop && _clip != null)
            {
                PlayFromSelection();
                _repaint?.Invoke();
                return;
            }
            Stop();
            _repaint?.Invoke();
        }

        private int GetPlaybackSample()
        {
            if (_positionMethod != null)
            {
                object result = Invoke(_positionMethod, new object[] { _clip });
                if (result is int position && position >= 0) return position;
            }
            int elapsedSamples = Mathf.RoundToInt((float)(EditorApplication.timeSinceStartup - _startedAt) * _clip.frequency);
            return _startSample + elapsedSamples;
        }

        private static MethodInfo GetMethod(string name_, params Type[] parameterTypes_)
        {
            if (_audioUtilType == null) return null;
            return _audioUtilType.GetMethod(name_, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, parameterTypes_, null);
        }

        private static MethodInfo GetIsPlayingMethod() =>
            GetMethod("IsPreviewClipPlaying") ?? GetMethod("IsPreviewClipPlaying", typeof(AudioClip)) ?? GetMethod("IsClipPlaying", typeof(AudioClip));

        private static object Invoke(MethodInfo method_, object[] arguments_)
        {
            if (method_ == null) return null;
            try
            {
                return method_.Invoke(null, arguments_);
            }
            catch (TargetInvocationException)
            {
                return null;
            }
        }
    }
}
