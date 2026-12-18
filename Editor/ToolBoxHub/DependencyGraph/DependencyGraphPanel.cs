using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.DependencyGraph
{
    /// <summary>
    /// 依赖分析面板：分析资源的正向依赖与反向引用，点击条目可定位资产或预制体内对象。
    /// 上方操作按钮与下方两列共用同一列宽、同一左边界，整块与面板可用宽度对齐。
    /// </summary>
    public class DependencyGraphPanel
    {
        private const float _columnSpacing = 4f;
        private const float _minColumnWidth = 60f;

        private Object _target;
        private DependencyResult _result;

        #region 面板生命周期
        public void Initialize()
        {
            if (_result != null) return;
            _result = DependencyGraphCommands.Analyze(Selection.activeObject);
        }
        #endregion

        #region 面板绘制
        public void DrawContent()
        {
            _target = EditorGUILayout.ObjectField("目标资源", _target, typeof(Object), false);
            Rect rowRect = GUILayoutUtility.GetLastRect();
            float lineHeight = EditorGUIUtility.singleLineHeight;
            float columnWidth = Mathf.Max(_minColumnWidth, (rowRect.width - _columnSpacing) * 0.5f);

            Rect buttonSlot = GUILayoutUtility.GetRect(0f, lineHeight, GUILayout.ExpandWidth(true));
            if (GUI.Button(new Rect(rowRect.x, buttonSlot.y, columnWidth, lineHeight), "分析")) _result = DependencyGraphCommands.Analyze(_target);
            if (GUI.Button(new Rect(rowRect.x + columnWidth + _columnSpacing, buttonSlot.y, columnWidth, lineHeight), "分析选中")) _result = DependencyGraphCommands.Analyze(Selection.activeObject);

            int forwardCount = _result == null ? 0 : _result.forward.Count;
            int reverseCount = _result == null ? 0 : _result.reverse.Count;
            float blockHeight = lineHeight * (1 + Mathf.Max(forwardCount, reverseCount));
            Rect blockRect = GUILayoutUtility.GetRect(0f, blockHeight, GUILayout.ExpandWidth(true));
            DrawColumn(rowRect.x, blockRect.y, columnWidth, lineHeight, $"正向依赖（{forwardCount}）", _result?.forward);
            DrawColumn(rowRect.x + columnWidth + _columnSpacing, blockRect.y, columnWidth, lineHeight, $"反向引用（{reverseCount}）", _result?.reverse);
        }
        #endregion

        // 整块按绝对矩形绘制：分组布局会把子元素可用宽度压窄，Absolute Rect 才能与上方控件贴齐
        private void DrawColumn(float x_, float y_, float width_, float lineHeight_, string title_, List<DependencyEntry> entries_)
        {
            GUI.Label(new Rect(x_, y_, width_, lineHeight_), title_, EditorStyles.boldLabel);
            if (entries_ == null) return;
            for (int i = 0; i < entries_.Count; i++)
            {
                var itemRect = new Rect(x_, y_ + (i + 1) * lineHeight_, width_, lineHeight_);
                if (GUI.Button(itemRect, new GUIContent(entries_[i].DisplayName, entries_[i].assetPath))) Ping(entries_[i]);
            }
        }

        private void Ping(DependencyEntry entry_)
        {
            if (entry_.targetObject != null)
            {
                Selection.activeObject = entry_.targetObject;
                EditorGUIUtility.PingObject(entry_.targetObject);
                return;
            }
            var obj = AssetDatabase.LoadMainAssetAtPath(entry_.assetPath);
            if (obj != null) EditorGUIUtility.PingObject(obj);
        }
    }
}
