# ToolBoxHub

零第三方依赖的 Unity Editor 工具箱，提供项目笔记、文件夹染色、资源重命名、依赖分析、PlayerPrefs 编辑、音频裁剪、层级图标、代码预览、场景切换、Transform 增强与时间缩放等工具。

## 安装

在 Package Manager 中选择 `Install package from git URL`，输入：

```text
https://github.com/mzyqzmd/ToolBoxHub.git#main
```

也可写入 `Packages/manifest.json`：

```json
"com.mzyqzmd.editor": "https://github.com/mzyqzmd/ToolBoxHub.git#main"
```

`main` 分支始终保持可安装状态，开发中的改动放在 `Development` 分支。需要钉住某个已发布版本时，把 `#main` 换成对应标签，例如 `#v1.0.1`。

### 更新到最新 main

Unity 通过 `packages-lock.json` 锁定 git 依赖的具体提交，因此 `main` 前进后不会静默升级。在 Package Manager 中选中本包并点击 `Update`，即可拉取 `main` 的最新提交；若未显示该按钮，可先点击 Package Manager 左下角的刷新按钮。

部分旧版本 Unity 对 git 包不提供 `Update` 按钮，此时可在 Package Manager 中移除本包后重新用上面的 URL 添加，或删除 `packages-lock.json` 中 `com.mzyqzmd.editor` 的条目后让 Unity 重新解析。

## 环境与入口

- 在 Unity `2022.3.62f3c1` 下开发验证；建议使用 Unity 2021.3 LTS 及以上版本。
- 脚本位于 UPM 包的 `Editor/`，通过 `includePlatforms: ["Editor"]` 的 asmdef 限定为 Editor-only，不进入 Player 构建。
- 统一入口：`ToolBoxHub` → `工具箱面板`。
- 面板左侧按通用、Project 资产管理、编辑器视图增强、场景工作流、运行时调试分组；右侧显示当前工具。
- 部分工具提供独立入口：文件夹染色支持 Project 右键菜单，场景切换支持主工具栏下拉。

## 工具一览

| 工具 | 解决问题 | 主要入口 |
| --- | --- | --- |
| ProjectNotes | 在项目内管理待办、提醒和开发笔记 | 工具箱面板 → 项目笔记 |
| FolderColor | 给 Project 文件夹图标染色 | 工具箱面板 / Project 右键菜单 |
| AssetRenamer | 按规则批量重命名资产 | 工具箱面板 → 资源重命名 |
| DependencyGraph | 查看资产的正向依赖与反向引用 | 工具箱面板 → 依赖分析 |
| PlayerPrefsEditor | 查看和编辑本地 PlayerPrefs | 工具箱面板 → PlayerPrefs 编辑 |
| AudioTrimmer | 裁剪音频并导出 WAV | 工具箱面板 → 音频裁剪 |
| HierarchyIcons | 在 Hierarchy 每行显示组件图标 | 工具箱面板 → 层级图标 |
| CodePreview | 以只读代码视图查看文本资源 | 工具箱面板 / 资源 Inspector |
| SceneLoader | 快速切换常用编辑场景 | 工具箱面板 / 主工具栏下拉 |
| TransformEnhancer | 随机、复位、复制和粘贴 Transform | Transform Inspector |
| TimeScale | Play 模式下调整游戏运行时倍速 | 工具箱面板 → 时间缩放 |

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

### 配置与限制

- 数据文件：`Assets/Editor/ToolBoxHub/ProjectNotes/SO_ProjectNotesData.asset`，缺少时会自动创建。
- 初始标签：`TODO`、`Tip`、`Note`；新笔记默认使用 `Note`。
- 改动约 0.2 秒后自动保存，关闭面板时立即落盘；顶部状态显示 `已保存`、`保存中…` 或 `保存失败`。
- 数据保存在项目内，可随版本控制共享；没有云同步、搜索或富文本。
- 删除笔记和标签不可撤销。

