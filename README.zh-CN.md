# PingTest

[English](./README.md)

`PingTest` 是一个基于 WPF 和 .NET 构建的 Windows 桌面 Ping 测试工具。
类似常见的 Ping，在基础功能上增加了平均延迟、最大延迟、最小延迟、平均丢包率、丢包次数等统计信息，并支持一键导出测试数据到本地。

## 下载

已打包版本请前往 [GitHub Releases](https://github.com/SlAlot/PingTest/releases) 页面下载。

## 功能特性

- 实时检测目标地址延迟
- 统计丢包率和丢包次数
- 展示最近延迟趋势图
- 提供常用节点快速选择
- 支持测试数据导出
- 支持浅色 / 深色主题切换

## 技术栈

- .NET 10
- WPF
- LiveChartsCore

## 项目结构

- `PingTest.sln`：解决方案文件
- `PingTest/`：应用源代码
- `package_release.ps1`：将发布目录打包为压缩包的脚本

## 运行要求

- Windows
- .NET 10 SDK

## 构建

```powershell
dotnet build .\PingTest.sln
```

## 运行

```powershell
dotnet run --project .\PingTest\PingTest.csproj
```

## 本地打包（开发者可选）

仅开发者需要：

```powershell
dotnet publish .\PingTest\PingTest.csproj -c Release -o .\publish
.\package_release.ps1
```

## 许可证

MIT
