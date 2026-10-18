# 文档生成平台（DocumentMaking）

iOS Club 的 Word 模板文档生成工具。通过将 `.docx` 模板中的书签替换为指定内容，快速生成证书、合同、通知等文档。

## 功能

- 按书签名称替换 Word 模板内容，支持一次替换多个书签
- 支持跨段落书签，替换时保留段落、表格等文档结构，并继承原文字的字符格式
- `TrimNumber` 选项：`Item1`、`Item2` 等书签可统一匹配 `Item`
- Avalonia 跨平台桌面端：侧边栏页面导航、书签列表管理、处理状态提示
- Jerky 核心引擎可独立引用，方便集成到其他 .NET 项目

## 项目结构

| 项目 | 说明 |
| --- | --- |
| `Jerky/` | 核心引擎，负责解析 `.docx` 并替换书签 |
| `Jerky.Test/` | NUnit 单元测试 |
| `Making.App/` | Avalonia 11 + ReactiveUI + SukiUI 桌面应用 |
| `Making.WebApi/` | ASP.NET Core Web API（目前为模板/示例） |
| `.trae/documents/` | 页面导航、主题与索引服务的设计记录 |

## 环境要求

- .NET SDK 10.0 或更高版本
- 桌面端需要 Windows、macOS 或 Linux 图形环境
- 构建时需要能够访问 NuGet 源

## 快速开始

```bash
# 还原依赖并构建
dotnet restore
dotnet build

# 运行测试
dotnet test Jerky.Test/Jerky.Test.csproj

# 启动桌面应用
dotnet run --project Making.App/Making.App.csproj
```

启动后从左侧菜单进入「文档处理」，选择 `.docx` 模板。应用会自动读取模板中的书签；默认开启 `TrimNumber`，会把 `ClubName2`、`ClubName3` 等重复字段合并成一个 `ClubName` 字段。填写替换值后点击「开始处理」，结果会直接写回所选文件。

## Web API

```bash
dotnet run --project Making.WebApi/Making.WebApi.csproj
```

开发环境下可访问 `GET /User` 与 OpenAPI 描述（`/openapi/v1.json`）。文档生成相关接口尚未实现。

## 核心用法

```csharp
using Jerky.Core;

var engine = new JerkyEngine("path/to/template.docx")
{
    TrimNumber = true
};

var replacements = new Dictionary<string, object>
{
    ["CompanyName"] = "西建大",
    ["UserName"] = "米粉"
};

var replacedCount = await engine.ReplaceBookmarksAsync(replacements);
Console.WriteLine($"共替换 {replacedCount} 处书签");
```

## 许可证

本项目采用 MIT 许可证，详情见 [LICENSE](LICENSE)。
