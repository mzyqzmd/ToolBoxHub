using System.Collections.Generic;

namespace ToolBoxHub.DependencyGraph
{
    /// <summary>依赖分析结果：正向依赖列表与反向引用列表。</summary>
    public sealed class DependencyResult
    {
        public List<DependencyEntry> forward = new List<DependencyEntry>();
        public List<DependencyEntry> reverse = new List<DependencyEntry>();
    }
}
