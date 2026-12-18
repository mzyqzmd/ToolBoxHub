using System.IO;
using UnityEngine;

namespace ToolBoxHub.DependencyGraph
{
    /// <summary>依赖分析结果项：资产路径项或预制体内的具体对象项。</summary>
    public sealed class DependencyEntry
    {
        public string assetPath;
        public string hierarchyPath;
        public Object targetObject;

        public string DisplayName => string.IsNullOrEmpty(hierarchyPath) ? Path.GetFileName(assetPath) : hierarchyPath;
    }
}
