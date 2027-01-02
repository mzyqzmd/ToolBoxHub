# ToolBoxHub

零第三方依赖的 Unity Editor 工具箱，提供项目笔记、快捷键速查、文件夹染色、资源重命名、依赖分析、PlayerPrefs 编辑、音频裁剪、层级图标、代码预览、组件导航、场景切换、Transform 增强、时间缩放与运行时计时器等工具。

## 安装

在 Package Manager 中选择 `Install package from git URL`，输入：

```text
https://github.com/mzyqzmd/ToolBoxHub.git#main
```

也可写入 `Packages/manifest.json`：

```json
"com.mzyqzmd.editor": "https://github.com/mzyqzmd/ToolBoxHub.git#main"
```

`main` 分支始终保持可安装状态，开发中的改动放在 `Development` 分支。需要钉住某个已发布版本时，把 `#main` 换成对应标签，例如 `#v1.0.6`。

### 更新到最新 main

Unity 通过 `packages-lock.json` 锁定 git 依赖的具体提交，因此 `main` 前进后不会静默升级。在 Package Manager 中选中本包并点击 `Update`，即可拉取 `main` 的最新提交；若未显示该按钮，可先点击 Package Manager 左下角的刷新按钮。

部分旧版本 Unity 对 git 包不提供 `Update` 按钮，此时可在 Package Manager 中移除本包后重新用上面的 URL 添加，或删除 `packages-lock.json` 中 `com.mzyqzmd.editor` 的条目后让 Unity 重新解析。

## 版本历史

完整的版本变更记录见 [CHANGELOG.md](CHANGELOG.md)。每个发布标签均带注解说明，可用 `git tag -n99` 查看；GitHub 的 Tags 页面只列出标签与对应提交，不显示注解内容，按版本查看更新说明以 CHANGELOG 为准。

## 环境与入口

- 在 Unity `2022.3.62f3c1` 下开发验证；建议使用 Unity 2021.3 LTS 及以上版本。
- 脚本位于 UPM 包的 `Editor/`，通过 `includePlatforms: ["Editor"]` 的 asmdef 限定为 Editor-only，不进入 Player 构建。
- 统一入口：`ToolBoxHub` → `工具箱面板`。
- 面板左侧按通用、Project 资产管理、编辑器视图增强、场景工作流、运行时调试分组；右侧显示当前工具。
- 部分工具在面板之外另有入口：文件夹染色支持 Project 右键菜单，场景切换支持主工具栏下拉，代码预览与组件导航直接作用于 Inspector。

## 工具一览

| 工具 | 解决问题 | 主要入口 |
| --- | --- | --- |
| ProjectNotes | 在项目内管理待办、提醒和开发笔记 | 工具箱面板 → 项目笔记 |
| Shortcuts | 速查、搜索并收藏当前工程的快捷键绑定 | 工具箱面板 → 快捷键速查 |
| FolderColor | 给 Project 文件夹图标染色 | 工具箱面板 / Project 右键菜单 |
| AssetRenamer | 按规则批量重命名资产 | 工具箱面板 → 资源重命名 |
| DependencyGraph | 查看资产的正向依赖与反向引用，可下钻子物体 | 工具箱面板 → 依赖分析 |
| PlayerPrefsEditor | 查看和编辑本地 PlayerPrefs | 工具箱面板 → PlayerPrefs 编辑 |
| AudioTrimmer | 裁剪音频并导出 WAV | 工具箱面板 → 音频裁剪 |
| HierarchyIcons | 在 Hierarchy 每行显示组件图标 | 工具箱面板 → 层级图标 |
| CodePreview | 以只读代码视图查看文本资源 | 工具箱面板 / 资源 Inspector |
| ComponentNav | 在 Inspector 顶部快速展开、跳转组件并清理 Missing Script | 工具箱面板 → 组件导航 / Inspector 顶部导航条 |
| SceneLoader | 快速切换常用编辑场景 | 工具箱面板 / 主工具栏下拉 |
| TransformEnhancer | 随机、复位、复制和粘贴 Transform | Transform Inspector |
| TimeScale | Play 模式下调整游戏运行时倍速 | 工具箱面板 → 时间缩放 |
| RuntimeTimer | Play 模式下正计时与倒计时并存、变红预警 | 工具箱面板 → 运行时计时器 |

