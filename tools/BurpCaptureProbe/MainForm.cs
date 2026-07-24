using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace BurpCaptureProbe;

internal sealed class MainForm : Form
{
    private const string DefaultUrl = "https://httpbin.org/anything/process-to-burp";
    private const int MaximumResponseCharacters = 12_000;
    private static readonly Color WindowColor = Color.FromArgb(15, 23, 42);
    private static readonly Color SurfaceColor = Color.FromArgb(30, 41, 59);
    private static readonly Color InputColor = Color.FromArgb(51, 65, 85);
    private static readonly Color PrimaryTextColor = Color.FromArgb(248, 250, 252);
    private static readonly Color SecondaryTextColor = Color.FromArgb(203, 213, 225);
    private static readonly Color AccentColor = Color.FromArgb(45, 212, 191);
    private static readonly Color WarningColor = Color.FromArgb(251, 191, 36);
    private static readonly HttpClient SafeHttpClient = CreateHttpClient(ignoreCertificateErrors: false);
    private static readonly HttpClient InsecureHttpClient = CreateHttpClient(ignoreCertificateErrors: true);

    private readonly TextBox _urlTextBox = new();
    private readonly CheckBox _ignoreCertificateErrorsCheckBox = new();
    private readonly Button _sendGetButton = new();
    private readonly Button _sendPostButton = new();
    private readonly Button _cancelButton = new();
    private readonly Label _statusLabel = new();
    private readonly TextBox _resultTextBox = new();
    private CancellationTokenSource? _requestCancellationTokenSource;

    public MainForm()
    {
        InitializeWindow();
        InitializeWorkspace();
    }

    private void InitializeWindow()
    {
        Text = "Burp Capture Probe";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(760, 560);
        Size = new Size(900, 650);
        BackColor = WindowColor;
        ForeColor = PrimaryTextColor;
        Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
        AutoScaleMode = AutoScaleMode.Dpi;
    }

