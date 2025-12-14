# Making.WebApi

## 介绍

Making.WebApi 是一个基于 ASP.NET Core 构建的 Web API 服务，提供文档生成和管理的 RESTful API 接口。它允许客户端应用程序通过 HTTP 请求调用 Jerky 文档处理引擎的功能，实现远程文档生成。

## 功能特性

- RESTful API 设计
- 支持文档模板管理
- 提供书签替换 API
- 异步处理文档生成请求
- 支持批量文档生成
- 集成 OpenAPI/Swagger 文档
- 支持 Docker 部署
- 跨平台运行

## 技术栈

- **框架**: ASP.NET Core
- **API 文档**: OpenAPI/Swagger
- **容器化**: Docker
- **开发语言**: C#
- **构建工具**: .NET SDK

## 项目结构

```
Making.WebApi/
├── Controllers/          # API 控制器
│   └── UserController.cs # 用户相关 API
├── Properties/           # 项目属性
│   └── launchSettings.json
├── Dockerfile            # Docker 构建文件
├── Making.WebApi.csproj  # 项目文件
├── Program.cs            # 应用入口
├── appsettings.Development.json # 开发环境配置
└── appsettings.json      # 生产环境配置
```

## 快速开始

### 系统要求

- .NET 6.0 或更高版本
- Docker（可选，用于容器化部署）

### 运行 API

#### 使用 .NET CLI

```bash
# 在解决方案根目录运行
dotnet run --project Making.WebApi/Making.WebApi.csproj

# 或在项目目录内运行
cd Making.WebApi
dotnet run
```

#### 使用 Docker

```bash
# 构建 Docker 镜像
docker build -t making-webapi -f Making.WebApi/Dockerfile .

# 运行 Docker 容器
docker run -d -p 5000:80 -p 5001:443 making-webapi
```

### API 文档

API 运行后，可以通过以下地址访问 Swagger 文档：

- **开发环境**: https://localhost:{port}/swagger
- **生产环境**: https://{hostname}/swagger

## API 端点

### 用户相关 API

- `GET /api/User` - 获取用户列表
- `GET /api/User/{id}` - 获取单个用户详情
- `POST /api/User` - 创建新用户
- `PUT /api/User/{id}` - 更新用户信息
- `DELETE /api/User/{id}` - 删除用户

### 文档生成 API

（根据实际实现补充）

- `POST /api/Document/Generate` - 生成文档
- `GET /api/Document/Templates` - 获取模板列表
- `POST /api/Document/Template` - 上传模板

## 配置

### 应用配置

应用配置文件位于 `appsettings.json` 和 `appsettings.Development.json`，可以配置：

- 数据库连接字符串
- API 密钥
- 文档存储路径
- 日志配置

### 环境变量

可以通过环境变量覆盖配置：

```bash
# 设置环境变量
export ASPNETCORE_ENVIRONMENT=Development
export ConnectionStrings__DefaultConnection="your-connection-string"

# 运行应用
dotnet run
```

## 开发指南

### 开发环境搭建

1. 安装最新版本的 .NET SDK
2. 克隆项目仓库
3. 打开解决方案
4. 运行 `dotnet restore` 安装依赖
5. 运行应用进行开发测试

### 添加新 API

1. 在 `Controllers/` 目录下创建新的控制器类
2. 使用 `[ApiController]` 和 `[Route]` 属性标记控制器
3. 添加 HTTP 方法属性（`[HttpGet]`, `[HttpPost]` 等）
4. 实现 API 方法
5. 运行应用查看 Swagger 文档

### 测试 API

可以使用以下工具测试 API：

- **Swagger UI**: 内置的交互式 API 文档
- **Postman**: 功能强大的 API 测试工具
- **curl**: 命令行 HTTP 客户端

## 部署

### 使用 Docker Compose

项目根目录下的 `compose.yaml` 文件可以用于部署整个解决方案：

```bash
docker-compose up -d
```

### 手动部署

1. 构建发布版本：
   ```bash
   dotnet publish Making.WebApi/Making.WebApi.csproj -c Release -o publish
   ```

2. 将发布目录部署到服务器
3. 使用以下命令运行：
   ```bash
   dotnet Making.WebApi.dll
   ```

### 部署到云平台

可以部署到各种云平台，如：
- Azure App Service
- AWS Elastic Beanstalk
- Google Cloud Run

## 监控与日志

- 应用集成了 ASP.NET Core 日志系统
- 支持配置不同的日志级别
- 可以扩展集成第三方日志服务

## 许可证

本项目采用 MIT 许可证，详情请查看根目录下的 LICENSE 文件。