---

## 1. ProjectNotes：项目笔记

在项目内记录待办、提醒和开发笔记，支持标签筛选、置顶、多选操作和延迟自动保存。

**入口**：`ToolBoxHub` → `工具箱面板` → `项目笔记`。

### 使用

1. 点击 `+ 新建笔记`，创建标题为 `新笔记` 的条目，并自动聚焦标题输入框。
2. 左侧列表按置顶优先显示；点击选中单条，`Shift` 选择连续范围，`Ctrl/Command` 增减单条。
3. 右侧编辑标题、正文、标签和置顶状态；删除笔记需要二次确认。
4. 多选时右侧切换为批量面板，可批量置顶、取消置顶、设置标签或删除。
5. `标签管理` 支持新增、重命名和删除标签；重命名会同步更新引用该标签的笔记。
6. 标签筛选按多选“或”关系生效，`全部` 清空筛选；默认标签为 `Note`。
7. 图片块按原图宽高比显示：块高度随图片比例自动计算，完整显示、不变形、不留黑边；图片块不再提供高度拖拽手柄。
8. 双击图片块进入放大查看：覆盖层铺满整个工具箱面板（含左侧导航区），滚轮以光标为锚点缩放，左键、中键或右键按住拖动平移；工具栏只有 `适应窗口` 按钮，用 `Esc` 或双击图片退出。
9. 文本块中的长文本按块宽自动换行，不再向右溢出；文本块高度固定，可拖动块底部手柄调高或调矮。

### 配置与限制

- 数据文件：`Assets/Editor/ToolBoxHub/ProjectNotes/SO_ProjectNotesData.asset`，缺少时会自动创建。
- 初始标签：`TODO`、`Tip`、`Note`；新笔记默认使用 `Note`。
- 改动约 0.2 秒后自动保存，关闭面板时立即落盘；顶部状态显示 `已保存`、`保存中…` 或 `保存失败`。
- 数据保存在项目内，可随版本控制共享；没有云同步、搜索或富文本。
- 删除笔记和标签不可撤销。
- 放大查看只改变显示，不修改图片资源、块高度或笔记数据；覆盖层打开时，底层面板与导航不接收事件。

### 演示图片

![ProjectNotes 项目笔记](Documentation~/Images/ProjectNotes.png)

---

## 2. Shortcuts：快捷键速查

列出当前工程已绑定的全部快捷键，按上下文分类折叠分组，支持按快捷键或功能名称搜索、收藏置顶。工具只读，改键仍在 Unity 官方快捷键窗口完成。

**入口**：`ToolBoxHub` → `工具箱面板` → `快捷键速查`。

### 使用

1. 列表按官方 ID 前缀分组，标题格式为 `分类（条目数）`，如 `主菜单 · 文件（6）`、`主菜单 · 编辑（40）`；点击分组行折叠或展开，筛选后默认全部展开。
2. 功能名左侧的复选框用于收藏；被收藏的条目会额外出现在顶部的 `收藏` 分组中，原分类内同样保留。
3. 顶部搜索框配合右侧两个模式按钮：
   - `按快捷键`：查询按 `+`、空格或制表符切分，每个片段都必须与按键文本中的某个键名完全一致（大小写不敏感）。例如 `ctrl shift s` 可命中 `Ctrl+Shift+S`，而 `ctr` 不会命中。
   - `按功能名称`：对中文功能名与英文名做子串匹配，不区分大小写。
4. 点击 `功能`、`按键`、`官方 ID` 表头可在分组内排序，再次点击切换升序/降序；分组顺序与分组内默认顺序不受影响。
5. 改过键的条目在功能名右侧显示 `已自定义` 角标；`官方 ID` 列显示去掉 `Main Menu/` 前缀后的英文路径。
6. 点击 `打开官方快捷键窗口` 等价于执行 `Edit/Shortcuts...`，改键、解除绑定与切换 profile 都在该窗口完成。
7. 底部显示 `显示 X / Y 条`，用于确认筛选结果与当前总量。