### 演示图片

![ProjectNotes 项目笔记](Documentation~/Images/ProjectNotes.png)

---

## 2. FolderColor：文件夹染色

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

## 3. AssetRenamer：资源重命名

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

## 4. DependencyGraph：依赖分析

查看目标资产的正向依赖与反向引用，点击结果项可在 Project 中定位。

**入口**：`ToolBoxHub` → `工具箱面板` → `依赖分析`。

### 使用

1. 打开面板后默认以当前选中对象为分析目标；也可在 `目标资源` 字段中重新指定资源。
2. 点击 `分析` 或 `分析选中` 执行计算。
3. 左栏列出 `正向依赖`，右栏列出 `反向引用`，标题后显示条目数量。
4. 点击任一结果项，会在 Project 窗口中定位并高亮该资源。

### 配置与限制

- 正向依赖通过 `AssetDatabase.GetDependencies(path, true)` 获取，包含间接依赖；反向引用只统计直接引用。
- 反向引用由遍历 `AssetDatabase.FindAssets("")` 的全量资源并逐项比对得出，资源量大时分析耗时较长。
- 仅对 AssetDatabase 中的资源有效；无有效资产路径的对象返回空结果。
- 每次点击都重新计算，结果不做缓存。
- 配置资产 `SO_DependencyGraphConfig.asset` 仅作占位，无用户可调参数。

### 演示图片

![DependencyGraph 依赖分析](Documentation~/Images/DependencyGraph.png)

---

## 5. PlayerPrefsEditor：本地参数编辑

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

## 6. AudioTrimmer：音频裁剪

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

## 7. HierarchyIcons：层级图标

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

## 8. CodePreview：代码预览

把 `TextAsset`、`MonoScript` 和 `Shader` 资源的原生 Inspector 替换为只读代码块，显示行号和语法高亮。

**入口**：`ToolBoxHub` → `工具箱面板` → `代码预览`。选中目标资源后，Inspector 直接生效。

### 使用

- 选中 `.cs`、`.shader`、`.txt`、`.json` 等文本资源后，Inspector 显示带行号的代码区。
- 代码区支持滚动和横向滚动，不自动换行，也不能在 Inspector 中编辑源码。
- 设置区分为 `Display Options` 和 `Colors`，修改后立即保存，并在 Inspector 下次重绘时生效。
- 点击 `恢复默认值配置` 可恢复显示选项和 9 类 token 颜色。

### 配置与限制

- 数据文件：`Assets/Editor/ToolBoxHub/CodePreview/SO_CodePreviewConfig.asset`。
- 默认显示行号和语法高亮，字号 `12`，预览高度 `650`，最大高亮行数 `5000`。
- 颜色分类：`Keyword`、`Type`、`Method`、`Field`、`String`、`Char`、`Comment`、`Number`、`Preprocessor`。
- 不按扩展名过滤，任何 `TextAsset` 都会显示代码预览。
- 高亮使用启发式规则，可能存在少量误判；超过最大高亮行数的内容仍会完整显示，但不再着色。

### 演示图片

![CodePreview 代码预览](Documentation~/Images/CodePreview.png)

---

## 9. SceneLoader：场景切换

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

## 10. TransformEnhancer：Transform 增强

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

## 11. TimeScale：时间缩放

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

## 兼容性说明

- `FolderColor`、`SceneLoader`、`TransformEnhancer`、`HierarchyIcons` 和 `AudioTrimmer` 使用了 Unity 内部类型、字段或 `AudioUtil` 反射；Unity 主版本升级后应优先复核这些工具。
- `PlayerPrefsEditor` 的平台限制来自 Unity 本地 PlayerPrefs 存储位置，非编辑器工具本身的配置问题。
- 所有配置 `.asset` 在使用方工程 `Assets/Editor/ToolBoxHub/...` 自动生成，删除配置后再次打开工具通常会重新创建默认配置；包内不随附用户数据。
