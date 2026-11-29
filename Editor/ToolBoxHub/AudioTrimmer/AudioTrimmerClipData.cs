using UnityEngine;

namespace ToolBoxHub.AudioTrimmer
{
    /// <summary>音频裁剪的采样数据缓存：源资源、交错采样与波形峰值。</summary>
    public sealed class AudioTrimmerClipData
    {
        public AudioClip Clip { get; }
        public string AssetPath { get; }
        public int Frequency { get; }
        public int Channels { get; }
        public int SampleFrames { get; }
        public float[] Samples { get; }
        public float[] MinPeaks { get; }
        public float[] MaxPeaks { get; }

        public AudioTrimmerClipData(AudioClip clip_, string assetPath_, int frequency_, int channels_, int sampleFrames_, float[] samples_, float[] minPeaks_, float[] maxPeaks_)
        {
            Clip = clip_;
            AssetPath = assetPath_;
            Frequency = frequency_;
            Channels = channels_;
            SampleFrames = sampleFrames_;
            Samples = samples_;
            MinPeaks = minPeaks_;
            MaxPeaks = maxPeaks_;
        }
    }
}
