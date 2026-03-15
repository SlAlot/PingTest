# PingTest

[简体中文](./README.zh-CN.md)

`PingTest` is a Windows desktop ping test tool built with WPF on .NET.

## Features

- Real-time latency testing for a target address
- Packet loss statistics
- Recent latency trend chart
- Quick node selection
- Data export
- Light and dark theme toggle

## Tech Stack

- .NET 10
- WPF
- LiveChartsCore

## Project Structure

- `PingTest.sln`: solution file
- `PingTest/`: application source code
- `package_release.ps1`: script for zipping the publish output

## Requirements

- Windows
- .NET 10 SDK

## Build

```powershell
dotnet build .\PingTest.sln
```

## Run

```powershell
dotnet run --project .\PingTest\PingTest.csproj
```

## Publish

```powershell
dotnet publish .\PingTest\PingTest.csproj -c Release -o .\publish
.\package_release.ps1
```

## License

MIT
