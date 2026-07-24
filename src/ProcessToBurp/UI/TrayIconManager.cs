using System.Drawing;
using System.Runtime.InteropServices;
using ProcessToBurp.Core;

namespace ProcessToBurp.UI;

/// <summary>
/// Owns the notification-area presence, state-colored icon, and tray commands for the main window.
/// </summary>
internal sealed class TrayIconManager : IDisposable
{
    private const string ProductName = "ProcessToBurp";
    private readonly ContextMenuStrip _menu;
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _startCaptureItem;
    private readonly ToolStripMenuItem _stopCaptureItem;
    private Icon? _currentIcon;
    private string _statusLabel = "已停止";
    private string _statusDetail = "Mihomo 未运行。";
    private bool _disposed;

    /// <summary>
    /// Initializes a notification-area controller with the required ProcessToBurp commands.
    /// </summary>
    public TrayIconManager()
    {
        _menu = new ContextMenuStrip();

        var openMainWindowItem = new ToolStripMenuItem("打开主界面");
        openMainWindowItem.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);

        _startCaptureItem = new ToolStripMenuItem("启动抓包");
        _startCaptureItem.Click += (_, _) => StartRequested?.Invoke(this, EventArgs.Empty);

        _stopCaptureItem = new ToolStripMenuItem("停止抓包");
        _stopCaptureItem.Click += (_, _) => StopRequested?.Invoke(this, EventArgs.Empty);

        var viewStatusItem = new ToolStripMenuItem("查看状态");
        viewStatusItem.Click += (_, _) => ShowStatus();

        var exitItem = new ToolStripMenuItem("退出");
        exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        _menu.Items.AddRange(
        [
            openMainWindowItem,
            new ToolStripSeparator(),
            _startCaptureItem,
            _stopCaptureItem,
            new ToolStripSeparator(),
            viewStatusItem,
            new ToolStripSeparator(),
            exitItem
        ]);

        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = _menu,
            Text = ProductName,
            Visible = true
        };
        _notifyIcon.MouseDoubleClick += NotifyIcon_MouseDoubleClick;

        UpdateState(AppRunState.Stopped, "Mihomo 未运行。");
    }

    /// <summary>
    /// Occurs when the user asks to restore the main window.
    /// </summary>
    public event EventHandler? OpenRequested;

    /// <summary>
    /// Occurs when the user asks to start capture from the tray.
    /// </summary>
    public event EventHandler? StartRequested;

    /// <summary>
    /// Occurs when the user asks to stop capture from the tray.
    /// </summary>
    public event EventHandler? StopRequested;

    /// <summary>
    /// Occurs when the user asks to exit ProcessToBurp from the tray.
    /// </summary>
    public event EventHandler? ExitRequested;

    /// <summary>
    /// Updates the icon, tooltip, command availability, and status detail from the application state machine.
    /// </summary>
    /// <param name="state">The current ProcessToBurp lifecycle state.</param>
    /// <param name="detail">An optional user-safe status description.</param>
    public void UpdateState(AppRunState state, string? detail)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var (label, color) = GetPresentation(state);
        _statusLabel = label;
        _statusDetail = string.IsNullOrWhiteSpace(detail) ? label : detail;
        _startCaptureItem.Enabled = state == AppRunState.Stopped;
        _stopCaptureItem.Enabled = state is AppRunState.Running or AppRunState.Faulted;

        var nextIcon = CreateStatusIcon(color);
        var oldIcon = _currentIcon;
        _currentIcon = nextIcon;
        _notifyIcon.Icon = nextIcon;
        _notifyIcon.Text = CreateTooltip(label);
        oldIcon?.Dispose();
    }

    /// <summary>
    /// Shows a brief, user-requested reminder that ProcessToBurp remains available in the notification area.
    /// </summary>
    public void ShowHiddenNotice()
    {
        ShowBalloon("仍在托盘中", "ProcessToBurp 会继续运行。可右键托盘图标进行控制。");
    }

    /// <summary>
    /// Shows the current state only when explicitly requested from the tray menu.
    /// </summary>
    public void ShowStatus()
    {
        ShowBalloon($"状态：{_statusLabel}", _statusDetail);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.MouseDoubleClick -= NotifyIcon_MouseDoubleClick;
        _notifyIcon.ContextMenuStrip = null;
        _notifyIcon.Dispose();
        _currentIcon?.Dispose();
        _menu.Dispose();
        GC.SuppressFinalize(this);
    }

    private static (string Label, Color Color) GetPresentation(AppRunState state)
    {
        return state switch
        {
            AppRunState.Stopped => ("已停止", Color.FromArgb(126, 139, 154)),
            AppRunState.Running => ("正在抓包", Color.FromArgb(76, 220, 183)),
            AppRunState.Faulted => ("异常", Color.FromArgb(239, 114, 114)),
            _ => ("正在切换状态", Color.FromArgb(242, 190, 88))
        };
    }

    private static Icon CreateStatusIcon(Color color)
    {
        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var borderBrush = new SolidBrush(Color.FromArgb(36, 44, 56)))
        using (var fillBrush = new SolidBrush(color))
        {
            graphics.Clear(Color.Transparent);
            graphics.FillEllipse(borderBrush, 2, 2, 28, 28);
            graphics.FillEllipse(fillBrush, 6, 6, 20, 20);
        }

        var iconHandle = bitmap.GetHicon();
        try
        {
            using var borrowedIcon = Icon.FromHandle(iconHandle);
            return (Icon)borrowedIcon.Clone();
        }
        finally
        {
            _ = DestroyIcon(iconHandle);
        }
    }

    private static string CreateTooltip(string statusLabel)
    {
        var tooltip = $"{ProductName} · {statusLabel}";
        return tooltip.Length <= 63 ? tooltip : tooltip[..63];
    }

    private void NotifyIcon_MouseDoubleClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            OpenRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ShowBalloon(string title, string message)
    {
        if (_disposed)
        {
            return;
        }

        _notifyIcon.BalloonTipIcon = ToolTipIcon.Info;
        _notifyIcon.BalloonTipTitle = title;
        _notifyIcon.BalloonTipText = message;
        _notifyIcon.ShowBalloonTip(3_000);
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);
}
