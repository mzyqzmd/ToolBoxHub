using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.AudioTrimmer
{
    /// <summary>波形绘制、手柄命中与坐标换算工具。</summary>
    public static class AudioTrimmerWaveformDrawer
    {
        private const float _handleTolerance = 12f;
        private const float _verticalTolerance = 4f;
        private const float _handleWidth = 6f;

        #region 绘制
        public static void Draw(Rect rect_, AudioTrimmerClipData data_, int startSample_, int endSample_, int playheadSample_, bool showPlayhead_)
        {
            EditorGUI.DrawRect(rect_, new Color(0.08f, 0.08f, 0.08f, 1f));
            if (data_ == null) return;

            DrawPeaks(rect_, data_);
            Rect startMask = new(rect_.xMin, rect_.yMin, GetX(rect_, data_, startSample_) - rect_.xMin, rect_.height);
            Rect endMask = new(GetX(rect_, data_, endSample_), rect_.yMin, rect_.xMax - GetX(rect_, data_, endSample_), rect_.height);
            EditorGUI.DrawRect(startMask, new Color(0f, 0f, 0f, 0.55f));
            EditorGUI.DrawRect(endMask, new Color(0f, 0f, 0f, 0.55f));

            DrawHandle(rect_, GetX(rect_, data_, startSample_));
            DrawHandle(rect_, GetX(rect_, data_, endSample_));
            if (showPlayhead_ && playheadSample_ >= 0 && playheadSample_ <= data_.SampleFrames)
                EditorGUI.DrawRect(new Rect(GetX(rect_, data_, playheadSample_), rect_.yMin, 2f, rect_.height), new Color(1f, 0.35f, 0.35f, 1f));
        }
        #endregion

        #region 命中与换算
        public static int HitTest(Rect rect_, AudioTrimmerClipData data_, int startSample_, int endSample_, Vector2 mousePosition_)
        {
            if (data_ == null) return 0;
            float startX = GetX(rect_, data_, startSample_);
            float endX = GetX(rect_, data_, endSample_);
            bool hitStart = GetHandleHitRect(rect_, startX).Contains(mousePosition_);
            bool hitEnd = GetHandleHitRect(rect_, endX).Contains(mousePosition_);
            if (hitStart && hitEnd)
                return Mathf.Abs(mousePosition_.x - startX) <= Mathf.Abs(mousePosition_.x - endX) ? 1 : 2;
            if (hitStart) return 1;
            if (hitEnd) return 2;
            return 0;
        }

        public static void AddHandleCursorRects(Rect rect_, AudioTrimmerClipData data_, int startSample_, int endSample_)
        {
            if (data_ == null) return;
            EditorGUIUtility.AddCursorRect(GetHandleHitRect(rect_, GetX(rect_, data_, startSample_)), MouseCursor.ResizeHorizontal);
            EditorGUIUtility.AddCursorRect(GetHandleHitRect(rect_, GetX(rect_, data_, endSample_)), MouseCursor.ResizeHorizontal);
        }

        public static int SampleFromX(Rect rect_, AudioTrimmerClipData data_, float x_)
        {
            if (data_ == null) return 0;
            float normalized = Mathf.InverseLerp(rect_.xMin, rect_.xMax, x_);
            return Mathf.Clamp(Mathf.RoundToInt(normalized * data_.SampleFrames), 0, data_.SampleFrames);
        }

        internal static float GetX(Rect rect_, AudioTrimmerClipData data_, int sample_)
        {
            if (data_ == null || data_.SampleFrames <= 0) return rect_.xMin;
            return rect_.xMin + Mathf.Clamp01(sample_ / (float)data_.SampleFrames) * rect_.width;
        }
        #endregion

        private static Rect GetHandleHitRect(Rect rect_, float x_) =>
            new(x_ - _handleTolerance, rect_.yMin - _verticalTolerance, _handleTolerance * 2f, rect_.height + _verticalTolerance * 2f);

        private static void DrawPeaks(Rect rect_, AudioTrimmerClipData data_)
        {
            int bucketCount = data_.MinPeaks.Length;
            float halfHeight = rect_.height * 0.46f;
            float centerY = rect_.center.y;
            float bucketWidth = rect_.width / bucketCount;
            for (int bucket = 0; bucket < bucketCount; bucket++)
            {
                float x = rect_.xMin + bucket * bucketWidth;
                float top = centerY - data_.MaxPeaks[bucket] * halfHeight;
                float bottom = centerY - data_.MinPeaks[bucket] * halfHeight;
                EditorGUI.DrawRect(new Rect(x, top, Mathf.Max(1f, bucketWidth), Mathf.Max(1f, bottom - top)), new Color(0.36f, 0.68f, 0.92f, 1f));
            }
        }

        private static void DrawHandle(Rect rect_, float x_)
        {
            EditorGUI.DrawRect(new Rect(x_ - _handleWidth * 0.5f, rect_.yMin, _handleWidth, rect_.height), new Color(1f, 0.82f, 0.25f, 1f));
        }
    }
}
