using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.ProjectNotes
{
    /// <summary>
    /// 项目笔记图片查看器：满面板覆盖显示原图，支持以光标为锚点的滚轮缩放与鼠标拖动平移。
    /// </summary>
    public sealed class ProjectNoteImageViewer
    {
        private const float _toolbarHeight = 26f;
        private const float _padding = 20f;
        private const float _minScale = 0.1f;
        private const float _maxScale = 20f;
        private const float _wheelStep = 1.12f;
        private const float _checkerSize = 16f;

        private static readonly Color _backdrop = new(0.07f, 0.07f, 0.07f, 1f);
        private static readonly Color _toolbarBackdrop = new(0.14f, 0.14f, 0.14f, 1f);
        private static readonly Color _checkerLight = new(0.22f, 0.22f, 0.22f, 1f);
        private static readonly Color _checkerDark = new(0.16f, 0.16f, 0.16f, 1f);

        private Texture2D _texture;
        private Rect _contentRect;
        private Vector2 _offset;
        private Vector2 _dragStartMouse;
        private Vector2 _dragStartOffset;
        private float _scale = 1f;
        private bool _needsFit;
        private bool _dragging;

        public bool IsOpen => _texture != null;

        #region 查看器状态
        /// <summary>
        /// 打开图片并初始化为适应窗口视图。
        /// </summary>
        public void Open(Texture2D texture_)
        {
            if (texture_ == null) return;
            _texture = texture_;
            _scale = 1f;
            _offset = Vector2.zero;
            _needsFit = true;
            _dragging = false;
        }

        /// <summary>
        /// 关闭查看器并释放纹理引用。
        /// </summary>
        public void Close()
        {
            _texture = null;
            _offset = Vector2.zero;
            _needsFit = false;
            _dragging = false;
            if (GUIUtility.hotControl != 0) GUIUtility.hotControl = 0;
        }
        #endregion

        #region 覆盖层绘制与交互
        /// <summary>
        /// 在给定区域内绘制覆盖层，并处理缩放、平移与退出事件。
        /// </summary>
        public void DrawOverlay(Rect area_, System.Action repaintHost_)
        {
            if (!IsOpen) return;
            if (_texture == null) { Close(); return; }

            _contentRect = new Rect(area_.x, area_.y + _toolbarHeight, area_.width, Mathf.Max(1f, area_.height - _toolbarHeight));
            Rect toolbarRect = new(area_.x, area_.y, area_.width, _toolbarHeight);
            if (_needsFit) { FitToWindow(); _needsFit = false; }

            HandleEvents(repaintHost_);
            if (!IsOpen) return;

            EditorGUI.DrawRect(area_, _backdrop);

            GUI.BeginGroup(_contentRect);
            Rect imageRect = GetImageRect();
            Rect localRect = new(imageRect.x - _contentRect.x, imageRect.y - _contentRect.y, imageRect.width, imageRect.height);
            DrawCheckerboard(localRect);
            GUI.DrawTexture(localRect, _texture, ScaleMode.ScaleToFit, true);
            GUI.EndGroup();

            DrawToolbar(toolbarRect, repaintHost_);
            EditorGUIUtility.AddCursorRect(_contentRect, MouseCursor.MoveArrow);
        }

        private void DrawToolbar(Rect toolbarRect_, System.Action repaintHost_)
        {
            EditorGUI.DrawRect(toolbarRect_, _toolbarBackdrop);
            float y = toolbarRect_.y + 3f;
            float height = toolbarRect_.height - 6f;
            float x = toolbarRect_.x + 8f;

            if (GUI.Button(new Rect(x, y, 72f, height), "适应窗口")) { FitToWindow(); repaintHost_?.Invoke(); }
            x += 78f;

            GUI.Label(new Rect(x, y, 72f, height), $"{Mathf.RoundToInt(_scale * 100f)}%");
            float hintWidth = 280f;
            if (toolbarRect_.width > x - toolbarRect_.x + hintWidth + 16f)
                GUI.Label(new Rect(toolbarRect_.xMax - hintWidth - 8f, y, hintWidth, height),
                    "滚轮缩放 · 左/中/右键拖动 · 双击 / Esc 退出");
        }

        private void DrawCheckerboard(Rect imageRect_)
        {
            if (_scale <= 0f) return;
            float xMax = Mathf.Min(imageRect_.xMax, _contentRect.width);
            float yMax = Mathf.Min(imageRect_.yMax, _contentRect.height);
            for (float y = Mathf.Max(imageRect_.y, 0f); y < yMax; y += _checkerSize)
            {
                int row = Mathf.FloorToInt((y - imageRect_.y) / _checkerSize);
                for (float x = Mathf.Max(imageRect_.x, 0f); x < xMax; x += _checkerSize)
                {
                    int column = Mathf.FloorToInt((x - imageRect_.x) / _checkerSize);
                    Rect cell = new(x, y, Mathf.Min(_checkerSize, xMax - x), Mathf.Min(_checkerSize, yMax - y));
                    EditorGUI.DrawRect(cell, (row + column) % 2 == 0 ? _checkerLight : _checkerDark);
                }
            }
        }

        private Rect GetImageRect()
        {
            float width = Mathf.Max(1f, _texture.width * _scale);
            float height = Mathf.Max(1f, _texture.height * _scale);
            Vector2 center = _contentRect.center + _offset;
            return new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);
        }

        private void HandleEvents(System.Action repaintHost_)
        {
            Event currentEvent = Event.current;
            if (currentEvent.type == EventType.KeyDown && currentEvent.keyCode == KeyCode.Escape)
            {
                Close();
                repaintHost_?.Invoke();
                currentEvent.Use();
                return;
            }

            int dragControlId = GUIUtility.GetControlID(FocusType.Passive);
            switch (currentEvent.GetTypeForControl(dragControlId))
            {
                case EventType.MouseDown:
                    if (!_contentRect.Contains(currentEvent.mousePosition)) break;
                    if (currentEvent.button == 0 && currentEvent.clickCount >= 2)
                    {
                        Close();
                        repaintHost_?.Invoke();
                        currentEvent.Use();
                        break;
                    }
                    if (currentEvent.button != 0 && currentEvent.button != 1 && currentEvent.button != 2) break;
                    GUIUtility.hotControl = dragControlId;
                    _dragging = true;
                    _dragStartMouse = currentEvent.mousePosition;
                    _dragStartOffset = _offset;
                    currentEvent.Use();
                    break;
                case EventType.MouseDrag:
                    if (!_dragging || GUIUtility.hotControl != dragControlId) break;
                    _offset = _dragStartOffset + currentEvent.mousePosition - _dragStartMouse;
                    repaintHost_?.Invoke();
                    currentEvent.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != dragControlId) break;
                    GUIUtility.hotControl = 0;
                    _dragging = false;
                    currentEvent.Use();
                    break;
                case EventType.ScrollWheel:
                    if (!_contentRect.Contains(currentEvent.mousePosition)) break;
                    Vector2 cursor = currentEvent.mousePosition - _contentRect.position;
                    ZoomTo(_scale * Mathf.Pow(_wheelStep, -currentEvent.delta.y), cursor);
                    repaintHost_?.Invoke();
                    currentEvent.Use();
                    break;
            }
        }

        private void FitToWindow()
        {
            float availableWidth = Mathf.Max(1f, _contentRect.width - _padding * 2f);
            float availableHeight = Mathf.Max(1f, _contentRect.height - _padding * 2f);
            float fit = Mathf.Min(availableWidth / Mathf.Max(1f, _texture.width), availableHeight / Mathf.Max(1f, _texture.height));
            _scale = Mathf.Clamp(fit, _minScale, _maxScale);
            _offset = Vector2.zero;
        }

        private void ZoomTo(float targetScale_, Vector2 anchor_)
        {
            Vector2 localCenter = _contentRect.size * 0.5f;
            Vector2 anchorOffset = (anchor_ - localCenter - _offset) / _scale;
            _scale = Mathf.Clamp(targetScale_, _minScale, _maxScale);
            _offset = anchor_ - localCenter - anchorOffset * _scale;
        }
        #endregion
    }
}