### 配置与限制

- 数据来源为 `ShortcutManager.instance` 的 `GetAvailableShortcutIds()` 与 `GetShortcutBinding()`；未绑定按键的条目不会列出。
- 快照仅在内存中缓存，`shortcutBindingChanged` 或 `activeProfileChanged` 触发后自动重建，无磁盘缓存。
- 只读：不写回任何 binding，不修改当前 profile，也不提供导出。
- 中文功能名来自内置静态表；表外条目回退显示英文名。表中条目在当前 Unity 版本不存在时，底部会给出不可用数量警告。
- 收藏保存在 `EditorPrefs` 的 `ToolBoxHub.Shortcuts.Favorites` 键下，属于本机编辑器偏好而非工程资源，多个工程共用同一份收藏，也不随版本控制同步。
- 列表区域高度约 460 像素（最小 200 像素），条目较多时需要滚动。
- 常用上下文已内置中文分类（主菜单、场景视图、工具栏、动画、Timeline、地形、URP、版本控制等）；未收录的上下文按官方 ID 首段原样分组。

### 演示图片

![Shortcuts 快捷键速查](Documentation~/Images/Shortcuts.png)

---

## 3. FolderColor：文件夹染色

只改变 Project 窗口中文件夹图标的颜色，不改变文字、行背景或文件图标，也不添加角标。

**入口**：

- `ToolBoxHub` → `工具箱面板` → `文件夹染色` → `打开染色面板`。
- Project 窗口右键文件夹 → `Assets/FolderColor/递归染色`。
- Project 窗口右键文件夹 → `Assets/FolderColor/仅染色选中文件夹`。
- Project 窗口右键文件夹 → `Assets/FolderColor/递归清除染色`。
- Project 窗口右键文件夹 → `Assets/FolderColor/仅清除选中文件夹`。

### 使用

1. 在 Project 窗口选中目标文件夹。
2. 右键选择 `Assets/FolderColor/递归染色` 或 `Assets/FolderColor/仅染色选中文件夹`，打开固定大小的 `文件夹染色` 弹窗，窗口内显示当前模式。
3. 点击 24 个预设色块之一，按当前模式给选中文件夹（及子文件夹）染色。
4. 选择 `Assets/FolderColor/递归清除染色` 可清除选中文件夹及其子文件夹的染色；`仅清除选中文件夹` 只清除选中项自身。

### 配置与限制

- 数据文件：`Assets/Editor/ToolBoxHub/FolderColor/FolderColorData.asset`，记录文件夹 GUID 和 `#RRGGBB` 颜色。
- 多选时只处理文件夹，文件会被忽略。
- 面板打开后再次改变 Project 选择，色块会按点击时的选择生效。
- 删除文件夹不会自动清理失效的 GUID 记录。
- 列表视图中展开的文件夹会尝试替换为 `FolderOpened Icon`；该步骤依赖 Unity 内部字段反射，失败时回退普通图标。

### 演示图片

![FolderColor 文件夹染色](Documentation~/Images/FolderColor.png)

---

## 4. AssetRenamer：资源重命名

对 Project 中选中的资产按前缀、后缀、查找替换、序号与大小写规则批量重命名，执行前可预览结果和冲突。

**入口**：`ToolBoxHub` → `工具箱面板` → `资源重命名`。

### 使用

1. 在 Project 窗口选中目标资产，支持多选。
2. 填写 `前缀`、`后缀`、`查找`、`替换为`，按需勾选 `启用序号` 并设置起始序号，再从 `大小写` 下拉中选择 `None`、`Upper` 或 `Lower`。
3. 点击 `预览` 生成列表，每行格式为 `旧名 → 新名`；本次预览中目标名重复的条目会标记 `[冲突]`。
4. 点击 `执行重命名` 应用规则，冲突项会被跳过；执行后自动刷新预览。

