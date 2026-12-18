using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ToolBoxHub.DependencyGraph
{
    /// <summary>
    /// 依赖关系图命令：计算目标资源的正向依赖与反向引用。
    /// </summary>
    public static class DependencyGraphCommands
    {
        #region 分析依赖
        public static DependencyResult Analyze(Object target_)
        {
            var result = new DependencyResult();
            if (target_ == null) return result;
            string path = AssetDatabase.GetAssetPath(target_);
            if (string.IsNullOrEmpty(path)) return result;

            foreach (var dependency in AssetDatabase.GetDependencies(path, true))
                result.forward.Add(new DependencyEntry { assetPath = dependency });

            foreach (var guid in AssetDatabase.FindAssets(""))
            {
                var candidatePath = AssetDatabase.GUIDToAssetPath(guid);
                if (candidatePath == path) continue;
                if (System.Array.IndexOf(AssetDatabase.GetDependencies(candidatePath, false), path) < 0) continue;
                var owners = ResolvePrefabOwners(candidatePath, target_);
                if (owners.Count == 0) result.reverse.Add(new DependencyEntry { assetPath = candidatePath });
                else result.reverse.AddRange(owners);
            }
            var activeScenePath = EditorSceneManager.GetActiveScene().path;
            if (!string.IsNullOrEmpty(activeScenePath))
                result.reverse.AddRange(ResolveSceneOwners(activeScenePath, target_));
            return result;
        }
        #endregion

        #region 下钻定位引用对象

        private static List<DependencyEntry> ResolvePrefabOwners(string assetPath_, Object target_)
        {
            var entries = new List<DependencyEntry>();
            if (!assetPath_.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase)) return entries;

            var prefabRoot = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath_);
            if (prefabRoot == null) return entries;

            var seen = new HashSet<Object>();
            foreach (var component in prefabRoot.GetComponentsInChildren<Component>(true))
            {
                if (component == null || !HasReference(component, target_)) continue;
                var owner = component.gameObject;
                if (!seen.Add(owner)) continue;
                entries.Add(new DependencyEntry
                {
                    assetPath = assetPath_,
                    hierarchyPath = GetHierarchyPath(owner.transform),
                    targetObject = owner
                });
            }
            return entries;
        }

        private static List<DependencyEntry> ResolveSceneOwners(string assetPath_, Object target_)
        {
            var entries = new List<DependencyEntry>();
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return entries;

            var seen = new HashSet<Object>();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var component in root.GetComponentsInChildren<Component>(true))
                {
                    if (component == null || !HasReference(component, target_)) continue;
                    var owner = component.gameObject;
                    if (!seen.Add(owner)) continue;
                    entries.Add(new DependencyEntry
                    {
                        assetPath = assetPath_,
                        hierarchyPath = GetHierarchyPath(owner.transform),
                        targetObject = owner
                    });
                }
            }
            return entries;
        }

        private static bool HasReference(Component component_, Object target_)
        {
            if (component_ is Transform) return false;
            using (var serializedObject = new SerializedObject(component_))
            {
                var iterator = serializedObject.GetIterator();
                while (iterator.NextVisible(true))
                {
                    if (iterator.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (iterator.objectReferenceValue == target_) return true;
                }
            }
            return false;
        }

        private static string GetHierarchyPath(Transform transform_)
        {
            var names = new List<string>();
            while (transform_ != null)
            {
                names.Add(transform_.name);
                transform_ = transform_.parent;
            }
            names.Reverse();
            return string.Join("/", names);
        }
        #endregion
    }
}
