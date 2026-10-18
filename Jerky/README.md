# Jerky 文档处理引擎

## 介绍

Jerky 是 DocumentMaking 的核心库，用于替换 Word（`.docx`）模板中的书签内容，适合生成报告、合同、证书等文档。

## 功能特性

- 按书签名称替换文本，支持一次处理多个书签
- 支持跨段落书签：只移除书签范围内的 run，保留段落、表格等内容控件结构
- 新内容继承书签内第一个 run 的字符格式（加粗、字号、颜色等）
- `TrimNumber`：忽略书签名称末尾的数字，让 `Item1`、`Item2` 匹配同一个键
- 异步 API，结果直接写回原文件

## 环境要求

- .NET 10 SDK 或更高版本

## 引用方式

项目尚未发布到 NuGet，推荐通过项目引用使用：

```xml
<ItemGroup>
  <ProjectReference Include="..\Jerky\Jerky.csproj" />
</ItemGroup>
```

## 基本使用

```csharp
using Jerky.Core;

var engine = new JerkyEngine("path/to/template.docx");

var replacements = new Dictionary<string, object>
{
    ["CompanyName"] = "西建大",
    ["UserName"] = "米粉",
    ["Date"] = "2025-12-15"
};

var replacedCount = await engine.ReplaceBookmarksAsync(replacements);
Console.WriteLine($"成功替换了 {replacedCount} 个书签");
```

## 高级用法

### 处理带数字后缀的书签

```csharp
var engine = new JerkyEngine("path/to/template.docx")
{
    TrimNumber = true
};

// 会替换 Item、Item1、Item2 …… 中所有去掉末尾数字后等于 Item 的书签
await engine.ReplaceBookmarksAsync(new Dictionary<string, object>
{
    ["Item"] = "产品名称"
});
```

### 换行

替换值中的 `\n`、`\r\n` 会转换为 Word 的换行符（`w:br`）。

## API

### `JerkyEngine(string path)`

- `path`：Word 模板文件路径；路径会转换为绝对路径

### `bool TrimNumber { get; set; }`

是否忽略书签名称末尾的数字，默认 `false`。

### `Task<int> ReplaceBookmarksAsync(IDictionary<string, object> bookmarkReplacements)`

- `bookmarkReplacements`：书签名称 → 替换值
- 返回成功替换的书签数量
- 文件不存在时抛出 `FileNotFoundException`

### `Task<IReadOnlyList<string>> GetBookmarkNamesAsync()`

读取模板中的书签名称，自动过滤 Word 内部的 `_GoBack`，用于在界面中自动列出模板字段。

## 项目结构

```
Jerky/
├── Core/
│   └── JerkyEngine.cs      # 书签替换核心逻辑
├── Extension/
│   └── StringExtensions.cs # RemoveTrailingDigits
├── Helper/
│   ├── XMLHelper.cs        # XML 读写
│   └── ZipHelper.cs        # OPC / 包部件读写
├── doc/                    # Doxygen 文档
├── GlobalUsings.cs
└── Jerky.csproj
```

## 构建与测试

```bash
dotnet build Jerky/Jerky.csproj
dotnet test Jerky.Test/Jerky.Test.csproj
```

## 许可证

MIT，详见根目录 [LICENSE](../LICENSE)。
