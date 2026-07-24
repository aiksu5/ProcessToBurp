# Burp Capture Probe

一个独立的 Windows 小程序，用于验证 ProcessToBurp 是否能将选中进程的请求送入 Burp。

1. 先启动 Burp 的本机代理监听。
2. 启动 ProcessToBurp，勾选并启动抓包。
3. 再启动 `BurpCaptureProbe.exe`，刷新进程列表后勾选它。
4. 在 Probe 点击“发送 GET”或“发送 JSON POST”。
5. 在 Burp 的 `Proxy > HTTP history` 查找请求头 `X-ProcessToBurp-Probe: true`。

默认 URL 为 `https://httpbin.org/anything/process-to-burp`。若 Burp CA 未安装，HTTPS 请求可能证书失败；仅为验证抓包时可勾选“忽略 HTTPS 证书错误”。
