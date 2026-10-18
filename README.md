# 文档生成平台（DocumentMaking）

iOS Club 的 Word 模板文档生成工具。通过将 `.docx` 模板中的书签替换为指定内容，快速生成证书、合同、通知等文档。

## 功能

- 按书签名称替换 Word 模板内容，支持一次替换多个书签
- 支持跨段落书签，替换时保留段落、表格等文档结构，并继承原文字的字符格式
- `TrimNumber` 选项：`Item1`、`Item2` 等书签可统一匹配 `Item`
- Avalonia 跨平台桌面端：苹果式极简界面、动态 KV 表单、字段搜索、JSON 导入/导出、处理状态提示
- Web API：上传 `.docx` 模板和 JSON 数据，直接下载生成后的完整 Word 文档
- Jerky 核心引擎可独立引用，方便集成到其他 .NET 项目

## 项目结构

| 项目 | 说明 |
| --- | --- |
| `Jerky/` | 核心引擎，负责解析 `.docx` 并替换书签 |
| `Jerky.Test/` | NUnit 单元测试 |
| `Making.App/` | Avalonia 11 + ReactiveUI + SukiUI 桌面应用 |
| `Making.App.Tests/` | 桌面端 KV 表单、JSON 编解码与处理流程测试（NUnit） |
| `Making.WebApi/` | ASP.NET Core Web API，提供 Word 文档插值接口 |
| `Making.WebApi.Tests/` | Web API 集成测试（NUnit + WebApplicationFactory） |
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
dotnet test Making.App.Tests/Making.App.Tests.csproj
dotnet test Making.WebApi.Tests/Making.WebApi.Tests.csproj

# 启动桌面应用
dotnet run --project Making.App/Making.App.csproj
```

启动桌面应用后会直接进入「生成」页，选择 `.docx` 模板。应用会自动读取模板中的书签并生成 KV 表单；默认开启 `TrimNumber`，会把 `ClubName2`、`ClubName3` 等重复字段合并成一个 `ClubName` 字段。直接在表单中填写替换值，或导入 JSON 批量填充，点击「生成」后结果会写回所选文件。

## 桌面端 KV 表单

「生成」页会把模板书签转换成可编辑的 Key-Value 表单：

- 每个字段都可直接编辑，长文本支持多行输入；
- 输入关键字可快速过滤字段；
- 「导入 JSON」可批量填充表单，「导出 JSON」可把当前表单留作下次使用；
- 可以添加模板中不存在的自定义字段；
- 默认「跳过空值字段」，未填写的书签保持原样；关闭后，空值会清空对应书签；
- 切换 `TrimNumber` 会自动重新加载字段，并尽量保留已经填写的内容。

JSON 格式与 Web API 的 `data` 字段一致：

```json
{
  "ClubName": "西建大开源硬件社",
  "EventName": "百团大战"
}
```

## Web API

```bash
dotnet run --project Making.WebApi/Making.WebApi.csproj
```

开发环境下可访问 `GET /User` 与 OpenAPI 描述（`/openapi/v1.json`）。文档插值接口：

```bash
curl -X POST http://localhost:5265/api/documents/interpolate \
  -F "file=@doc-test/2024百团大战社团策划书-通用模板.docx" \
  -F "data=@doc-test/sample_values.json" \
  -F "trimNumber=true" \
  -F "strict=true" \
  -o "生成结果.docx"
```

接口会返回完整的 `.docx` 文件流，并附带 `X-Bookmark-Count`、`X-Field-Count`、`X-Replaced-Count` 等统计响应头。还可以用 `POST /api/documents/bookmarks` 读取模板书签。完整的字段、错误码和配置说明见 [Making.WebApi/README.md](Making.WebApi/README.md)。

> **注意**：JSON 字段名对应 Word 书签名称；默认 `trimNumber=true`，因此 `ClubName2` 这类重复书签只需提供基础字段名 `ClubName`。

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
