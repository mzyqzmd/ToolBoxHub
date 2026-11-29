using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace ToolBoxHub.AudioTrimmer
{
    /// <summary>16-bit PCM WAV 二进制写出器。</summary>
    public static class AudioTrimmerWavWriter
    {
        private const uint _riffHeaderSize = 36u;
        private const ushort _bitsPerSample = 16;

        #region 写出
        public static bool TryWrite(AudioTrimmerClipData data_, int startSample_, int endSample_, string outputPath_, out string error_)
        {
            error_ = string.Empty;
            long dataSize = (long)(endSample_ - startSample_) * data_.Channels * (_bitsPerSample / 8);
            if (dataSize <= 0 || dataSize + _riffHeaderSize > uint.MaxValue)
            {
                error_ = "音频数据过大或裁剪范围为空，无法写入 WAV。";
                return false;
            }

            try
            {
                using FileStream stream = new(outputPath_, FileMode.Create, FileAccess.Write, FileShare.None);
                using BinaryWriter writer = new(stream, Encoding.ASCII);
                WriteHeader(writer, data_.Channels, data_.Frequency, (uint)dataSize);
                WriteSamples(writer, data_, startSample_, endSample_);
            }
            catch (Exception exception)
            {
                error_ = $"写入 WAV 失败：{exception.Message}";
                return false;
            }
            return true;
        }

        private static void WriteHeader(BinaryWriter writer_, int channels_, int frequency_, uint dataSize_)
        {
            int blockAlign = channels_ * (_bitsPerSample / 8);
            int byteRate = frequency_ * blockAlign;
            writer_.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer_.Write(_riffHeaderSize + dataSize_);
            writer_.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer_.Write(Encoding.ASCII.GetBytes("fmt "));
            writer_.Write(16u);
            writer_.Write((ushort)1);
            writer_.Write((ushort)channels_);
            writer_.Write(frequency_);
            writer_.Write(byteRate);
            writer_.Write((ushort)blockAlign);
            writer_.Write(_bitsPerSample);
            writer_.Write(Encoding.ASCII.GetBytes("data"));
            writer_.Write(dataSize_);
        }

        private static void WriteSamples(BinaryWriter writer_, AudioTrimmerClipData data_, int startSample_, int endSample_)
        {
            for (int sample = startSample_; sample < endSample_; sample++)
            {
                int offset = sample * data_.Channels;
                for (int channel = 0; channel < data_.Channels; channel++)
                {
                    float value = data_.Samples[offset + channel];
                    int pcm = Mathf.RoundToInt(Mathf.Clamp(value, -1f, 1f) * short.MaxValue);
                    writer_.Write((short)pcm);
                }
            }
        }
        #endregion
    }
}
