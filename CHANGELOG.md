# 变更日志

本文件记录 ToolBoxHub 各发布版本的变化。格式参考 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)，版本号遵循[语义化版本](https://semver.org/lang/zh-CN/)。

每次发布新标签前，必须先在此文件中补齐对应版本的条目，再执行 `git tag`。标签的注解内容与此处条目保持一致。

## [Unreleased]

## [1.0.2] - 2026-12-04

### 新增

- ComponentNav：组件导航条，胶囊按钮横向排列，点击跳转至对应组件，支持搜索过滤与整体收起/展开。
- Shortcuts：快捷键速查，按上下文分类的树形列表，支持搜索模式切换、收藏与官方快捷键 ID 的中文名映射。
- TransformEnhancer：独立配置对象与编辑窗口（`SO_TransformEnhancerConfig`）。
- FolderColor：独立的染色配置窗口（`FolderColorWindow`）。

### 变更

- `SceneLoaderPanel` 重命名为 `SceneLoaderWindow`。
- `package.json` 描述更新，收录全部 13 个工具。
- README 补充 ComponentNav 与 Shortcuts 的截图与说明。

## [1.0.1] - 2026-11-29

### 修复

- AudioTrimmer：拖拽裁剪手柄时记录抓取偏移，消除按下瞬间手柄跳到鼠标位置的跳变。
- AudioTrimmer：手柄命中容差由 8px 增至 12px 并增加竖直方向容差，波形上下边缘亦可命中。
- AudioTrimmer：手柄区域显示水平调整光标；波形右侧增加内边距，末端手柄不再贴边。
- SceneLoader：改用 `EditorBuildSettings.sceneListChanged` 事件替代每 30 帧轮询的场景签名比较。
- SceneLoader：新增初始化播种标记，避免每次域重载都重复追加构建场景并写盘。
- FolderColor：染色与清除拆分为“仅选中文件夹”与“递归”两种模式，右键菜单相应拆为四项。

### 变更

- 移除冗余的 `EToolCategory.ProjectNotes` 分类，“项目笔记”归入“通用”。
- SceneLoader 的 Save 职责由 `AddMissingBuildScenes` 上移到调用方，避免隐式写盘。

### 文档

- 补充 11 张工具截图。
- README 重构为逐工具的“使用 / 配置与限制”结构。

## [1.0.0] - 2026-11-29

### 新增

- 统一工具箱面板（`ToolBoxHub` → 工具箱面板），按“通用 / Project 资产管理 / 编辑器视图增强 / 场景工作流 / 运行时调试”分组。
- ProjectNotes：项目内待办、提醒与开发笔记，支持标签筛选、置顶与自动保存。
- FolderColor：Project 文件夹图标染色，提供面板与右键菜单两种入口。
- CodePreview：文本资源只读代码视图，含行号与 9 类 token 语法高亮。
- SceneLoader：编辑场景快速切换，提供主工具栏下拉入口。
- TransformEnhancer：Transform Inspector 随机、复位、复制与粘贴。
- PlayerPrefsEditor：本地 PlayerPrefs 查看与编辑。
- AudioTrimmer：WAV 音频裁剪与导出。
- AssetRenamer：按前缀、后缀、查找替换、序号与大小写规则批量重命名资源。
- DependencyGraph：资源引用关系分析。
- HierarchyIcons：按组件类型在 Hierarchy 中叠加图标。
- TimeScale：运行时时间缩放调节。

### 说明

- 零第三方依赖，支持 Unity 2021.3 及以上。
- 代码全部位于 `Editor/`，由 asmdef 的 `includePlatforms` 限定为 Editor-only，不进入 Player 构建。
- 配置以 ScriptableObject 形式存放于项目内，可随版本控制共享。

[Unreleased]: https://github.com/mzyqzmd/ToolBoxHub/compare/v1.0.2...Development
[1.0.2]: https://github.com/mzyqzmd/ToolBoxHub/compare/v1.0.1...v1.0.2
[1.0.1]: https://github.com/mzyqzmd/ToolBoxHub/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/mzyqzmd/ToolBoxHub/releases/tag/v1.0.0
