using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.RuntimeTimer
{
    /// <summary>
    /// 运行时计时器配置：自定义倒计时秒数与是否受游戏内时间缩放影响，懒加载单例，持久化走 .asset。
    /// </summary>
    public class SO_RuntimeTimerConfig : ScriptableObject
    {
        [SerializeField] private double _customSeconds = 30d;
        [SerializeField] private bool _affectedByTimeScale;

        public double CustomSeconds { get => _customSeconds; set => _customSeconds = value; }
        public bool AffectedByTimeScale { get => _affectedByTimeScale; set => _affectedByTimeScale = value; }

        private static SO_RuntimeTimerConfig _instance;
        public static SO_RuntimeTimerConfig Instance
        {
            get
            {
                if (_instance) return _instance;
                return _instance = ToolBoxHubAssetStore.LoadOrCreate(
                    "RuntimeTimer/SO_RuntimeTimerConfig.asset",
                    () => CreateInstance<SO_RuntimeTimerConfig>());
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
