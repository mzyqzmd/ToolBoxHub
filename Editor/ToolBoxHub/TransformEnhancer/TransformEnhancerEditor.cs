using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.TransformEnhancer
{
    /// <summary>
    /// Transform 增强 Inspector：保留内置面板，并在下方绘制旋转与缩放随机、复位、复制与粘贴按钮。
    /// </summary>
    [CustomEditor(typeof(Transform))]
    [CanEditMultipleObjects]
    public sealed class TransformEnhancerEditor : Editor
    {
        private const string _internalEditorTypeName = "UnityEditor.TransformInspector";

        private Editor _defaultEditor;
        private bool _triedCreateDefaultEditor;

        private void OnEnable()
        {
            if (_triedCreateDefaultEditor) return;
            _triedCreateDefaultEditor = true;
            Type editorType = typeof(Editor).Assembly.GetType(_internalEditorTypeName, false);
            if (editorType == null) return;
            _defaultEditor = CreateEditor(target, editorType);
        }

        private void OnDisable()
        {
            if (!_defaultEditor) return;
            DestroyImmediate(_defaultEditor);
            _defaultEditor = null;
        }

        public override void OnInspectorGUI()
        {
            DrawNativeInspector();
            if (!SO_TransformEnhancerConfig.Instance.Enabled) return;
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Transform Enhancer", EditorStyles.boldLabel);
            DrawButtons();
        }

        private void DrawNativeInspector()
        {
            if (_defaultEditor)
            {
                _defaultEditor.OnInspectorGUI();
                return;
            }
            EditorGUILayout.HelpBox("无法加载 Unity 内置 Transform 面板，已回退到默认 Inspector 绘制。", MessageType.Warning);
            DrawDefaultInspector();
        }

        private void DrawButtons()
        {
            if (GUILayout.Button("随机化 Rotation", GUILayout.ExpandWidth(true))) TransformEnhancerActions.RandomizeRotation(GetSelectedTransforms());
            if (GUILayout.Button("随机化 Scale", GUILayout.ExpandWidth(true))) TransformEnhancerActions.RandomizeScale(GetSelectedTransforms());
            if (GUILayout.Button("Reset Transform", GUILayout.ExpandWidth(true))) TransformEnhancerActions.Reset(GetSelectedTransforms());
            if (GUILayout.Button("Copy Transform", GUILayout.ExpandWidth(true)) && target is Transform primaryTransform) TransformEnhancerActions.Copy(primaryTransform);
            using (new EditorGUI.DisabledScope(!TransformClipboard.HasSnapshot))
                if (GUILayout.Button("Paste Transform", GUILayout.ExpandWidth(true))) TransformEnhancerActions.Paste(GetSelectedTransforms());
        }

        private Transform[] GetSelectedTransforms()
        {
            var transforms = new List<Transform>();
            foreach (UnityEngine.Object target_ in targets)
                if (target_ is Transform transform) transforms.Add(transform);
            return transforms.ToArray();
        }
    }
}