### 配置与限制

- 数据文件：`Assets/Editor/ToolBoxHub/AssetRenamer/SO_AssetRenamerConfig.asset`，规则修改即时保存。
- 规则应用顺序：`查找替换` → `序号`（4 位补零）→ `前缀` → `后缀` → `大小写`。
- 冲突只在本次预览的新名称之间判定，不与工程中已有文件比对；重命名失败时以 Unity 的返回值和 Console 提示为准。
- 资产走 `AssetDatabase.RenameAsset`；无资产路径的对象仅修改 `Object.name`。
- 重命名不改变 GUID，代码引用不会失效，但按路径读取资源的代码需自行核对。

### 演示图片

![AssetRenamer 资源重命名](Documentation~/Images/AssetRenamer.png)

---

## 5. DependencyGraph：依赖分析

查看目标资产的正向依赖与反向引用；反向引用可下钻到预制体内部或当前打开场景中真正持有资源的子物体，结果显示层级路径并可定位。

**入口**：`ToolBoxHub` → `工具箱面板` → `依赖分析`。

### 使用

1. 打开面板后默认以当前选中对象为分析目标；也可在 `目标资源` 字段中重新指定资源。
2. 点击 `分析` 或 `分析选中` 执行计算。
3. 左栏列出 `正向依赖`，右栏列出 `反向引用`，标题后显示条目数量。
4. 资产结果项点击后在 Project 中定位；子物体结果项显示层级路径（如 `C0_Ground/Quad`），点击会选中并定位该对象；悬停可查看来源资产路径。

### 配置与限制

- 正向依赖通过 `AssetDatabase.GetDependencies(path, true)` 获取，包含间接依赖；反向引用只统计直接引用资产。
- 反向引用先遍历 `AssetDatabase.FindAssets("")` 的全量资源并逐项比对；预制体命中后下钻内部组件，当前打开场景则无条件扫描组件引用，支持实例继承预制体材质。资源量大时分析耗时较长。
- 场景与预制体引用分别展示；未打开场景与运行时代码引用不在范围内。
- 仅对 AssetDatabase 中的资源有效；无有效资产路径的对象返回空结果。
- 每次点击都重新计算，结果不做缓存。
- 配置资产 `SO_DependencyGraphConfig.asset` 仅作占位，无用户可调参数。

### 演示图片

![DependencyGraph 依赖分析](Documentation~/Images/DependencyGraph.png)

---

## 6. PlayerPrefsEditor：本地参数编辑

在 Windows 编辑器中扫描当前工程对应的本地 PlayerPrefs，并支持查看、新增、修改和删除。

**入口**：`ToolBoxHub` → `工具箱面板` → `PlayerPrefs 编辑`。

### 使用

1. 列表以 TreeView 四列表格显示；列宽可拖拽，点击 `键名`、`类型` 或 `值` 表头可排序。
2. 键名列左侧的 `≡` 手柄可拖动调整显示顺序，顺序保存在 EditorPrefs 中，不改变 PlayerPrefs 数据。
3. 在新增区填写键名，选择 `int`、`float` 或 `string` 类型并输入值，然后点击 `新增`。
4. 行内修改值后点击 `应用` 才会写入并调用 `PlayerPrefs.Save()`；点击 `刷新` 会丢弃未应用草稿。
5. 点击 `删除` 需要二次确认。

### 配置与限制

- 仅 Windows 编辑器支持键名枚举和写入：通过 `HKCU\Software\Unity\UnityEditor\<公司名>\<产品名>` 读取键名。
- macOS、Linux、移动端和 WebGL 下会提示平台限制，操作区灰显。
- `unity.` 前缀的 Unity 内部键始终过滤。
- 现有键类型只读；换类型需要先删除再新增同名键。
- 类型按注册表存储格式推断：`REG_DWORD` 为 int，4 字节 `REG_BINARY` 为 float，其余为 string。
- 新增、修改和删除统一通过 `PlayerPrefs` API 完成，不直接写注册表。

