using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.ComponentNav
{
    /// <summary>
    /// 组件导航条配置：启用开关、Transform 条目显示与搜索框开关，懒加载单例，持久化走 .asset。
    /// </summary>
    public class SO_ComponentNavConfig : ScriptableObject
    {
        [SerializeField] private bool _enabled = true;
        [SerializeField] private bool _showTransform;
        [SerializeField] private bool _enableSearch = true;

        public bool Enabled { get => _enabled; set => _enabled = value; }
        public bool ShowTransform { get => _showTransform; set => _showTransform = value; }
        public bool EnableSearch { get => _enableSearch; set => _enableSearch = value; }

        private static SO_ComponentNavConfig _instance;
        public static SO_ComponentNavConfig Instance
        {
            get
            {
                if (_instance) return _instance;
                return _instance = ToolBoxHubAssetStore.LoadOrCreate(
                    "ComponentNav/SO_ComponentNavConfig.asset",
                    () => CreateInstance<SO_ComponentNavConfig>());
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
