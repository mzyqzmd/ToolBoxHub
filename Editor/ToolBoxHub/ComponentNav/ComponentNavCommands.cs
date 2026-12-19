using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ToolBoxHub.ComponentNav
{
    /// <summary>
    /// 组件导航条的唯一反射收口：访问 Inspector 的组件编辑器列表、滚动区与组件元素，并提供折叠、展开、跳转与图标能力。
    /// 内部成员全部静态缓存；解析或调用失败时静默降级，绝不打断 Inspector 原生绘制。
    /// </summary>
    public static class ComponentNavCommands
    {
        private const string _propertyEditorTypeName = "UnityEditor.PropertyEditor";
        private const string _inspectorWindowTypeName = "UnityEditor.InspectorWindow";
        private const string _editorElementTypeName = "UnityEditor.UIElements.EditorElement";
        private const string _inspectorElementTypeName = "UnityEditor.UIElements.InspectorElement";
        private const BindingFlags _memberFlags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const int _inspectorElementSearchDepth = 3;
        private const int _scrollRetryFrames = 4;

        private static readonly HashSet<string> _warnedKeys = new();
        private static readonly Type _propertyEditorType = ResolveType(_propertyEditorTypeName);
        private static readonly Type _inspectorWindowType = ResolveType(_inspectorWindowTypeName);
        private static readonly Type _editorElementType = ResolveType(_editorElementTypeName);
        private static readonly Type _inspectorElementType = ResolveType(_inspectorElementTypeName);
        private static readonly PropertyInfo _trackerProperty = FindProperty(_propertyEditorType, "tracker");
        private static readonly PropertyInfo _propertyViewerProperty = FindProperty(typeof(Editor), "propertyViewer");
        private static readonly FieldInfo _scrollViewField = FindField(_propertyEditorType, "m_ScrollView");
        private static readonly FieldInfo _editorIndexField = FindField(_editorElementType, "m_EditorIndex");
        private static readonly MethodInfo _setExpandedMethod = FindMethod(_propertyEditorType, "SetTrackerExpandedState", 3);
        private static readonly MethodInfo _expandAllMethod = FindMethod(_propertyEditorType, "ExpandAllComponents", 0);
        private static readonly MethodInfo _forceRebuildMethod = FindFirstMethod(typeof(ActiveEditorTracker), "ForceRebuild", "Rebuild", "RebuildIfNecessary");
        private static readonly Func<UnityEngine.Object, Texture> _getIconForObject = CreateGetIconForObject();
        private static readonly Dictionary<Type, Texture> _iconCache = new();
        private static Texture _missingScriptIcon;

        private static EditorWindow _pendingInspector;
        private static int _pendingEditorIndex;
        private static int _scrollRetryBudget;

        static ComponentNavCommands()
        {
            AssemblyReloadEvents.afterAssemblyReload -= ClearIconCache;
            AssemblyReloadEvents.afterAssemblyReload += ClearIconCache;
            if (!IsSupported) Debug.LogWarning("[ComponentNav] 当前 Unity 版本缺少所需内部成员，组件导航条不可用。");
        }

        #region Inspector 结构访问
        /// <summary>当前 Unity 版本是否具备导航条所需的全部内部成员。</summary>
        public static bool IsSupported => _propertyEditorType != null && _trackerProperty != null && _scrollViewField != null
            && _editorElementType != null && _editorIndexField != null && _setExpandedMethod != null;

        public static bool IsInspectorWindow(EditorWindow window_) => window_ != null && _inspectorWindowType != null && _inspectorWindowType.IsInstanceOfType(window_);

        public static bool TryGetTracker(EditorWindow inspector_, out ActiveEditorTracker tracker_)
        {
            tracker_ = null;
            if (inspector_ == null || _trackerProperty == null) return false;
            try { tracker_ = _trackerProperty.GetValue(inspector_) as ActiveEditorTracker; }
            catch (Exception exception_) { WarnOnce(nameof(TryGetTracker), exception_); }
            return tracker_ != null;
        }

        public static bool TryGetScrollView(EditorWindow inspector_, out ScrollView scrollView_)
        {
            scrollView_ = null;
            if (inspector_ == null || _scrollViewField == null) return false;
            try { scrollView_ = _scrollViewField.GetValue(inspector_) as ScrollView; }
            catch (Exception exception_) { WarnOnce(nameof(TryGetScrollView), exception_); }
            return scrollView_ != null;
        }

        public static bool TryGetInspectorWindow(Editor editor_, out EditorWindow inspector_)
        {
            inspector_ = null;
            if (editor_ == null || _propertyViewerProperty == null) return false;
            try { inspector_ = _propertyViewerProperty.GetValue(editor_) as EditorWindow; }
            catch (Exception exception_) { WarnOnce(nameof(TryGetInspectorWindow), exception_); }
            return inspector_ != null;
        }

        public static void CollectEditorElements(ScrollView scrollView_, Dictionary<int, VisualElement> result_)
        {
            if (scrollView_ == null || result_ == null) return;
            WalkEditorElements(scrollView_.contentContainer, element => { result_[GetEditorIndex(element)] = element; return false; });
        }

        public static bool TryFindEditorElement(ScrollView scrollView_, int editorIndex_, out VisualElement element_)
        {
            element_ = null;
            if (scrollView_ == null) return false;
            VisualElement matched = null;
            bool found = WalkEditorElements(scrollView_.contentContainer, element =>
            {
                if (GetEditorIndex(element) != editorIndex_) return false;
                matched = element;
                return true;
            });
            element_ = matched;
            return found;
        }

        public static bool IsExpanded(VisualElement editorElement_)
        {
            if (editorElement_ == null || _inspectorElementType == null) return false;
            var inspectorElement = FindInspectorElement(editorElement_, _inspectorElementSearchDepth);
            return inspectorElement != null && inspectorElement.layout.height > 0f;
        }
        #endregion

        #region 折叠与展开
        public static bool SetExpanded(EditorWindow inspector_, ActiveEditorTracker tracker_, int editorIndex_, bool expanded_)
        {
            if (inspector_ == null || tracker_ == null || _setExpandedMethod == null) return false;
            try
            {
                _setExpandedMethod.Invoke(inspector_, new object[] { tracker_, editorIndex_, expanded_ });
                return true;
            }
            catch (Exception exception_) { WarnOnce(nameof(SetExpanded), exception_); return false; }
        }

        public static bool ExpandAll(EditorWindow inspector_)
        {
            if (inspector_ == null || _expandAllMethod == null) return false;
            try
            {
                _expandAllMethod.Invoke(inspector_, null);
                return true;
            }
            catch (Exception exception_) { WarnOnce(nameof(ExpandAll), exception_); return false; }
        }

        public static bool CollapseAll(EditorWindow inspector_, ActiveEditorTracker tracker_)
        {
            var editors = tracker_ == null ? null : tracker_.activeEditors;
            if (editors == null) return false;
            bool changed = false;
            for (int i = 0; i < editors.Length; i++)
            {
                var editor = editors[i];
                if (editor == null || editor.target is not Component) continue;
                changed |= SetExpanded(inspector_, tracker_, i, false);
            }
            return changed;
        }

        /// <summary>强制重建组件编辑器列表，使移除后的导航条立即刷新；缺失该内部方法时静默跳过。</summary>
        public static bool ForceRebuildTracker(ActiveEditorTracker tracker_)
        {
            if (tracker_ == null || _forceRebuildMethod == null) return false;
            try
            {
                _forceRebuildMethod.Invoke(tracker_, null);
                return true;
            }
            catch (Exception exception_) { WarnOnce(nameof(ForceRebuildTracker), exception_); return false; }
        }
        #endregion

        #region 跳转
        public static void ScrollToComponent(EditorWindow inspector_, int editorIndex_)
        {
            _pendingInspector = inspector_;
            _pendingEditorIndex = editorIndex_;
            _scrollRetryBudget = _scrollRetryFrames;
            EditorApplication.update -= ScrollPending;
            EditorApplication.update += ScrollPending;
        }

        public static void ScrollTo(ScrollView scrollView_, VisualElement element_)
        {
            if (scrollView_ == null || element_ == null) return;
            // ScrollView.ScrollTo(VisualElement) 只是"滚到可见"，这里显式把目标组件顶到视口顶部
            float contentY = element_.worldBound.y - scrollView_.contentContainer.worldBound.y;
            scrollView_.scrollOffset = new Vector2(scrollView_.scrollOffset.x, Mathf.Max(0f, contentY));
        }
        #endregion

        #region 图标
        public static Texture GetComponentIcon(Component component_)
        {
            if (component_ == null) return null;
            var type = component_.GetType();
            if (_iconCache.TryGetValue(type, out var cached)) return cached;
            var icon = ResolveIcon(component_, type);
            _iconCache[type] = icon;
            return icon;
        }

        public static Texture GetMissingScriptIcon()
        {
            if (_missingScriptIcon) return _missingScriptIcon;
            _missingScriptIcon = EditorGUIUtility.IconContent("cs Script Icon")?.image;
            return _missingScriptIcon;
        }
        #endregion

        private static void ScrollPending()
        {
            // 折叠状态变化会让 Inspector 重建并还原滚动位置，因此连续几帧重复定位直到稳定
            if (--_scrollRetryBudget <= 0) EditorApplication.update -= ScrollPending;
            if (!TryGetScrollView(_pendingInspector, out var scrollView)) return;
            if (!TryFindEditorElement(scrollView, _pendingEditorIndex, out var element)) return;
            ScrollTo(scrollView, element);
        }

        private static bool WalkEditorElements(VisualElement parent_, Func<VisualElement, bool> visitor_)
        {
            if (parent_ == null || _editorElementType == null || _editorIndexField == null) return false;
            for (int i = 0; i < parent_.childCount; i++)
            {
                var child = parent_[i];
                if (_editorElementType.IsInstanceOfType(child) && visitor_(child)) return true;
                if (WalkEditorElements(child, visitor_)) return true;
            }
            return false;
        }

        private static int GetEditorIndex(VisualElement element_)
        {
            try { return (int)_editorIndexField.GetValue(element_); }
            catch (Exception exception_) { WarnOnce(nameof(GetEditorIndex), exception_); return -1; }
        }

        private static VisualElement FindInspectorElement(VisualElement parent_, int depth_)
        {
            if (parent_ == null || depth_ < 0) return null;
            for (int i = 0; i < parent_.childCount; i++)
            {
                var child = parent_[i];
                if (_inspectorElementType.IsInstanceOfType(child)) return child;
                var found = FindInspectorElement(child, depth_ - 1);
                if (found != null) return found;
            }
            return null;
        }

        private static Texture ResolveIcon(Component component_, Type type_)
        {
            var icon = _getIconForObject?.Invoke(component_);
            if (icon != null) return icon;
            icon = EditorGUIUtility.ObjectContent(component_, type_)?.image;
            if (icon != null) return icon;
            icon = AssetPreview.GetMiniTypeThumbnail(type_);
            return icon != null ? icon : EditorGUIUtility.ObjectContent(null, type_)?.image;
        }

        private static Func<UnityEngine.Object, Texture> CreateGetIconForObject()
        {
            try
            {
                foreach (var method in typeof(EditorGUIUtility).GetMethods(_memberFlags))
                {
                    if (method.Name != "GetIconForObject") continue;
                    var parameters = method.GetParameters();
                    if (parameters.Length != 1 || parameters[0].ParameterType != typeof(UnityEngine.Object)) continue;
                    if (!typeof(Texture).IsAssignableFrom(method.ReturnType)) continue;
                    return (Func<UnityEngine.Object, Texture>)Delegate.CreateDelegate(typeof(Func<UnityEngine.Object, Texture>), method);
                }
            }
            catch (Exception exception_) { WarnOnce(nameof(CreateGetIconForObject), exception_); }
            return null;
        }

        private static Type ResolveType(string fullName_)
        {
            var type = typeof(Editor).Assembly.GetType(fullName_, false);
            if (type != null) return type;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(fullName_, false);
                if (type != null) return type;
            }
            return null;
        }

        private static FieldInfo FindField(Type type_, string name_)
        {
            for (var current = type_; current != null; current = current.BaseType)
            {
                var field = current.GetField(name_, _memberFlags);
                if (field != null) return field;
            }
            return null;
        }

        private static PropertyInfo FindProperty(Type type_, string name_)
        {
            for (var current = type_; current != null; current = current.BaseType)
            {
                var property = current.GetProperty(name_, _memberFlags);
                if (property != null) return property;
            }
            return null;
        }

        private static MethodInfo FindMethod(Type type_, string name_, int parameterCount_)
        {
            for (var current = type_; current != null; current = current.BaseType)
                foreach (var method in current.GetMethods(_memberFlags))
                    if (method.Name == name_ && method.GetParameters().Length == parameterCount_) return method;
            return null;
        }

        private static MethodInfo FindFirstMethod(Type type_, params string[] names_)
        {
            foreach (var name in names_)
            {
                var method = FindMethod(type_, name, 0);
                if (method != null) return method;
            }
            return null;
        }

        private static void ClearIconCache()
        {
            _iconCache.Clear();
            _missingScriptIcon = null;
        }

        private static void WarnOnce(string key_, Exception exception_)
        {
            if (_warnedKeys.Add(key_)) Debug.LogWarning($"[ComponentNav] {key_} 失败：{exception_.Message}");
        }
    }
}