### 演示图片

![PlayerPrefsEditor 本地参数编辑](Documentation~/Images/PlayerPrefsEditor.png)

---

## 7. AudioTrimmer：音频裁剪

对可读取采样数据的 `AudioClip` 做波形选区裁剪，并导出 16-bit PCM WAV 文件。

**入口**：`ToolBoxHub` → `工具箱面板` → `音频裁剪`。

### 使用

1. 把 Project 中的音频资源拖到资源字段或波形区域，也可以直接选择 `AudioClip`。
2. 在波形上拖拽两端黄色手柄设定裁剪范围，或使用毫秒级起止秒数数值框精确输入；两者实时同步。
3. 点击 `试听` 播放当前裁剪选区，可按需开启循环；再次点击或修改选区会停止试听。
4. 导出目录默认是源资源所在文件夹，可改成其他有效的 `Assets` 子目录；文件名固定为源资源名加 `_trimmed.wav`。
5. 点击 `导出 WAV`；目标文件已存在时会先确认覆盖，导出后自动刷新资源并在 Project 中定位。

### 限制

- 只接受 `AudioClip` 资源。
- 压缩或流式导入导致 `GetData` 失败时，需要先把 Load Type 改为 `Decompress On Load`。
- 导出保留原采样率与声道数，不提供淡入淡出、增益、批量或参数记忆。
- 源文件不会被修改。
- 试听通过反射调用 Unity 编辑器的 `AudioUtil` 预览接口；接口缺失时禁用试听，波形和导出仍可用。
- 升级 Unity 后需要复核 `AudioUtil` 相关反射适配。

### 演示图片

![AudioTrimmer 音频裁剪](Documentation~/Images/AudioTrimmer.png)

---

## 8. HierarchyIcons：层级图标

在 Hierarchy 窗口每一行的右侧绘制组件图标，支持自定义图标与常用组件预设。

**入口**：`ToolBoxHub` → `工具箱面板` → `层级图标`。

### 使用

1. 勾选 `启用层级图标` 打开全局开关。
2. 规则表每行包含启用开关、组件类型名、图标字段和删除按钮 `X`。
3. 类型名支持全名（如 `UnityEngine.Camera`）或短名（如 `Camera`）；图标留空时自动使用该组件的内置图标。
4. 点击 `应用常用预设` 追加 22 条常见组件规则；点击 `+ 添加规则` 新增自定义规则。
5. 改动即时保存并清除缓存，Hierarchy 中同步生效。

### 配置与限制

- 数据文件：`Assets/Editor/ToolBoxHub/HierarchyIcons/SO_HierarchyIconsConfig.asset`，首次创建时自动写入 22 条预设规则。
- 图标按每行 16×16 像素、间距 4 像素、右边距 20 像素依次绘制。
- 内置图标优先通过反射调用 Unity 内部 `GetIconForObject`，失败时依次回退 `ObjectContent`、`AssetPreview` 和 `ObjectContent(null)`。
- 层级变化会清空对象缓存；域重载后清空类型与图标缓存，并预热重绘最多 300 帧直到图标就绪。
- 依赖反射访问 Unity 内部 API，升级 Unity 后需要复核；无法解析类型或获取图标时会在 Console 输出警告。

### 演示图片

![HierarchyIcons 层级图标](Documentation~/Images/HierarchyIcons.png)

---

## 9. CodePreview：代码预览

把 `TextAsset`、`MonoScript`、`Shader` 和 `Shader Include` 资源的原生 Inspector 替换为只读代码块，显示行号和语法高亮。

**入口**：`ToolBoxHub` → `工具箱面板` → `代码预览`。选中目标资源后，Inspector 直接生效。

### 使用

- 选中 `.cs`、`.shader`、`.hlsl`、`.txt`、`.json` 等文本资源后，Inspector 显示带行号的代码区。
- 代码区支持纵向滚动和横向滚动，不自动换行，也不能在 Inspector 中编辑源码。
- 设置区分为 `Display Options` 和 `Colors`，修改后立即保存，并在 Inspector 下次重绘时生效。
- 点击 `恢复默认值配置` 可恢复显示选项和 9 类 token 颜色。