    private void InitializeWorkspace()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = WindowColor,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(24, 22, 24, 18)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var title = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 18F, FontStyle.Bold, GraphicsUnit.Point),
            ForeColor = Color.White,
            Text = "Burp Capture Probe",
            TextAlign = ContentAlignment.MiddleLeft
        };
        var subtitle = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
            ForeColor = SecondaryTextColor,
            Text = "在 ProcessToBurp 中勾选本程序后，发送请求并在 Burp 的 Proxy → HTTP history 查看 X-ProcessToBurp-Probe。",
            TextAlign = ContentAlignment.BottomLeft
        };
        var titleLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        titleLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        titleLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        titleLayout.Controls.Add(title, 0, 0);
        titleLayout.Controls.Add(subtitle, 0, 1);

        var urlLabel = CreateLabel("请求 URL", 9F, FontStyle.Bold, SecondaryTextColor);
        _urlTextBox.Dock = DockStyle.Fill;
        _urlTextBox.BackColor = InputColor;
        _urlTextBox.BorderStyle = BorderStyle.FixedSingle;
        _urlTextBox.ForeColor = PrimaryTextColor;
        _urlTextBox.Font = new Font("Cascadia Mono", 10F, FontStyle.Regular, GraphicsUnit.Point);
        _urlTextBox.Text = DefaultUrl;

        var urlLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        urlLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        urlLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        urlLayout.Controls.Add(urlLabel, 0, 0);
        urlLayout.Controls.Add(_urlTextBox, 0, 1);

        _ignoreCertificateErrorsCheckBox.AutoSize = true;
        _ignoreCertificateErrorsCheckBox.ForeColor = WarningColor;
        _ignoreCertificateErrorsCheckBox.Text = "仅测试：忽略 HTTPS 证书错误（未安装 Burp CA 时使用）";
        _ignoreCertificateErrorsCheckBox.Margin = new Padding(0, 12, 0, 0);

        ConfigureButton(_sendGetButton, "发送 GET", AccentColor, WindowColor);
        _sendGetButton.Click += async (_, _) => await SendRequestAsync(HttpMethod.Get);
        ConfigureButton(_sendPostButton, "发送 JSON POST", SurfaceColor, PrimaryTextColor);
        _sendPostButton.Click += async (_, _) => await SendRequestAsync(HttpMethod.Post);
        ConfigureButton(_cancelButton, "取消", SurfaceColor, SecondaryTextColor);
        _cancelButton.Enabled = false;
        _cancelButton.Click += (_, _) => _requestCancellationTokenSource?.Cancel();

        var commandBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = WindowColor,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty
        };
        commandBar.Controls.AddRange([_sendGetButton, _sendPostButton, _cancelButton]);

        _statusLabel.AutoSize = false;
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
        _statusLabel.ForeColor = SecondaryTextColor;
        _statusLabel.Text = "准备就绪。先启动 ProcessToBurp，再在进程页勾选 BurpCaptureProbe.exe。";
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;

        _resultTextBox.Dock = DockStyle.Fill;
        _resultTextBox.BackColor = SurfaceColor;
        _resultTextBox.BorderStyle = BorderStyle.FixedSingle;
        _resultTextBox.Font = new Font("Cascadia Mono", 9F, FontStyle.Regular, GraphicsUnit.Point);
        _resultTextBox.ForeColor = PrimaryTextColor;
        _resultTextBox.Multiline = true;
        _resultTextBox.ReadOnly = true;
        _resultTextBox.ScrollBars = ScrollBars.Both;
        _resultTextBox.Text = "响应会显示在这里。\r\n\r\n测试标识：X-ProcessToBurp-Probe: true";

        layout.Controls.Add(titleLayout, 0, 0);
        layout.Controls.Add(urlLayout, 0, 1);
        layout.Controls.Add(_ignoreCertificateErrorsCheckBox, 0, 2);
        layout.Controls.Add(commandBar, 0, 3);
        layout.Controls.Add(_statusLabel, 0, 4);
        layout.Controls.Add(_resultTextBox, 0, 5);

        Controls.Add(layout);
    }

    private async Task SendRequestAsync(HttpMethod method)
    {
        if (!Uri.TryCreate(_urlTextBox.Text.Trim(), UriKind.Absolute, out var requestUri) ||
            (requestUri.Scheme != Uri.UriSchemeHttp && requestUri.Scheme != Uri.UriSchemeHttps))
        {
            SetStatus("请输入 http:// 或 https:// 开头的 URL。", WarningColor);
            return;
        }

        _requestCancellationTokenSource?.Cancel();
        _requestCancellationTokenSource?.Dispose();
        _requestCancellationTokenSource = new CancellationTokenSource();

        SetRequestControls(isRequestRunning: true);
        SetStatus($"正在发送 {method.Method} 请求…如果 Burp 开启拦截，程序会等待你放行。", AccentColor);
        _resultTextBox.Clear();

        try
        {
            using var request = new HttpRequestMessage(method, requestUri)
            {
                Version = HttpVersion.Version11,
                VersionPolicy = HttpVersionPolicy.RequestVersionOrLower
            };
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("BurpCaptureProbe", "0.1"));
            request.Headers.Add("X-ProcessToBurp-Probe", "true");
            request.Headers.Add("X-Probe-Method", method.Method);

            if (method == HttpMethod.Post)
            {
                var payload = JsonSerializer.Serialize(new
                {
                    probe = "ProcessToBurp",
                    probeId = Guid.NewGuid(),
                    sentAtUtc = DateTimeOffset.UtcNow
                });
                request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            }

            var client = _ignoreCertificateErrorsCheckBox.Checked ? InsecureHttpClient : SafeHttpClient;
            using var response = await client.SendAsync(
                request,
                HttpCompletionOption.ResponseContentRead,
                _requestCancellationTokenSource.Token);
            var responseBody = await response.Content.ReadAsStringAsync(_requestCancellationTokenSource.Token);
            var displayedBody = responseBody.Length <= MaximumResponseCharacters
                ? responseBody
                : $"{responseBody[..MaximumResponseCharacters]}\r\n\r\n[响应内容已截断]";

            _resultTextBox.Text = BuildResponseText(response, displayedBody);
            SetStatus($"请求完成：{(int)response.StatusCode} {response.ReasonPhrase}", AccentColor);
        }
        catch (OperationCanceledException)
        {
            SetStatus("请求已取消。", SecondaryTextColor);
            _resultTextBox.Text = "请求已取消。若 Burp 开启拦截，请在 Burp 中放行或丢弃该请求。";
        }
        catch (HttpRequestException exception)
        {
            SetStatus("请求失败。请查看 Burp、网络或证书设置。", WarningColor);
            _resultTextBox.Text = $"请求失败：{exception.Message}\r\n\r\n提示：如果 Burp 未安装 CA，可勾选“仅测试：忽略 HTTPS 证书错误”。";
        }
        catch (Exception exception)
        {
            SetStatus("请求发生意外错误。", WarningColor);
            _resultTextBox.Text = $"错误：{exception.Message}";
        }
        finally
        {
            SetRequestControls(isRequestRunning: false);
        }
    }

    private static HttpClient CreateHttpClient(bool ignoreCertificateErrors)
    {
        var handler = new HttpClientHandler
        {
            UseProxy = false
        };

        if (ignoreCertificateErrors)
        {
            handler.ServerCertificateCustomValidationCallback = static (_, _, _, _) => true;
        }

        return new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    private static Label CreateLabel(string text, float size, FontStyle style, Color color)
    {
        return new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", size, style, GraphicsUnit.Point),
            ForeColor = color,
            Text = text
        };
    }

    private static void ConfigureButton(Button button, string text, Color backColor, Color foreColor)
    {
        button.AutoSize = true;
        button.BackColor = backColor;
        button.Cursor = Cursors.Hand;
        button.FlatAppearance.BorderColor = InputColor;
        button.FlatAppearance.BorderSize = 1;
        button.FlatStyle = FlatStyle.Flat;
        button.ForeColor = foreColor;
        button.Margin = new Padding(0, 0, 8, 0);
        button.Padding = new Padding(13, 5, 13, 5);
        button.Text = text;
        button.UseVisualStyleBackColor = false;
    }

    private static string BuildResponseText(HttpResponseMessage response, string body)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"HTTP/{response.Version} {(int)response.StatusCode} {response.ReasonPhrase}");
        builder.AppendLine();

        foreach (var header in response.Headers.Concat(response.Content.Headers))
        {
            builder.Append(header.Key);
            builder.Append(": ");
            builder.AppendLine(string.Join(", ", header.Value));
        }

        builder.AppendLine();
        builder.AppendLine(body);
        return builder.ToString();
    }

    private void SetRequestControls(bool isRequestRunning)
    {
        _sendGetButton.Enabled = !isRequestRunning;
        _sendPostButton.Enabled = !isRequestRunning;
        _cancelButton.Enabled = isRequestRunning;
        _urlTextBox.Enabled = !isRequestRunning;
        _ignoreCertificateErrorsCheckBox.Enabled = !isRequestRunning;
    }

    private void SetStatus(string text, Color color)
    {
        _statusLabel.Text = text;
        _statusLabel.ForeColor = color;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _requestCancellationTokenSource?.Cancel();
            _requestCancellationTokenSource?.Dispose();
        }

        base.Dispose(disposing);
    }
}
