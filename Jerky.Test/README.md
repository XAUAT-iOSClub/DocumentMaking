# Jerky.Test

`Jerky` 核心引擎的 NUnit 测试项目。

## 测试范围

- 书签替换（普通、空书签、跨段落、多书签）
- `TrimNumber` 数字后缀匹配
- 替换后字符格式保留
- 异常处理（空字典、文件不存在）
- `XMLHelper`、`ZipHelper`、`StringExtensions` 工具方法

## 技术栈

- NUnit 4
- NUnit3TestAdapter
- coverlet.collector
- Microsoft.NET.Test.Sdk

## 运行

```bash
# 在解决方案根目录
dotnet test Jerky.Test/Jerky.Test.csproj
```

或在 Rider / Visual Studio 的测试资源管理器中运行。

## 测试文件

| 文件 | 说明 |
| --- | --- |
| `JerkyEngineTests.cs` | 端到端书签替换测试，测试夹具会动态生成最小 `.docx` 包 |
| `XMLHelperTests.cs` | XML 读写与查询 |
| `ZipHelperTests.cs` | OPC 包/部件读写 |
| `StringExtensionsTests.cs` | 移除末尾数字的扩展方法 |

## 许可证

MIT，详见根目录 [LICENSE](../LICENSE)。