### 配置与限制

- 数据文件：`Assets/Editor/ToolBoxHub/CodePreview/SO_CodePreviewConfig.asset`。
- 默认显示行号和语法高亮，字号 `12`，预览高度 `650`，最大高亮行数 `5000`。
- 颜色分类：`Keyword`、`Type`、`Method`、`Field`、`String`、`Char`、`Comment`、`Number`、`Preprocessor`。
- 不按扩展名过滤，优先读取资源磁盘源文件，失败时回退 `TextAsset.text`。
- 高亮使用启发式规则，可能存在少量误判；超过最大高亮行数的内容仍会完整显示，但不再着色。
- 代码区使用虚拟化列表逐行渲染，大文件不会因 UI Toolkit 顶点上限变成空白。

### 演示图片

![CodePreview 代码预览](Documentation~/Images/CodePreview.png)

---

## 10. ComponentNav：组件导航

在 Inspector 顶部固定一条组件导航条，把当前对象的组件列成一排胶囊按钮，点击即可展开并跳转到对应组件，适合组件较多的角色、Prefab 与 UI 对象。

**入口**：`ToolBoxHub` → `工具箱面板` → `组件导航`。面板只提供开关，导航条会自动出现在 Inspector 顶部，无需保持面板打开。

### 使用

1. 勾选 `启用组件导航条`（默认开启）后，每个 Inspector 窗口顶部插入一行 `组件导航 (N)`，`N` 为当前对象可导航的组件数。
2. 每枚胶囊由展开箭头、组件图标与组件名组成；组件名经 `ObjectNames.NicifyVariableName` 处理，如 `MeshFilter` 显示为 `Mesh Filter`。
3. 组件处于收起状态时点击胶囊：展开该组件并把滚动位置定位到组件顶部；组件已展开时点击只收起，不改变滚动位置。
4. `启用搜索框`（默认开启）在标题右侧显示搜索框，按组件名子串过滤胶囊，不区分大小写；无匹配时显示 `没有匹配的组件`。
5. `显示 Transform 条目` 控制是否把 Transform 也列进导航条，默认关闭，以节省首行位置。
6. 行尾 `移除 Missing` 按导航条判定清除当前 Inspector 显示物体上的全部 Missing Script（含官方接口漏判的残留脚本）：多选逐个处理、不含子物体，可一次撤销，移除数量输出到 Console。
7. 行尾 `全部折叠`、`全部展开` 作用于当前 Inspector 中的全部组件。
8. 多选时导航条按 Inspector 当前展示的组件生成，并在底部提示 `多选 N 个物体：折叠/展开对全部生效`。
9. `Missing Script` 条目以橙色文字显示，图标回退为脚本图标，仍可点击定位。

### 配置与限制

- 数据文件：`Assets/Editor/ToolBoxHub/ComponentNav/SO_ComponentNavConfig.asset`，三个开关改动即时保存，并立刻刷新已注入的 Inspector。
- 仅对 Inspector 中目标为 GameObject 的组件生效；材质、Shader 等非组件 Inspector 不显示导航条。
- 实现通过反射访问 `UnityEditor.PropertyEditor`、`InspectorWindow`、`EditorElement`、`InspectorElement` 的内部成员（`tracker`、`m_ScrollView`、`m_EditorIndex`、`SetTrackerExpandedState`、`ExpandAllComponents`）；必需成员缺失时不显示导航条，并在 Console 输出一次警告。
- 导航条以 `IMGUIContainer` 插入 Inspector 的 UI Toolkit 根节点；插入失败时降级为 `Editor.finishedDefaultHeaderGUI` 绘制。
- 注入巡检每 0.5 秒执行一次，新打开的 Inspector 窗口会自动补齐，关闭窗口后清理记录。
- 展开后的滚动定位会连续重试 4 帧，以抵消折叠状态变化引起的 Inspector 重建与滚动位置回滚。
- 胶囊按可用宽度自动换行；面板过窄时组件名会被裁切，不显示省略号。
- 图标优先取 `EditorGUIUtility.GetIconForObject`，失败时回退 `ObjectContent` 与 `AssetPreview`；按组件类型缓存，域重载后清空。

