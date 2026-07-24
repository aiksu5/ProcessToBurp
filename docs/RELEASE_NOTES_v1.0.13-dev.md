# ProcessToBurp v1.0.13-dev

首个公开开发版。

## 包含内容

- ProcessToBurp：按进程将 TCP 流量导入本机 Burp Suite 的 Windows 桌面工具。
- BurpCaptureProbe：用于验证抓包链路的独立请求程序。
- Mihomo v1.19.29 Windows AMD64 compatible，以及对应 GPL-3.0-only 许可证与清单。

## 使用前提

- Windows 10 / 11 x64。
- ProcessToBurp 必须以管理员身份运行。
- Burp 需要监听 `127.0.0.1:8080`，或在设置页填写其他本机回环地址与端口。

## 本版界面更新

- 顶部状态栏使用固定的两行布局，避免缩放后裁切状态文字。
- Burp 区显示简洁状态；完整端点在鼠标悬浮提示中显示。
- 新增“关于”页，显示版本、作者、GitHub 链接与赞赏码。

## 安全说明

- API 仅绑定在环回地址，且每次会话使用随机 Secret。
- “修复网络”不会执行 `route -f`、IP 栈重置或防火墙全局重置。
- 请使用“停止抓包”或托盘“退出”安全关闭 TUN。
