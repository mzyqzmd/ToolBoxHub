using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ToolBoxHub.ComponentNav
{
    /// <summary>
    /// 组件导航条注入钩子：[InitializeOnLoad] 巡检所有 Inspector 窗口并在顶部插入固定导航条；
    /// 固定条不可用时降级为 Editor.finishedDefaultHeaderGUI 绘制。
    /// </summary>
    [InitializeOnLoad]
    public static class ComponentNavHook
    {
        private const string _containerName = "toolboxhub-component-nav";
        private const double _pollInterval = 0.5d;

        private static readonly Dictionary<EditorWindow, IMGUIContainer> _injected = new();
        private static readonly List<EditorWindow> _aliveWindows = new();
        private static double _nextPollTime;

        static ComponentNavHook()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
            AssemblyReloadEvents.afterAssemblyReload -= OnAfterReload;
            AssemblyReloadEvents.afterAssemblyReload += OnAfterReload;
            Editor.finishedDefaultHeaderGUI -= DrawFallback;
            Editor.finishedDefaultHeaderGUI += DrawFallback;
        }

        #region 对外能力
        /// <summary>配置改动后立即重巡检注入状态并重绘已注入的 Inspector。</summary>
        public static void Refresh()
        {
            _nextPollTime = 0d;
            Poll();
            foreach (var pair in _injected)
                if (pair.Key != null) pair.Key.Repaint();
        }
        #endregion

        private static void OnAfterReload() => _nextPollTime = 0d;

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _nextPollTime) return;
            _nextPollTime = EditorApplication.timeSinceStartup + _pollInterval;
            if (!SO_ComponentNavConfig.Instance.Enabled)
            {
                RemoveAll();
                return;
            }
            if (!ComponentNavCommands.IsSupported) return;
            RemoveClosedWindows();
            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                if (ComponentNavCommands.IsInspectorWindow(window) && !_injected.ContainsKey(window)) TryInject(window);
        }

        private static void TryInject(EditorWindow window_)
        {
            var root = window_.rootVisualElement;
            if (root == null) return;
            var container = root.Q<IMGUIContainer>(_containerName);
            if (container == null)
            {
                container = new IMGUIContainer { name = _containerName };
                container.onGUIHandler = () => ComponentNavBar.Draw(window_);
                root.Insert(0, container);
            }
            _injected[window_] = container;
        }

        private static void RemoveClosedWindows()
        {
            if (_injected.Count == 0) return;
            _aliveWindows.Clear();
            foreach (var pair in _injected)
                if (pair.Key != null) _aliveWindows.Add(pair.Key);
            if (_aliveWindows.Count == _injected.Count) return;
            _injected.Clear();
            foreach (var window in _aliveWindows) TryInject(window);
        }

        private static void RemoveAll()
        {
            foreach (var pair in _injected)
            {
                if (pair.Key == null) continue;
                pair.Value?.RemoveFromHierarchy();
            }
            _injected.Clear();
        }

        private static void DrawFallback(Editor editor_)
        {
            if (editor_ == null || editor_.target is not GameObject) return;
            if (!SO_ComponentNavConfig.Instance.Enabled) return;
            if (!ComponentNavCommands.TryGetInspectorWindow(editor_, out var inspector)) return;
            if (_injected.ContainsKey(inspector)) return;
            ComponentNavBar.Draw(inspector);
        }
    }
}
