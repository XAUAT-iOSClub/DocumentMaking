# Jerky.Test

## 介绍

Jerky.Test 是 Jerky 文档处理引擎的测试项目，包含了对核心功能的单元测试和集成测试。该项目确保 Jerky 引擎的功能正确性和稳定性，为开发和维护提供保障。

## 测试范围

- 书签替换功能测试
- 异步 API 测试
- 异常处理测试
- TrimNumber 功能测试
- 边界情况测试

## 技术栈

- .NET 测试框架
- MSTest 或 xUnit（根据项目配置）

## 项目结构

```
Jerky.Test/
├── UnitTest1.cs      # 单元测试文件
└── Jerky.Test.csproj # 项目文件
```

## 运行测试

### 使用 .NET CLI

```bash
# 在解决方案根目录运行
dotnet test Jerky.Test/Jerky.Test.csproj

# 或在项目目录内运行
cd Jerky.Test
dotnet test
```

### 使用 IDE

- **Rider**: 打开解决方案，右键点击 Jerky.Test 项目，选择 "Run Unit Tests"
- **Visual Studio**: 打开解决方案，打开 Test Explorer，运行所有测试

## 测试结果

测试运行后，将显示测试结果摘要，包括：
- 通过的测试数量
- 失败的测试数量
- 测试运行时间
- 详细的失败信息（如有）

## 编写测试

1. 在 `Jerky.Test` 项目中创建新的测试文件
2. 使用测试框架的属性和方法编写测试用例
3. 确保测试覆盖不同的场景和边界情况
4. 运行测试验证功能正确性

## 测试最佳实践

- 每个测试方法只测试一个功能点
- 使用清晰的测试方法名称，描述测试场景
- 测试应该是独立的，不依赖于其他测试的结果
- 测试应该覆盖正常情况和异常情况
- 定期运行测试，确保功能稳定性

## 许可证

本项目采用 MIT 许可证，详情请查看根目录下的 LICENSE 文件。
