using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.AudioTrimmer
{
    /// <summary>音频采样读取、峰值降采样与范围换算的静态工具。</summary>
    public static class AudioTrimmerSampleReader
    {
        private const int _peakBucketCount = 1024;

        #region 读取
        public static bool TryRead(AudioClip clip_, out AudioTrimmerClipData data_, out string error_)
        {
            data_ = null;
            error_ = string.Empty;
            if (clip_ == null)
            {
                error_ = "请先拖入音频资源。";
                return false;
            }

            string assetPath = AssetDatabase.GetAssetPath(clip_);
            if (string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith("Assets/", System.StringComparison.Ordinal))
            {
                error_ = $"资源 \"{clip_.name}\" 不在 Assets 目录下，无法裁剪。";
                return false;
            }

            int sampleFrames = clip_.samples;
            int channels = clip_.channels;
            float[] samples = new float[sampleFrames * channels];
            if (sampleFrames <= 0 || !clip_.GetData(samples, 0))
            {
                error_ = $"无法读取 \"{clip_.name}\" 的采样数据，请将导入设置 Load Type 改为 Decompress On Load。";
                return false;
            }

            float[] minPeaks = new float[_peakBucketCount];
            float[] maxPeaks = new float[_peakBucketCount];
            BuildPeaks(samples, sampleFrames, channels, minPeaks, maxPeaks);
            data_ = new AudioTrimmerClipData(clip_, assetPath, clip_.frequency, channels, sampleFrames, samples, minPeaks, maxPeaks);
            return true;
        }

        private static void BuildPeaks(float[] samples_, int sampleFrames_, int channels_, float[] minPeaks_, float[] maxPeaks_)
        {
            for (int bucket = 0; bucket < _peakBucketCount; bucket++)
            {
                int startFrame = Mathf.Clamp(bucket * sampleFrames_ / _peakBucketCount, 0, sampleFrames_ - 1);
                int endFrame = Mathf.Clamp((bucket + 1) * sampleFrames_ / _peakBucketCount, startFrame + 1, sampleFrames_);
                float min = 1f;
                float max = -1f;
                for (int frame = startFrame; frame < endFrame; frame++)
                {
                    int offset = frame * channels_;
                    for (int channel = 0; channel < channels_; channel++)
                    {
                        float sample = samples_[offset + channel];
                        if (sample < min) min = sample;
                        if (sample > max) max = sample;
                    }
                }
                minPeaks_[bucket] = min;
                maxPeaks_[bucket] = max;
            }
        }
        #endregion

        #region 换算与校验
        public static bool IsValidRange(AudioTrimmerClipData data_, int startSample_, int endSample_) =>
            data_ != null && startSample_ >= 0 && endSample_ > startSample_ && endSample_ <= data_.SampleFrames;

        public static int SecondsToSample(float seconds_, AudioTrimmerClipData data_)
        {
            if (data_ == null) return 0;
            float clamped = Mathf.Clamp(seconds_, 0f, SampleToSeconds(data_.SampleFrames, data_));
            return Mathf.Clamp(Mathf.RoundToInt(clamped * data_.Frequency), 0, data_.SampleFrames);
        }

        public static float SampleToSeconds(int sample_, AudioTrimmerClipData data_)
        {
            if (data_ == null || data_.Frequency <= 0) return 0f;
            return sample_ / (float)data_.Frequency;
        }
        #endregion
    }
}