### 演示图片

![ComponentNav 组件导航](Documentation~/Images/ComponentNav.png)

---

## 11. SceneLoader：场景切换

通过主工具栏下拉快速切换常用编辑器场景，场景列表在工具箱面板中维护。

**入口**：

- `ToolBoxHub` → `工具箱面板` → `场景切换`。
- 主工具栏中的 `SceneLoaderDropdown`。
- 下拉底部 `Configure Gallery...` 会打开工具箱面板并定位到场景切换页。

### 使用

1. 在工具箱面板的 `Display Name` 和 `Scene` 字段中维护场景条目。
2. 使用 `Add Scene Entry` 新增条目，使用 `X` 删除指定条目，使用 `Remove Last Entry` 删除末尾条目。
3. 在主工具栏下拉中点击场景；如果当前场景有未保存改动，会先询问是否保存。
4. 确认后以 `Single` 模式打开目标场景。

### 配置与限制

- 数据文件：`Assets/Editor/ToolBoxHub/SceneLoader/SO_SceneLoaderConfig.asset`。
- Play 模式或即将进入 Play 时，下拉按钮隐藏且切换逻辑拒绝执行。
- 场景引用丢失或路径为空时，条目显示为 `[Missing]` 且不可点击。
- 配置首次创建或旧配置升级时一次性补齐 Build Settings 中全部场景，迁移只执行一次，后续手动删除的条目不会在域重载后恢复。
- Build Settings 场景列表变化时立即同步；只把尚不存在的场景追加到列表末尾，不删除、不排序、不覆盖已有显示名。
- 工具栏按钮通过反射挂载到 Unity 内部 Toolbar；升级 Unity 后若按钮消失，需要检查适配。

### 演示图片

![SceneLoader 场景切换](Documentation~/Images/SceneLoader.png)

---

## 12. TransformEnhancer：Transform 增强

在 Transform Inspector 下方增加旋转/缩放随机、复位、复制和粘贴按钮，仅操作本地 TRS，支持多选和一次撤销。

**入口**：选中 GameObject 后，在 Transform Inspector 下方直接操作；工具箱面板中的 `Transform 增强` 页面仅显示说明。

### 使用

- `随机化 Rotation`：在当前本地欧拉角上，每个轴叠加 `-180°` 到 `180°` 的随机偏移。
- `随机化 Scale`：把当前本地缩放乘以 `0.5` 到 `1.5` 的随机系数。
- `Reset Transform`：把本地位置与旋转归零，缩放置为 `1`。
- `Copy Transform`：复制主目标的本地 TRS；未复制过时 `Paste Transform` 置灰。
- `Paste Transform`：把快照粘贴到当前选中的 GameObject。

### 限制

- 不提供位置随机化按钮。
- 剪贴板只保存会话内最近一次快照，不做持久化。
- 批量修改合并为一次 Undo，Prefab 实例改动会记录覆盖。
- 工具保留 Unity 内置 `TransformInspector` 绘制；加载失败时回退默认 Inspector。
- 实现依赖反射访问 Unity 内置 Inspector，升级 Unity 后需要复核。

### 演示图片

![TransformEnhancer Transform 增强](Documentation~/Images/TransformEnhancer.png)

---

## 13. TimeScale：时间缩放

在 Play 模式下通过滑块、预设按钮和一键恢复调整 `Time.timeScale`，退出 Play 时自动恢复为 1。

**入口**：`ToolBoxHub` → `工具箱面板` → `时间缩放`。

### 使用

