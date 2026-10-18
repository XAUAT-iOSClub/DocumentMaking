# Making.App

基于 Avalonia 11 的跨平台桌面端，用于选择 Word 模板、配置书签替换并调用 Jerky 引擎生成文档。

## 当前功能

- 苹果式极简界面：平坦表面、克制配色、极短文案，浅色/深色自适应
- 侧边栏页面导航（生成 / 概览），默认进入生成页
- 选择 `.docx` 模板文件后自动读取书签，并生成可编辑的 KV 表单
- 字段搜索、自定义字段添加/移除、已填写数量统计
- 从 JSON 文件批量导入 Key-Value，或把当前表单导出为 JSON
- 默认跳过空值字段，避免误清空模板书签
- `TrimNumber` 选项：忽略书签名称末尾的数字，并把 `ClubName2`、`ClubName3` 合并为 `ClubName`；切换后自动重新加载
- 处理状态与进度提示，结果直接写回模板文件

## 技术栈

- Avalonia 11 + ReactiveUI（MVVM）
- 原生窗口标题栏 + SukiUI 主题 + 自定义极简侧边栏
- Material.Icons.Avalonia
- Microsoft.Extensions.DependencyInjection
- System.Text.Json（KV JSON 导入/导出）

## 目录结构

```
Making.App/
├── Models/                 # 界面模型（BookmarkItem）
├── Pages/                  # 页面视图
│   ├── HomeView.axaml
│   └── DocumentProcessingView.axaml
├── Services/               # 导航、主题、页面索引、KV JSON 编解码
├── ViewModels/             # 页面与主窗口 ViewModel
├── Views/                  # 主窗口
├── App.axaml(.cs)          # 应用入口与 DI 配置
├── Program.cs
└── ViewLocator.cs          # ViewModel → View 映射
```

## 运行

```bash
# 在解决方案根目录
dotnet run --project Making.App/Making.App.csproj
```

或在 IDE 中把 `Making.App` 设为启动项目后运行。

## 页面与导航

- `App.axaml.cs` 在 DI 中注册页面列表，并把列表注入 `PageNavigationService`
- `MainWindow.axaml` 使用自定义侧边栏导航按钮，绑定页面集合与当前激活状态
- 选中菜单项会更新 `ActivePage`，`ViewLocator` 根据页面 ViewModel 创建对应视图
- 生成页通过 `FileSelector`、`JsonFileSelector`、`JsonFileSaver` 委托打开文件和保存对话框，避免 ViewModel 直接依赖 Avalonia 控件

## KV 表单

生成页读取模板书签后，会按 `TrimNumber` 规则生成字段列表。每行是一个 Key-Value：

- Key 来自 Word 书签，模板字段不可改名，但可以移除后重新加载恢复；
- Value 直接编辑，支持多行文本；
- 搜索框按字段名过滤；
- 「导入 JSON」会把同名 Key 的值写入表单，未知 Key 会作为自定义字段追加；
- 「导出 JSON」会把当前表单完整导出，方便复用；
- 未填写的字段默认不参与替换，关闭「跳过空值」后可用于清空书签内容。

JSON 顶层必须是对象，值支持字符串、数字、布尔值和 `null`，格式与 Web API 的 `data` 字段一致。

## 界面风格

整体采用 macOS / iOS 设置页式的极简方向：

- 保留原生窗口标题栏与红黄绿窗口按钮；
- 使用 `F2F2F7` / `1C1C1E` 的系统浅色、深色背景，内容放在单层圆角分组卡片中；
- 侧边栏使用中性灰选中态，强调蓝只用于图标、开关和主按钮；
- 文档设置合并为“文档”分组，字段列表使用 Apple 设置页式行布局；
- 界面只保留必要文字，图标按钮通过 Tooltip 补充说明；
- 所有颜色集中在 `App.axaml` 的主题字典中，可统一调整。

预览：[深色](../docs/design-preview-dark.png) / [浅色](../docs/design-preview-light.png)

## 测试

```bash
dotnet test Making.App.Tests/Making.App.Tests.csproj
```

测试覆盖 JSON 编解码、模板字段加载、JSON 导入合并、字段搜索、自定义字段和完整处理流程。

## 发布

```bash
dotnet publish Making.App/Making.App.csproj -c Release -r osx-arm64
```

运行时标识可按平台替换为 `win-x64`、`linux-x64` 等。

## 许可证

MIT，详见根目录 [LICENSE](../LICENSE)。
