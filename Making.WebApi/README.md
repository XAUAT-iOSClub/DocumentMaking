# Making.WebApi

基于 ASP.NET Core 的文档生成 Web API 项目。

## 当前状态

项目目前是 API 骨架，仅包含一个示例接口：

- `GET /User` → 返回 `Hello World!`

文档模板上传、书签替换、批量生成等接口尚未实现，计划复用 `Jerky` 引擎完成。

## 技术栈

- ASP.NET Core（.NET 10）
- Microsoft.AspNetCore.OpenApi
- Docker

## 运行

```bash
# 在解决方案根目录
dotnet run --project Making.WebApi/Making.WebApi.csproj
```

默认开发地址见 `Properties/launchSettings.json`（HTTP: `http://localhost:5265`）。

开发环境下 OpenAPI 文档位于 `/openapi/v1.json`。

## Docker

```bash
docker build -t making-webapi -f Making.WebApi/Dockerfile .
docker run --rm -p 8080:8080 making-webapi
```

`compose.yaml` 已配置构建信息和 `8080:8080` 端口映射：

```bash
docker compose up --build
```

## 后续计划

- 上传/选择 `.docx` 模板
- 接收书签约字典并调用 `JerkyEngine.ReplaceBookmarksAsync`
- 返回生成后的文件或下载地址
- 补充接口测试与鉴权

## 许可证

MIT，详见根目录 [LICENSE](../LICENSE)。
