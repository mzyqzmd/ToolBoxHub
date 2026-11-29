using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.SceneLoader
{
    /// <summary>
    /// 场景切换配置：懒加载单例，持久化场景条目列表。
    /// </summary>
    public class SO_SceneLoaderConfig : ScriptableObject
    {
        [SerializeField] private List<SceneEntry> _entries = new List<SceneEntry>();
        [SerializeField] private bool _buildScenesSeeded;

        private static SO_SceneLoaderConfig _instance;

        public IReadOnlyList<SceneEntry> Entries => _entries;

        public static SO_SceneLoaderConfig Instance
        {
            get
            {
                if (_instance) return _instance;
                return _instance = ToolBoxHubAssetStore.LoadOrCreate(
                    "SceneLoader/SO_SceneLoaderConfig.asset",
                    () => CreateInstance<SO_SceneLoaderConfig>(),
                    config_ => config_.SeedDefaultEntry());
            }
        }

        #region 配置读写
        public void AddEntry(string displayName_ = "New Scene")
        {
            _entries.Add(new SceneEntry { displayName = displayName_ });
            Save();
        }

        public bool AddMissingBuildScenes()
        {
            bool added = false;
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene != null && AddSceneIfMissing(scene.path)) added = true;
            return added;
        }

        public void RemoveLastEntry()
        {
            if (_entries.Count > 0) RemoveAt(_entries.Count - 1);
        }

        public void RemoveAt(int index_)
        {
            if (index_ < 0 || index_ >= _entries.Count) return;
            _entries.RemoveAt(index_);
            Save();
        }

        public SceneEntry GetEntry(string scenePath_)
        {
            if (string.IsNullOrEmpty(scenePath_)) return null;
            foreach (var entry in _entries)
                if (entry != null && entry.scene != null && AssetDatabase.GetAssetPath(entry.scene) == scenePath_)
                    return entry;
            return null;
        }

        public string GetDisplayName(string scenePath_)
        {
            var entry = GetEntry(scenePath_);
            if (entry != null && !string.IsNullOrEmpty(entry.displayName)) return entry.displayName;
            return string.IsNullOrEmpty(scenePath_) ? "Scene Loader" : Path.GetFileNameWithoutExtension(scenePath_);
        }

        public void Save()
        {
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }
        #endregion

        private bool AddSceneIfMissing(string scenePath_)
        {
            if (string.IsNullOrEmpty(scenePath_) || GetEntry(scenePath_) != null) return false;
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath_);
            if (sceneAsset == null) return false;
            _entries.Add(new SceneEntry { displayName = Path.GetFileNameWithoutExtension(scenePath_), scene = sceneAsset });
            EditorUtility.SetDirty(this);
            return true;
        }

        private void SeedDefaultEntry()
        {
            if (_buildScenesSeeded) return;
            _buildScenesSeeded = true;
            AddMissingBuildScenes();
            Save();
        }
    }
}
