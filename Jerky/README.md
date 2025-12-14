# Jerky 文档处理引擎

## 介绍

Jerky 是一个强大的文档处理引擎，专注于 Word 文档中的书签替换功能。它允许开发者轻松地将动态内容插入到 Word 模板中，适用于生成报告、合同、证书等各种文档。

## 功能特性

- 支持 Word 文档 (.docx) 的书签替换
- 异步 API 设计，提高性能
- 支持批量替换多个书签
- 智能处理同名书签（通过 TrimNumber 属性）
- 简单易用的 API 接口

## 技术栈

- .NET 平台
- 使用 OpenXML 格式处理 Word 文档
- 异步编程模型

## 快速开始

### 安装

通过 NuGet 安装 Jerky 包：

```bash
dotnet add package Jerky
```

### 基本使用

```csharp
using Jerky.Core;
using System.Collections.Generic;

// 创建 JerkyEngine 实例
var engine = new JerkyEngine("path/to/your/template.docx");

// 准备书签字典
var bookmarkReplacements = new Dictionary<string, object>
{
    ["CompanyName"] = "西建大",
    ["UserName"] = "米粉",
    ["Date"] = "2025-12-15"
};

// 执行书签替换
var replacedCount = await engine.ReplaceBookmarksAsync(bookmarkReplacements);

Console.WriteLine($"成功替换了 {replacedCount} 个书签");
```

### 高级使用

#### 处理同名书签

当模板中存在多个相同名称的书签时，可以使用 TrimNumber 属性：

```csharp
var engine = new JerkyEngine("path/to/template.docx");
engine.TrimNumber = true; // 启用去除数字后缀

var replacements = new Dictionary<string, object>
{
    ["Item"] = "产品名称" // 会替换所有 Item1, Item2, Item3 等书签
};

await engine.ReplaceBookmarksAsync(replacements);
```

## 项目结构

```
Jerky/
├── Core/             # 核心引擎实现
│   └── JerkyEngine.cs
├── Extension/        # 扩展方法
│   └── StringExtensions.cs
├── Helper/           # 辅助类
│   ├── XMLHelper.cs  # XML 处理工具
│   └── ZipHelper.cs  # ZIP 压缩处理工具
├── doc/              # 文档
│   ├── doxygen/      # Doxygen 配置
│   └── html/         # 生成的 HTML 文档
└── Jerky.csproj      # 项目文件
```

## 核心 API

### JerkyEngine 类

#### 构造函数

```csharp
public JerkyEngine(string path)
```
- `path`: Word 模板文件的路径

#### 属性

```csharp
public bool TrimNumber { get; set; }
```
- 设置为 `true` 时，替换书签时会忽略数字后缀

#### 方法

```csharp
public async Task<int> ReplaceBookmarksAsync(IDictionary<string, object> bookmarkReplacements)
```
- `bookmarkReplacements`: 包含书签名称和替换值的字典
- 返回值：成功替换的书签数量

## 开发指南

### 构建项目

```bash
dotnet build Jerky.csproj
```

### 生成文档

项目使用 Doxygen 生成文档：

```bash
cd doc/doxygen
doxygen Doxyfile
```

生成的文档将输出到 `doc/html/` 目录。

## 测试

测试项目位于 `Jerky.Test/` 目录，运行测试：

```bash
dotnet test Jerky.Test/Jerky.Test.csproj
```

## 许可证

本项目采用 MIT 许可证，详情请查看根目录下的 LICENSE 文件。

## 贡献

欢迎提交 Issue 和 Pull Request！
