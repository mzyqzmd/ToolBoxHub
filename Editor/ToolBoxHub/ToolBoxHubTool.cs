using System;

namespace ToolBoxHub
{
    /// <summary>统一面板的工具元数据：名称、分组、说明与内容绘制入口。</summary>
    public sealed class ToolBoxHubTool
    {
        private readonly string _name;
        private readonly EToolCategory _category;
        private readonly string _description;
        private readonly Action _drawAction;

        public ToolBoxHubTool(string name_, EToolCategory category_, string description_, Action drawAction_)
        {
            _name = name_;
            _category = category_;
            _description = description_;
            _drawAction = drawAction_;
        }

        public string Name => _name;
        public EToolCategory Category => _category;
        public string Description => _description;
        public Action DrawAction => _drawAction;
    }
}
