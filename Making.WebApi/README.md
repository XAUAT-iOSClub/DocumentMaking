# Making.WebApi

基于 ASP.NET Core（.NET 10）的 Word 文档生成 Web API。它复用 `Jerky` 引擎，把 `.docx` 模板中的书签替换为 JSON 数据，并直接返回生成后的完整 Word 文档。

## 功能

- 上传 `.docx` 模板和 JSON 数据，下载生成后的 `.docx`
- `trimNumber`：忽略书签末尾数字，例如用 `ClubName` 一次填充 `ClubName`、`ClubName2`
- `strict`：严格校验模板字段是否都有数据，缺字段时返回 422 和字段列表
- 读取模板中的原始书签和逻辑字段，便于客户端动态生成表单
- 临时文件按请求隔离并自动清理；限制模板和 JSON 大小
- 业务错误统一返回 RFC 7807 `ProblemDetails`

## 技术栈

- ASP.NET Core（.NET 10）
- Microsoft.AspNetCore.OpenApi
- `Jerky` 书签替换引擎
- Docker

## 运行

```bash
# 在解决方案根目录
dotnet run --project Making.WebApi/Making.WebApi.csproj
```

默认开发地址为 `http://localhost:5265`（见 `Properties/launchSettings.json`）。
开发环境下 OpenAPI 文档位于 `/openapi/v1.json`。

## 接口

### `POST /api/documents/interpolate`

用 JSON 数据填充模板书签，返回 `application/vnd.openxmlformats-officedocument.wordprocessingml.document` 文件流。

请求使用 `multipart/form-data`：

| 字段 | 类型 | 必填 | 说明 |
| --- | --- | --- | --- |
| `file` | 文件 | 是 | `.docx` 模板 |
| `data` | 字符串 | 二选一 | JSON 对象字符串。字段名对应书签名 |
| `dataFile` | 文件 | 二选一 | JSON 文件（UTF-8）。`data` 与 `dataFile` 只能提供一个 |
| `trimNumber` | 布尔 | 否 | 是否忽略书签末尾数字，默认 `true` |
| `strict` | 布尔 | 否 | 为 `true` 时，模板字段缺少数据返回 422；默认 `false`，未提供的书签保持原样 |

`data` 也可以直接以文件形式上传（例如 `curl -F "data=@values.json"`），服务会自动按 `dataFile` 处理。

#### 示例：使用 JSON 字符串

```bash
curl -X POST http://localhost:5265/api/documents/interpolate \
  -F "file=@doc-test/2024百团大战社团策划书-通用模板.docx" \
  -F 'data={"SchoolName":"西安建筑科技大学","ClubName":"西建大开源硬件社"}' \
  -F "trimNumber=true" \
  -o "生成结果.docx"
```

#### 示例：使用完整示例数据

```bash
curl -X POST http://localhost:5265/api/documents/interpolate \
  -F "file=@doc-test/2024百团大战社团策划书-通用模板.docx" \
  -F "data=@doc-test/sample_values.json" \
  -F "trimNumber=true" \
  -F "strict=true" \
  -o "doc-test/2024百团大战社团策划书-API生成.docx"
```

成功响应（`200 OK`）的文件名形如 `2024百团大战社团策划书-通用模板-已生成.docx`，并带有以下统计响应头：

| 响应头 | 说明 |
| --- | --- |
| `X-Bookmark-Count` | 模板中的原始书签数量（去重后的书签名） |
| `X-Field-Count` | 按 `trimNumber` 合并后的逻辑字段数 |
| `X-Replaced-Count` | 实际替换的书签实例数 |
| `X-Missing-Field-Count` | 没有提供值的逻辑字段数 |

#### 示例：读取模板字段

```bash
curl -X POST http://localhost:5265/api/documents/bookmarks \
  -F "file=@doc-test/2024百团大战社团策划书-通用模板.docx" \
  -F "trimNumber=true"
```

响应：

```json
{
  "trimNumber": true,
  "bookmarkCount": 64,
  "fieldCount": 54,
  "bookmarks": ["SchoolName", "Organizer", "EventName2", "..."],
  "fields": ["SchoolName", "Organizer", "EventName", "..."]
}
```

### JSON 数据规则

- 顶层必须是 JSON 对象，属性名与 Word 书签名称一致。
- 值支持字符串、数字、布尔值和 `null`。数字会保留 JSON 中的原始写法；`null` 会把书签内容清空。
- 不支持嵌套对象或数组。需要结构化数据时，请先在客户端展开成字段。
- `trimNumber=true` 时使用基础字段名，例如 `ClubName`；不需要分别提供 `ClubName`、`ClubName2`。
- 重复属性名会返回 400，避免静默覆盖。

### 错误响应

业务错误统一返回 `application/problem+json`，并包含稳定的 `code` 扩展字段：

| 状态码 | `code` | 说明 |
| --- | --- | --- |
| 400 | `document.invalid_data` | JSON 为空、语法错误、不是对象、值类型不支持或字段重复 |
| 400 | `document.invalid_template` | 文件不是有效的 `.docx`，或缺少必要的 OPC 部件 |
| 413 | `document.too_large` | 模板或 JSON 超过大小限制 |
| 415 | `document.unsupported_type` | 文件不是 `.docx`（例如上传了 `.doc`） |
| 422 | `document.missing_values` | 严格模式下存在缺少数据的字段，`extensions.missingFields` 会列出字段名 |

示例：

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "缺少插值字段",
  "status": 422,
  "detail": "以下字段缺少插值数据：ClubName、SchoolName",
  "code": "document.missing_values",
  "missingFields": ["ClubName", "SchoolName"]
}
```

## 配置

`appsettings.json` 中的 `WordInterpolation` 节：

```json
{
  "WordInterpolation": {
    "MaxTemplateSizeBytes": 26214400,
    "MaxJsonLength": 1048576
  }
}
```

| 配置项 | 默认值 | 说明 |
| --- | --- | --- |
| `MaxTemplateSizeBytes` | 25 MiB | 单个模板文件大小上限 |
| `MaxJsonLength` | 1 MiB | JSON 字符串/文件长度上限 |

请求体（Kestrel）和 multipart 表单上限均为 32 MiB，足以覆盖默认的文件与 JSON 限制。

## 限制

- 只处理主文档 `word/document.xml`，页眉、页脚中的书签不会替换（与 `Jerky` 引擎一致）。
- 仅支持 `.docx`，不支持旧版 `.doc`。
- 生成结果为内存中的完整 `.docx` 文件；服务不持久化上传或生成的文件。
- 不负责更新 Word 目录页码、域代码等需要 Word 重新计算的内容。

## Docker

```bash
docker build -t making-webapi -f Making.WebApi/Dockerfile .
docker run --rm -p 8080:8080 making-webapi
```

`compose.yaml` 已配置构建信息和 `8080:8080` 端口映射：

```bash
docker compose up --build
```

## 测试

集成测试使用真实模板和示例数据，覆盖成功生成、JSON 文件上传、严格模式、错误数据、非法模板和书签读取：

```bash
dotnet test Making.WebApi.Tests/Making.WebApi.Tests.csproj
```

## 许可证

MIT，详见根目录 [LICENSE](../LICENSE)。
