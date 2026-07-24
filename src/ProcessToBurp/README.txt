ProcessToBurp
==============

用途
----
ProcessToBurp 使用内置 Mihomo TUN，仅将所选 Windows 进程的 TCP 流量转发到本机 Burp Suite HTTP 代理。

运行要求
--------
- Windows 10 或 Windows 11 x64。
- 必须以管理员身份运行。
- 启动抓包前，在 Burp Suite 中启用本机回环代理监听（默认 127.0.0.1:8080）。

基本使用
--------
1. 启动 ProcessToBurp。
2. 在“进程”页勾选需要交给 Burp 的进程；路径不可读取时可使用名称匹配。
3. 在“设置”页确认 Burp 地址和端口。
4. 点击“启动抓包”。状态栏显示 Core、Mihomo 和 TUN 都在运行后，所选进程的新 TCP 连接会进入 Burp。
5. 使用“停止抓包”或托盘菜单“停止抓包”安全关闭 TUN 和 Mihomo。

运行数据
--------
设置、运行配置、缓存和日志都写入：
%LocalAppData%\ProcessToBurp

不要手动删除运行中的配置或终止 mihomo.exe。请使用停止按钮或托盘“退出”，以便先关闭 TUN。

故障排查
--------
- 无法启动：确认 Burp 正在监听所配置的 127.0.0.1 端口，并确认程序以管理员身份运行。
- Core 验证失败：检查 ThirdParty\mihomo.exe 是否被替换或安全软件隔离。程序会校验 SHA-256 并拒绝运行被修改的核心。
- TUN 启动失败：先停止其他可能接管 TUN、DNS 或系统代理的软件，然后重试。
- 所选程序未进入 Burp：刷新进程列表，检查规则的路径/名称匹配方式，并注意已有连接需重新建立。

第三方组件
----------
本发布包包含 Mihomo v1.19.29 Windows AMD64 compatible 构建。其许可证为 GNU GPL v3；完整许可证位于 ThirdParty\mihomo-LICENSE.txt，来源和通知位于 THIRD_PARTY_NOTICES.md。

Mihomo 官方发布页：
https://github.com/MetaCubeX/mihomo/releases/tag/v1.19.29
