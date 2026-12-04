using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.TransformEnhancer
{
    /// <summary>
    /// Transform 增强配置：是否在 Transform 面板下方绘制增强按钮，懒加载单例，持久化走 .asset。
    /// </summary>
    public class SO_TransformEnhancerConfig : ScriptableObject
    {
        [SerializeField] private bool _enabled = true;

        public bool Enabled { get => _enabled; set => _enabled = value; }

        private static SO_TransformEnhancerConfig _instance;
        public static SO_TransformEnhancerConfig Instance
        {
            get
            {
                if (_instance) return _instance;
                return _instance = ToolBoxHubAssetStore.LoadOrCreate(
                    "TransformEnhancer/SO_TransformEnhancerConfig.asset",
                    () => CreateInstance<SO_TransformEnhancerConfig>());
            }
        }

        #region 配置写回
        public void Save()
        {
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }
        #endregion
    }
}
