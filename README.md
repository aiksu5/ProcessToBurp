# ProcessToBurp

[![Release](https://img.shields.io/github/v/release/aiksu5/ProcessToBurp?display_name=tag&sort=semver)](https://github.com/aiksu5/ProcessToBurp/releases)
[![Windows](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4?logo=windows&logoColor=white)](https://github.com/aiksu5/ProcessToBurp)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![License: GPL v3](https://img.shields.io/badge/Mihomo-GPL--3.0--only-4CAF50)](src/ProcessToBurp/ThirdParty/mihomo-LICENSE.txt)

ProcessToBurp 是一个 Windows 网络调试辅助工具。它通过 Mihomo TUN，将**选中的 Windows 进程**的 TCP 流量导入本机 Burp Suite HTTP 代理；未选中的进程保持直连。

> 需要以管理员身份运行，并在启动前确认 Burp 正在监听 `127.0.0.1:8080`。

## 界面预览

| 进程选择与运行状态 | 关于与赞赏 |
| --- | --- |
| ![ProcessToBurp 主界面](docs/screenshots/main-window.png) | ![ProcessToBurp 关于页](docs/screenshots/about-page.png) |

## 下载与使用

1. 在 [Releases](https://github.com/aiksu5/ProcessToBurp/releases) 下载 `ProcessToBurp-v*-win-x64.zip` 并解压。
2. 以管理员身份运行 `ProcessToBurp.exe`。
3. 在 Burp 启用本机回环代理监听，默认是 `127.0.0.1:8080`。
4. 在“进程”页勾选目标程序，在“设置”页确认端口，然后点击“启动抓包”。
5. 在 Burp 的 Proxy 历史中查看目标程序的新连接。

## 验证抓包

仓库中的 [BurpCaptureProbe](tools/BurpCaptureProbe/README.md) 是独立的小型请求工具。启动它、在 ProcessToBurp 中勾选 `BurpCaptureProbe.exe`，然后发送 GET 或 JSON POST；在 Burp 中搜索请求头 `X-ProcessToBurp-Probe: true` 即可验证路由。

## 功能

- 进程名称、PID、图标与可读路径展示；路径不可读时可回退名称匹配。
- Mihomo TUN 生命周期管理、随机本地 API Secret、SHA-256 核心校验与 Windows Job Object 清理。
- TCP 导入 Burp、未选中进程 DIRECT、所选进程 UDP 放行或阻止策略。
- 实时连接、日志、上下行速度和热加载进程规则。
- 保守的网络修复：不会执行路由表、IP 栈或防火墙全局重置。
- 托盘驻留、异常安全关闭、关于页与赞赏码。

## 构建

```powershell
dotnet build .\ProcessToBurp.sln -c Debug
.\scripts\Publish-Portable.ps1 -Version 1.0.13-dev
```

发布命令会生成 win-x64 自包含单文件 GUI，并验证内置 Mihomo 的 SHA-256、版本与帮助参数。

## 第三方组件与许可

发布包包含 Mihomo `v1.19.29` Windows AMD64 compatible 构建。完整许可证、清单和通知见 [ThirdParty](src/ProcessToBurp/ThirdParty) 与 [THIRD_PARTY_NOTICES.md](src/ProcessToBurp/THIRD_PARTY_NOTICES.md)。

## 作者

- 作者：[@aiksu5](https://github.com/aiksu5)
- 如果 ProcessToBurp 为你的调试工作带来帮助，欢迎扫描应用“关于”页中的赞赏码，支持项目持续维护与改进。
