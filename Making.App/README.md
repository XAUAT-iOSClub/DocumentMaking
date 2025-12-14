# Making.App

## 介绍

Making.App 是一个基于 Avalonia UI 框架开发的跨平台桌面应用，用于文档生成和管理。它提供了友好的用户界面，让用户能够轻松使用 Jerky 文档处理引擎的功能。

## 功能特性

- 跨平台支持（Windows、macOS、Linux）
- 直观的用户界面，易于操作
- 支持 Word 文档模板管理
- 可视化的书签替换配置
- 批量文档生成
- 文档预览功能
- 项目管理功能

## 技术栈

- **UI 框架**: Avalonia UI
- **状态管理**: ReactiveUI
- **架构模式**: MVVM (Model-View-ViewModel)
- **开发语言**: C#
- **构建工具**: .NET SDK

## 项目结构

```
Making.App/
├── Assets/               # 应用资源文件
│   └── avalonia-logo.ico
├── Services/             # 业务服务
│   └── PageNavigationService.cs
├── ViewModels/           # 视图模型
│   ├── PageModels/       # 页面视图模型
│   │   └── HomePageModel.cs
│   ├── MainWindowViewModel.cs
│   ├── PageViewBase.cs
│   └── ViewModelBase.cs
├── Views/                # 视图文件
│   ├── MainWindow.axaml      # 主窗口 XAML
│   └── MainWindow.axaml.cs   # 主窗口代码
├── App.axaml             # 应用配置
├── App.axaml.cs          # 应用入口代码
├── Program.cs            # 程序入口
├── ViewLocator.cs        # 视图定位器
├── Making.App.csproj     # 项目文件
└── app.manifest          # 应用清单
```

## 快速开始

### 系统要求

- .NET 6.0 或更高版本
- 支持 Avalonia UI 的操作系统

### 运行应用

#### 使用 .NET CLI

```bash
# 在解决方案根目录运行
dotnet run --project Making.App/Making.App.csproj

# 或在项目目录内运行
cd Making.App
dotnet run
```

#### 使用 IDE

- **Rider**: 打开解决方案，右键点击 Making.App 项目，选择 "Run"
- **Visual Studio**: 打开解决方案，设置 Making.App 为启动项目，点击 "Start Debugging" 或 "Start Without Debugging"

### 构建发布版本

```bash
# 构建发布版本
dotnet publish Making.App/Making.App.csproj -c Release -r <runtime-identifier>

# 示例：构建 Windows 发布版本
dotnet publish Making.App/Making.App.csproj -c Release -r win-x64

# 示例：构建 macOS 发布版本
dotnet publish Making.App/Making.App.csproj -c Release -r osx-x64

# 示例：构建 Linux 发布版本
dotnet publish Making.App/Making.App.csproj -c Release -r linux-x64
```

## 开发指南

### 开发环境搭建

1. 安装最新版本的 .NET SDK
2. 安装支持 Avalonia UI 的 IDE（推荐 Rider 或 Visual Studio with Avalonia 扩展）
3. 克隆项目仓库
4. 打开解决方案

### 项目架构

#### MVVM 模式

Making.App 采用 MVVM 架构模式：

- **Model**: 数据模型和业务逻辑
- **View**: UI 界面，使用 Avalonia XAML 编写
- **ViewModel**: 连接 Model 和 View，处理 UI 逻辑和状态管理

#### 页面导航

应用使用 `PageNavigationService` 进行页面导航，支持在不同功能页面之间切换。

### 添加新页面

1. 在 `ViewModels/PageModels/` 目录下创建新的页面视图模型
2. 在 `Views/` 目录下创建对应的 XAML 视图文件
3. 在 `PageNavigationService` 中注册新页面
4. 更新视图定位器（如果需要）

## 许可证

本项目采用 MIT 许可证，详情请查看根目录下的 LICENSE 文件。
