# Making.WebApi.Tests

`Making.WebApi` 的集成测试项目，使用 `Microsoft.AspNetCore.Mvc.Testing` 在进程内启动 Web API。

## 测试范围

- 使用真实模板和示例数据进行书签插值，校验返回的 `.docx` 内容与统计响应头
- JSON 字符串、JSON 文件以及以 `data` 文件形式上传的兼容路径
- `strict` 模式下的 422 与 `missingFields`
- `trimNumber` 开启/关闭时的书签读取
- 非法 JSON、嵌套 JSON 值、非法 `.docx`、非 `.docx` 扩展名等错误路径

测试模板和示例数据来自仓库的 `doc-test/` 目录，构建时复制到测试输出目录。

## 运行

```bash
# 在解决方案根目录
dotnet test Making.WebApi.Tests/Making.WebApi.Tests.csproj
```

## 技术栈

- NUnit 4
- NUnit3TestAdapter
- Microsoft.NET.Test.Sdk
- Microsoft.AspNetCore.Mvc.Testing

## 许可证

MIT，详见根目录 [LICENSE](../LICENSE)。
