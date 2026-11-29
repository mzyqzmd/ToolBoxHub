using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.HierarchyIcons
{
    /// <summary>
    /// 层级图标规则编辑窗口：全局开关、规则增删与预设应用，改动即时生效。
    /// </summary>
    public class HierarchyIconsWindow : EditorWindow
    {
        private Vector2 _scroll;

        private void OnGUI() => DrawContent();

        public static void Open() => GetWindow<HierarchyIconsWindow>("层级图标");

        public void DrawContent(float availableWidth_ = -1f)
        {
            float width = availableWidth_ >= 0f ? availableWidth_ : EditorGUIUtility.currentViewWidth - 32f;
            float toggleWidth = Mathf.Clamp(width * 0.08f, 16f, 28f);
            float deleteWidth = Mathf.Clamp(width * 0.07f, 18f, 24f);
            var config = SO_HierarchyIconsConfig.Instance;
            EditorGUILayout.Space(8);
            config.Enabled = EditorGUILayout.ToggleLeft("启用层级图标", config.Enabled);

            EditorGUILayout.Space(8);
            EditorGUILayout.HelpBox("类型名支持全名（如 UnityEngine.Camera）或短名（如 Camera），留空图标将自动使用组件内置图标。", MessageType.Info);
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("组件图标规则", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal(GUILayout.MinWidth(0));
            EditorGUILayout.LabelField("启用", GUILayout.Width(toggleWidth));
            EditorGUILayout.LabelField("组件类型名", GUILayout.ExpandWidth(true), GUILayout.MinWidth(0));
            EditorGUILayout.LabelField("图标", GUILayout.ExpandWidth(true), GUILayout.MinWidth(0));
            EditorGUILayout.LabelField("", GUILayout.Width(deleteWidth));
            EditorGUILayout.EndHorizontal();

            _scroll = EditorGUILayout.BeginScrollView(_scroll, false, false, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0));
            var rules = config.GetRules();
            for (int i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                using (new EditorGUILayout.HorizontalScope(GUILayout.MinWidth(0)))
                {
                    rule.enabled = EditorGUILayout.ToggleLeft("", rule.enabled, GUILayout.Width(toggleWidth));
                    rule.ruleName = EditorGUILayout.TextField(rule.ruleName, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0));
                    rule.icon = (Texture2D)EditorGUILayout.ObjectField(rule.icon, typeof(Texture2D), false, GUILayout.ExpandWidth(true), GUILayout.MinWidth(0));
                    if (GUILayout.Button("X", GUILayout.Width(deleteWidth)))
                    {
                        config.RemoveRule(rule.ruleName);
                        break;
                    }
                }
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("应用常用预设"))
                config.ApplyPresets();
            if (GUILayout.Button("+ 添加规则"))
                config.AddRule("", null);
            EditorGUILayout.EndHorizontal();

            if (GUI.changed)
            {
                config.Save();
                HierarchyIconsCommands.ClearCache();
            }
        }
    }
}
