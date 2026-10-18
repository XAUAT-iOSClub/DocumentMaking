# Making.App

基于 Avalonia 11 的跨平台桌面端，用于选择 Word 模板、配置书签替换并调用 Jerky 引擎生成文档。

## 当前功能

- 侧边栏页面导航（首页 / 文档处理）
- 选择 `.docx` 模板文件后自动读取其中的书签
- 添加、更新、删除书签替换项，列表实时刷新
- `TrimNumber` 选项：忽略书签名称末尾的数字，并把 `ClubName2`、`ClubName3` 合并为 `ClubName`
- 处理状态与进度提示，结果直接写回模板文件

## 技术栈

- Avalonia 11 + ReactiveUI（MVVM）
- SukiUI 主题与控件
- Material.Icons.Avalonia
- Microsoft.Extensions.DependencyInjection

## 目录结构

```
Making.App/
├── Models/                 # 界面模型（BookmarkItem）
├── Pages/                  # 页面视图
│   ├── HomeView.axaml
│   └── DocumentProcessingView.axaml
├── Services/               # 导航、主题、页面索引服务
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
- `MainWindow.axaml` 的 `SukiSideMenu` 直接绑定页面集合与 `ActivePage`
- 选中菜单项会更新 `ActivePage`，`ViewLocator` 根据页面 ViewModel 创建对应视图
- 文档处理页通过 `FileSelector` 委托打开文件选择器，避免 ViewModel 直接依赖 Avalonia 控件

## 发布

```bash
dotnet publish Making.App/Making.App.csproj -c Release -r osx-arm64
```

运行时标识可按平台替换为 `win-x64`、`linux-x64` 等。

## 许可证

MIT，详见根目录 [LICENSE](../LICENSE)。
