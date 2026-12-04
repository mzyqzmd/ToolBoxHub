using System;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.SceneLoader
{
    /// <summary>
    /// 场景切换面板：在工具箱内直接维护场景条目。
    /// </summary>
    public class SceneLoaderWindow : EditorWindow
    {
        private SerializedObject _serializedConfig;
        private SerializedProperty _entries;

        private void OnGUI() => DrawContent();

        #region 绘制配置面板
        public void DrawContent(float availableWidth_ = -1f)
        {
            EnsureSerialized();
            EditorGUILayout.HelpBox("以下条目会显示在顶部工具栏的场景下拉中，方便快速切换常用场景。", MessageType.Info);
            _serializedConfig.Update();

            if (_entries.arraySize == 0) EditorGUILayout.HelpBox("尚未配置场景条目。", MessageType.Info);
            for (int i = 0; i < _entries.arraySize; i++)
            {
                SerializedProperty entry = _entries.GetArrayElementAtIndex(i);
                SerializedProperty displayName = entry.FindPropertyRelative("displayName");
                SerializedProperty scene = entry.FindPropertyRelative("scene");
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(displayName, new GUIContent("Display Name"));
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(scene, new GUIContent("Scene"));
                if (EditorGUI.EndChangeCheck())
                    displayName.stringValue = scene.objectReferenceValue is SceneAsset sceneAsset ? sceneAsset.name : string.Empty;
                if (GUILayout.Button("X", GUILayout.Width(22f))) Mutate(() => SO_SceneLoaderConfig.Instance.RemoveAt(i));
                EditorGUILayout.EndHorizontal();
            }

            ApplyPendingChanges();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Scene Entry")) Mutate(() => SO_SceneLoaderConfig.Instance.AddEntry());
            if (GUILayout.Button("Remove Last Entry")) Mutate(SO_SceneLoaderConfig.Instance.RemoveLastEntry);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("场景被删除或引用失效时，下拉中的条目会置灰并标记 Missing。", EditorStyles.miniLabel);
        }
        #endregion

        #region 提交挂起修改
        public void ApplyPendingChanges()
        {
            if (_serializedConfig == null) return;
            if (_serializedConfig.ApplyModifiedProperties()) SO_SceneLoaderConfig.Instance.Save();
        }
        #endregion

        private void EnsureSerialized()
        {
            if (_serializedConfig != null && _serializedConfig.targetObject == SO_SceneLoaderConfig.Instance) return;
            _serializedConfig = new SerializedObject(SO_SceneLoaderConfig.Instance);
            _entries = _serializedConfig.FindProperty("_entries");
        }

        private void Mutate(Action mutate_)
        {
            ApplyPendingChanges();
            mutate_();
            _serializedConfig.Update();
            SceneLoaderToolbar.RefreshLabel();
        }
    }
}