1. 进入 Play 模式后面板可用；未进入 Play 时操作区灰显，并提示先进入 Play。
2. 拖动 `时间缩放` 滑块在 `0` 到 `10` 之间设置倍速，或点击预设按钮 `0x`、`0.25x`、`0.5x`、`1x`、`2x`、`4x`、`8x`、`10x`。
3. 点击 `恢复正常速度 (1x)` 一键恢复。
4. 退出 Play 时自动恢复为 `1`，避免下次调试残留慢动作。

### 配置与限制

- 直接写入 `Time.timeScale`，影响范围为整个游戏运行时，倍速被钳制在 `0` 到 `10`。
- `0x` 表示暂停，面板会在当前倍速为 0 时给出警告。
- 无持久化配置；非 Play 模式下设置倍速会被直接忽略。
- 预设按钮按面板宽度自动换行。

### 演示图片

![TimeScale 时间缩放](Documentation~/Images/TimeScale.png)

---

## 14. RuntimeTimer：运行时计时器

在 Play 模式下提供正计时与倒计时，上下并存、各自独立运行，每块各带一个大号时间显示与「开始 / 暂停 / 继续」主按钮加「重置」两按钮。

**入口**：`ToolBoxHub` → `工具箱面板` → `运行时计时器`。

### 使用

1. 正计时与倒计时各自独立启停、互不打断、互不清零；主按钮在未开始时显示 `开始`、运行中显示 `暂停`、暂停后显示 `继续`，倒计时归零结束后显示 `重置`，旁边固定有一个 `重置`。
2. 时间以 `MM:SS.mm` 显示（超过 1 小时为 `HH:MM:SS.mm`）；倒计时剩余时间小于总时长 5% 时文字变红，纯视觉预警，不写 Console 日志，正计时不触发。
3. `受游戏内时间缩放影响` 开关在编辑模式也可勾选，同时作用于两块计时器：不勾选按真实时间计时；勾选后改用 `Time.deltaTime`，`timeScale=0` 时随之暂停。
4. 其余计时与控制区仅 Play 模式可用，非 Play 时灰显并提示先进入 Play。
5. 倒计时时长支持预设按钮 `10s / 30s / 1m / 3m / 5m` 与自定义秒数输入，修改后只把倒计时剩余时间重置为新时长、不影响正计时；到 0 停在 `00:00.00` 并自动停止，主按钮变为 `重置`，点击后恢复为设定时长并显示 `开始`，再点击开始计时。
6. 关闭或切走面板后，计时在 Play 期间仍在后台持续，重开面板恢复显示；退出 Play 两块自动停止并清零；进入 Play 时同步配置时长。

### 配置与限制

- 数据文件：`Assets/Editor/ToolBoxHub/RuntimeTimer/SO_RuntimeTimerConfig.asset`，保存自定义秒数（默认 30）与 `受游戏内时间缩放影响` 开关，可随版本库共享。
- 自定义秒数下限钳制为 `0.01`、上限 `36000`；计时运行状态不持久化。
- 真实时间基准取 `EditorApplication.timeSinceStartup` 帧间差值；差值非正或大于 1 秒时跳过该帧，避免编辑器卡顿造成计时跳变。
- 时间按 `double` 累加，避免长时漂移。

### 演示图片

![RuntimeTimer 运行时计时器](Documentation~/Images/RuntimeTimer.png)

---

## 兼容性说明

- `ComponentNav`、`FolderColor`、`SceneLoader`、`TransformEnhancer`、`HierarchyIcons` 和 `AudioTrimmer` 使用了 Unity 内部类型、字段或 `AudioUtil` 反射；Unity 主版本升级后应优先复核这些工具。
- `Shortcuts` 依赖 `UnityEditor.ShortcutManagement` 与内置中文名表；升级 Unity 后官方 ID 可能增删，底部不可用条目计数会随之变化，按官方 ID 维护 `ShortcutCatalog` 即可。
- `PlayerPrefsEditor` 的平台限制来自 Unity 本地 PlayerPrefs 存储位置，非编辑器工具本身的配置问题。
- 所有配置 `.asset` 在使用方工程 `Assets/Editor/ToolBoxHub/...` 自动生成，删除配置后再次打开工具通常会重新创建默认配置；包内不随附用户数据。
