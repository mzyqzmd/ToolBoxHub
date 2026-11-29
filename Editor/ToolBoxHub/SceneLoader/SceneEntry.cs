using System;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.SceneLoader
{
    /// <summary>
    /// 场景条目：配置页中显示的名称与对应场景资产。
    /// </summary>
    [Serializable]
    public sealed class SceneEntry
    {
        public string displayName;
        public SceneAsset scene;
    }
}
