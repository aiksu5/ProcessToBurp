using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Text;
using ProcessToBurp.Configuration;
using ProcessToBurp.Core;
using ProcessToBurp.Mihomo;
using ProcessToBurp.Models;
using ProcessToBurp.Processes;

namespace ProcessToBurp.UI;

/// <summary>
/// Hosts the primary ProcessToBurp workspace for selecting Windows processes and configuring Burp.
/// </summary>
public sealed class MainForm : Form
{
    private const string ApplicationVersion = "v1.0.13-dev";
    private const string AuthorName = "aiksu5";
    private const string AuthorGitHubUrl = "https://github.com/aiksu5";
    private static readonly Color WindowColor = Color.FromArgb(18, 22, 29);
    private static readonly Color SurfaceColor = Color.FromArgb(25, 31, 40);
    private static readonly Color ElevatedSurfaceColor = Color.FromArgb(32, 40, 51);
    private static readonly Color BorderColor = Color.FromArgb(53, 64, 79);
    private static readonly Color PrimaryTextColor = Color.FromArgb(236, 241, 246);
    private static readonly Color SecondaryTextColor = Color.FromArgb(154, 170, 187);
    private static readonly Color AccentColor = Color.FromArgb(76, 220, 183);
    private static readonly Color WarningColor = Color.FromArgb(242, 190, 88);
    private static readonly Color ErrorColor = Color.FromArgb(239, 114, 114);
    private static readonly Color MutedColor = Color.FromArgb(126, 139, 154);
    private static readonly Color StatusBandColor = Color.FromArgb(37, 48, 63);
    private static readonly Color StatusItemColor = Color.FromArgb(50, 65, 84);
    private static readonly Color StatusCaptionColor = Color.FromArgb(210, 220, 231);
    private static readonly Color StatusInactiveColor = Color.FromArgb(224, 231, 239);

    private readonly AppPaths _appPaths;
    private readonly SettingsManager _settingsManager;
    private readonly IProcessManager _processManager;
    private readonly ProcessSelectionService _processSelectionService;
    private readonly ProcessIconProvider _processIconProvider;
    private readonly ApplicationController _applicationController;
    private readonly TrayIconManager _trayIconManager;
    private readonly ImageList _processImages;
    private readonly List<Image> _ownedProcessImages = [];
    private readonly System.Windows.Forms.Timer _refreshPulseTimer;
    private readonly ToolTip _toolTip = new();

    private readonly Label _coreStateValue = new();
    private readonly Label _mihomoStateValue = new();
    private readonly Label _tunStateValue = new();
    private readonly Label _burpStateValue = new();
    private readonly Label _trafficStateValue = new();
    private readonly Label _workspaceHintLabel = new();
    private readonly Label _processCountLabel = new();
    private readonly TextBox _processSearchTextBox = new();
    private readonly CheckBox _onlyWindowedCheckBox = new();
    private readonly Button _refreshProcessesButton = new();
    private readonly Button _startCaptureButton = new();
    private readonly Button _stopCaptureButton = new();
    private readonly Button _applyRulesButton = new();
    private readonly Button _repairNetworkButton = new();
    private readonly ListView _processListView = new();
    private readonly Label _connectionsHeaderLabel = new();
    private readonly Button _clearConnectionsButton = new();
    private readonly ListView _connectionListView = new();
    private readonly TextBox _logTextBox = new();
    private readonly Button _clearLogsButton = new();
    private readonly TextBox _burpHostTextBox = new();
    private readonly NumericUpDown _burpPortNumeric = new();
    private readonly NumericUpDown _controllerPortNumeric = new();
    private readonly CheckBox _autoSelectControllerPortCheckBox = new();
    private readonly ComboBox _tunStackComboBox = new();
    private readonly ComboBox _udpPolicyComboBox = new();
    private readonly CheckBox _enableIpv6CheckBox = new();
    private readonly CheckBox _strictRouteCheckBox = new();
    private readonly CheckBox _enableSnifferCheckBox = new();
    private readonly ComboBox _logLevelComboBox = new();
    private readonly CheckBox _restorePreviousRulesCheckBox = new();
    private readonly CheckBox _minimizeToTrayCheckBox = new();
    private readonly CheckBox _closeToTrayCheckBox = new();
    private readonly Button _saveSettingsButton = new();

    private List<ProcessItem> _processes = [];
    private Image? _donationQrImage;
    private AppSettings _settings = new();
    private CancellationTokenSource? _processRefreshCancellationTokenSource;
    private bool _bindingProcessList;
    private bool _isRefreshing;
    private bool _hasInitializedProcessSelections;
    private bool _allowClose;
    private bool _exitRequested;
    private bool _isHiddenToTray;
    private bool _pulseVisible;
    private bool _controllerDisposed;
    private string? _activeCoreVersion;

    /// <summary>
    /// Initializes the ProcessToBurp main window with production defaults.
    /// </summary>
    public MainForm()
        : this(
            new AppPaths(),
            new ProcessManager(),
            new ProcessSelectionService(),
            new ProcessIconProvider())
    {
    }

    /// <summary>
    /// Initializes the ProcessToBurp main window with explicit UI dependencies.
    /// </summary>
    /// <param name="appPaths">The paths used for persistent user settings.</param>
    /// <param name="processManager">The asynchronous process retrieval service.</param>
    /// <param name="processSelectionService">The saved-rule selection service.</param>
    /// <param name="processIconProvider">The executable icon provider.</param>
    public MainForm(
        AppPaths appPaths,
        IProcessManager processManager,
        ProcessSelectionService processSelectionService,
        ProcessIconProvider processIconProvider,
        ApplicationController? applicationController = null)
    {
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));
        _settingsManager = new SettingsManager(_appPaths);
        _processManager = processManager ?? throw new ArgumentNullException(nameof(processManager));
        _processSelectionService = processSelectionService ?? throw new ArgumentNullException(nameof(processSelectionService));
        _processIconProvider = processIconProvider ?? throw new ArgumentNullException(nameof(processIconProvider));
        _applicationController = applicationController ?? new ApplicationController(
            _appPaths,
            new MihomoConfigBuilder(),
            new MihomoConfigWriter(_appPaths),
            new MihomoCoreManager(_appPaths));
        _processImages = new ImageList
        {
            ColorDepth = ColorDepth.Depth32Bit,
            ImageSize = new Size(20, 20)
        };
        _refreshPulseTimer = new System.Windows.Forms.Timer { Interval = 260 };
        _refreshPulseTimer.Tick += RefreshPulseTimer_Tick;

        InitializeWindow();
        InitializeWorkspace();
        _trayIconManager = new TrayIconManager();
        _trayIconManager.OpenRequested += TrayIconManager_OpenRequested;
        _trayIconManager.StartRequested += TrayIconManager_StartRequested;
        _trayIconManager.StopRequested += TrayIconManager_StopRequested;
        _trayIconManager.ExitRequested += TrayIconManager_ExitRequested;

        _applicationController.StateChanged += ApplicationController_StateChanged;
        _applicationController.ConnectionsUpdated += ApplicationController_ConnectionsUpdated;
        _applicationController.TrafficUpdated += ApplicationController_TrafficUpdated;
        _applicationController.LogsUpdated += ApplicationController_LogsUpdated;
        ApplyRunState(_applicationController.State, "准备就绪。正在读取当前进程。");

        Shown += MainForm_Shown;
        FormClosing += MainForm_FormClosing;
        Resize += MainForm_Resize;
    }

    private void InitializeWindow()
    {
        Text = "ProcessToBurp";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(980, 680);
        Size = new Size(1240, 800);
        BackColor = WindowColor;
        ForeColor = PrimaryTextColor;
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;
    }

    private void InitializeWorkspace()
    {
        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = WindowColor,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(18, 14, 18, 12)
        };
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        rootLayout.Controls.Add(CreateStatusBand(), 0, 0);
        rootLayout.Controls.Add(CreateCommandBar(), 0, 1);
        rootLayout.Controls.Add(CreateWorkspaceTabs(), 0, 2);
        rootLayout.Controls.Add(CreateWorkspaceHint(), 0, 3);

        Controls.Add(rootLayout);
    }

    private Control CreateStatusBand()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = StatusBandColor,
            ColumnCount = 6,
            RowCount = 1,
            Padding = new Padding(14, 10, 14, 10)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var brandPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty
        };
        brandPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        brandPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        brandPanel.Controls.Add(CreateLabel("PROCESS→BURP", 10F, FontStyle.Bold, Color.White), 0, 0);
        brandPanel.Controls.Add(CreateLabel("PER-PROCESS ROUTING", 7F, FontStyle.Bold, AccentColor), 0, 1);

        panel.Controls.Add(brandPanel, 0, 0);
        panel.Controls.Add(CreateStatusGroup("CORE", _coreStateValue, "未启动", StatusInactiveColor), 1, 0);
        panel.Controls.Add(CreateStatusGroup("MIHOMO", _mihomoStateValue, "未就绪", StatusInactiveColor), 2, 0);
        panel.Controls.Add(CreateStatusGroup("TUN", _tunStateValue, "未开启", StatusInactiveColor), 3, 0);
        panel.Controls.Add(CreateStatusGroup("BURP", _burpStateValue, "未验证", StatusInactiveColor), 4, 0);
        panel.Controls.Add(CreateStatusGroup("TRAFFIC", _trafficStateValue, "↑ —  ↓ —", StatusInactiveColor), 5, 0);

        return panel;
    }

    private Control CreateCommandBar()
    {
        var commandBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = WindowColor,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 9, 0, 5)
        };

        _startCaptureButton.Text = "启动抓包";
        ConfigureButton(_startCaptureButton, AccentColor, WindowColor);
        _startCaptureButton.Click += async (_, _) => await StartCaptureAsync();
        _toolTip.SetToolTip(_startCaptureButton, "验证 Burp 后启动 Mihomo TUN，并仅将选中进程导入 Burp。");

        _stopCaptureButton.Text = "停止抓包";
        ConfigureButton(_stopCaptureButton, ElevatedSurfaceColor, SecondaryTextColor);
        _stopCaptureButton.Click += async (_, _) => await StopCaptureAsync();
        _toolTip.SetToolTip(_stopCaptureButton, "先关闭 TUN，再终止 Mihomo Core。");

        _applyRulesButton.Text = "应用进程规则";
        ConfigureButton(_applyRulesButton, ElevatedSurfaceColor, PrimaryTextColor);
        _applyRulesButton.Click += async (_, _) => await ApplyRulesAsync();

        _repairNetworkButton.Text = "修复网络";
        ConfigureButton(_repairNetworkButton, WarningColor, WindowColor);
        _repairNetworkButton.Click += async (_, _) => await RepairNetworkAsync();
        _toolTip.SetToolTip(_repairNetworkButton, "仅处理可由 ProcessToBurp 状态文件验证的残留 Core；不会重置 Windows 路由或防火墙。");

        commandBar.Controls.Add(_startCaptureButton);
        commandBar.Controls.Add(_stopCaptureButton);
        commandBar.Controls.Add(_applyRulesButton);
        commandBar.Controls.Add(_repairNetworkButton);

        return commandBar;
    }

    private Control CreateWorkspaceTabs()
    {
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            BackColor = SurfaceColor,
            ForeColor = PrimaryTextColor,
            DrawMode = TabDrawMode.OwnerDrawFixed,
            ItemSize = new Size(112, 34),
            SizeMode = TabSizeMode.Fixed,
            Padding = new Point(12, 4)
        };
        tabs.DrawItem += WorkspaceTabs_DrawItem;

        tabs.TabPages.Add(CreateProcessesPage());
        tabs.TabPages.Add(CreateConnectionsPage());
        tabs.TabPages.Add(CreateLogsPage());
        tabs.TabPages.Add(CreateSettingsPage());
        tabs.TabPages.Add(CreateAboutPage());
        return tabs;
    }

    private TabPage CreateProcessesPage()
    {
        var page = CreateTabPage("进程");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = SurfaceColor,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(16, 16, 16, 12)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        var filterBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty
        };
        filterBar.Controls.Add(CreateLabel("选择要交给 Burp 的进程", 11F, FontStyle.Bold, PrimaryTextColor, new Padding(0, 7, 18, 0)));

        _processSearchTextBox.PlaceholderText = "搜索名称、PID 或完整路径";
        _processSearchTextBox.Width = 280;
        ConfigureTextBox(_processSearchTextBox);
        _processSearchTextBox.TextChanged += (_, _) => ApplyProcessFilter();
        filterBar.Controls.Add(_processSearchTextBox);

        _onlyWindowedCheckBox.Text = "仅显示有窗口的进程";
        _onlyWindowedCheckBox.AutoSize = true;
        _onlyWindowedCheckBox.ForeColor = SecondaryTextColor;
        _onlyWindowedCheckBox.Margin = new Padding(16, 8, 10, 0);
        _onlyWindowedCheckBox.CheckedChanged += async (_, _) =>
        {
            if (IsHandleCreated)
            {
                await RefreshProcessesAsync();
            }
        };
        filterBar.Controls.Add(_onlyWindowedCheckBox);

        _refreshProcessesButton.Text = "刷新进程";
        ConfigureButton(_refreshProcessesButton, ElevatedSurfaceColor, PrimaryTextColor);
        _refreshProcessesButton.Margin = new Padding(8, 0, 0, 0);
        _refreshProcessesButton.Click += async (_, _) => await RefreshProcessesAsync();
        filterBar.Controls.Add(_refreshProcessesButton);

        _processCountLabel.AutoSize = true;
        _processCountLabel.ForeColor = SecondaryTextColor;
        _processCountLabel.Margin = new Padding(16, 8, 0, 0);
        filterBar.Controls.Add(_processCountLabel);

        _processListView.Dock = DockStyle.Fill;
        _processListView.BackColor = ElevatedSurfaceColor;
        _processListView.ForeColor = PrimaryTextColor;
        _processListView.BorderStyle = BorderStyle.None;
        _processListView.CheckBoxes = true;
        _processListView.FullRowSelect = true;
        _processListView.GridLines = false;
        _processListView.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _processListView.HideSelection = false;
        _processListView.MultiSelect = false;
        _processListView.SmallImageList = _processImages;
        _processListView.View = View.Details;
        _processListView.Columns.Add("名称", 220);
        _processListView.Columns.Add("PID", 88, HorizontalAlignment.Right);
        _processListView.Columns.Add("路径", 470);
        _processListView.Columns.Add("匹配", 90);
        _processListView.Columns.Add("状态", 96);
        _processListView.ItemChecked += ProcessListView_ItemChecked;
        _processListView.MouseDown += ProcessListView_MouseDown;
        _processListView.ContextMenuStrip = CreateProcessContextMenu();

        var hint = CreateLabel("路径不可读时会安全回退为名称匹配；名称匹配可能影响同名程序。", 8.5F, FontStyle.Regular, SecondaryTextColor);
        hint.Dock = DockStyle.Fill;
        hint.TextAlign = ContentAlignment.MiddleLeft;

        layout.Controls.Add(filterBar, 0, 0);
        layout.Controls.Add(_processListView, 0, 1);
        layout.Controls.Add(hint, 0, 2);
        page.Controls.Add(layout);
        return page;
    }

    private TabPage CreateConnectionsPage()
    {
        var page = CreateTabPage("连接");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = SurfaceColor,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(16)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty
        };
        _connectionsHeaderLabel.Text = "活动连接会在 Mihomo 启动后显示。";
        _connectionsHeaderLabel.AutoSize = true;
        _connectionsHeaderLabel.ForeColor = SecondaryTextColor;
        _connectionsHeaderLabel.Margin = new Padding(0, 10, 18, 0);
        header.Controls.Add(_connectionsHeaderLabel);

        _clearConnectionsButton.Text = "关闭全部连接";
        ConfigureButton(_clearConnectionsButton, ElevatedSurfaceColor, PrimaryTextColor);
        _clearConnectionsButton.AutoSize = true;
        _clearConnectionsButton.Click += async (_, _) => await CloseAllConnectionsAsync();
        header.Controls.Add(_clearConnectionsButton);

        ConfigureConnectionListView();

        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(_connectionListView, 0, 1);
        page.Controls.Add(layout);
        return page;
    }

    private TabPage CreateLogsPage()
    {
        var page = CreateTabPage("日志");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = SurfaceColor,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(16)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty
        };
        var label = CreateLabel("Mihomo 运行日志", 10F, FontStyle.Regular, SecondaryTextColor, new Padding(0, 8, 18, 0));
        _clearLogsButton.Text = "清空日志";
        ConfigureButton(_clearLogsButton, ElevatedSurfaceColor, PrimaryTextColor);
        _clearLogsButton.AutoSize = true;
        _clearLogsButton.Click += (_, _) => _logTextBox.Clear();
        header.Controls.Add(label);
        header.Controls.Add(_clearLogsButton);

        _logTextBox.Dock = DockStyle.Fill;
        _logTextBox.BackColor = ElevatedSurfaceColor;
        _logTextBox.ForeColor = SecondaryTextColor;
        _logTextBox.BorderStyle = BorderStyle.None;
        _logTextBox.Font = new Font("Cascadia Mono", 9F, FontStyle.Regular, GraphicsUnit.Point);
        _logTextBox.Multiline = true;
        _logTextBox.ReadOnly = true;
        _logTextBox.ScrollBars = ScrollBars.Vertical;
        _logTextBox.Text = "等待 Mihomo Core 启动后接收结构化运行日志。";

        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(_logTextBox, 0, 1);
        page.Controls.Add(layout);
        return page;
    }

    private TabPage CreateSettingsPage()
    {
        var page = CreateTabPage("设置");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = SurfaceColor,
            ColumnCount = 3,
            RowCount = 14,
            Padding = new Padding(28, 24, 28, 16)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 154));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (var row = 0; row < 13; row++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 39));
        }
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        ConfigureTextBox(_burpHostTextBox);
        ConfigureNumericUpDown(_burpPortNumeric, 1, 65535);
        ConfigureNumericUpDown(_controllerPortNumeric, 1, 65535);

        _autoSelectControllerPortCheckBox.Text = "自动选择空闲 API 端口";
        ConfigureCheckBox(_autoSelectControllerPortCheckBox);
        _autoSelectControllerPortCheckBox.CheckedChanged += (_, _) =>
            _controllerPortNumeric.Enabled = !_autoSelectControllerPortCheckBox.Checked;

        ConfigureComboBox(_tunStackComboBox);
        _tunStackComboBox.Items.AddRange(["mixed", "system", "gvisor"]);
        ConfigureComboBox(_udpPolicyComboBox);
        _udpPolicyComboBox.Items.AddRange([UdpPolicy.RejectForSelectedProcesses, UdpPolicy.Direct]);

        ConfigureCheckBox(_enableIpv6CheckBox);
        _enableIpv6CheckBox.Text = "启用 IPv6";
        ConfigureCheckBox(_strictRouteCheckBox);
        _strictRouteCheckBox.Text = "启用 Strict Route";
        ConfigureCheckBox(_enableSnifferCheckBox);
        _enableSnifferCheckBox.Text = "启用流量嗅探";
        ConfigureComboBox(_logLevelComboBox);
        _logLevelComboBox.Items.AddRange(["debug", "info", "warning", "error"]);
        ConfigureCheckBox(_restorePreviousRulesCheckBox);
        _restorePreviousRulesCheckBox.Text = "启动时恢复上次进程规则";
        ConfigureCheckBox(_minimizeToTrayCheckBox);
        _minimizeToTrayCheckBox.Text = "最小化到托盘";
        ConfigureCheckBox(_closeToTrayCheckBox);
        _closeToTrayCheckBox.Text = "关闭窗口时隐藏到托盘";

        AddSettingRow(layout, 0, "Burp 地址", _burpHostTextBox, "仅支持本机回环地址。", "127.0.0.1");
        AddSettingRow(layout, 1, "Burp 端口", _burpPortNumeric, "默认 8080。", "8080");
        AddSettingRow(layout, 2, "API 端口", _controllerPortNumeric, "Mihomo REST / WebSocket 控制端口。", "19090");
        layout.Controls.Add(_autoSelectControllerPortCheckBox, 1, 3);
        layout.SetColumnSpan(_autoSelectControllerPortCheckBox, 2);
        AddSettingRow(layout, 4, "TUN Stack", _tunStackComboBox, "mixed 是默认协议栈。", "mixed");
        AddSettingRow(layout, 5, "选中进程 UDP", _udpPolicyComboBox, "阻止可帮助部分应用回退为 TCP。", "阻止");
        layout.Controls.Add(_enableIpv6CheckBox, 1, 6);
        layout.Controls.Add(_strictRouteCheckBox, 1, 7);
        layout.Controls.Add(_enableSnifferCheckBox, 1, 8);
        AddSettingRow(layout, 9, "Mihomo 日志级别", _logLevelComboBox, "运行日志的最小记录级别。", "info");
        layout.Controls.Add(_restorePreviousRulesCheckBox, 1, 10);
        layout.SetColumnSpan(_restorePreviousRulesCheckBox, 2);
        layout.Controls.Add(_minimizeToTrayCheckBox, 1, 11);
        layout.Controls.Add(_closeToTrayCheckBox, 1, 12);

        _saveSettingsButton.Text = "保存设置";
        ConfigureButton(_saveSettingsButton, AccentColor, WindowColor);
        _saveSettingsButton.AutoSize = true;
        _saveSettingsButton.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        _saveSettingsButton.Margin = new Padding(0, 6, 0, 0);
        _saveSettingsButton.Click += async (_, _) => await SaveSettingsAsync(showSuccess: true);
        layout.Controls.Add(_saveSettingsButton, 1, 13);

        page.Controls.Add(layout);
        return page;
    }

    private TabPage CreateAboutPage()
    {
        var page = CreateTabPage("关于");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = SurfaceColor,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(34, 30, 34, 24)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var informationLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Margin = new Padding(0, 0, 32, 0)
        };
        informationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        informationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        informationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        informationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        informationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        informationLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var productName = CreateLabel("ProcessToBurp", 22F, FontStyle.Bold, Color.White);
        productName.Dock = DockStyle.Fill;
        productName.TextAlign = ContentAlignment.MiddleLeft;
        var productDescription = CreateLabel(
            "Windows 按进程流量转发至本机 Burp Suite 的网络调试工具。",
            10F,
            FontStyle.Regular,
            SecondaryTextColor);
        productDescription.Dock = DockStyle.Fill;
        productDescription.TextAlign = ContentAlignment.MiddleLeft;

        var versionRow = CreateAboutRow("版本", ApplicationVersion);
        var authorRow = CreateAboutRow("作者", AuthorName);
        var githubRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = SurfaceColor,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = new Padding(0, 8, 0, 0)
        };
        githubRow.Controls.Add(CreateLabel("GitHub", 10F, FontStyle.Bold, PrimaryTextColor, new Padding(0, 3, 18, 0)));
        var githubLink = new LinkLabel
        {
            AutoSize = true,
            Cursor = Cursors.Hand,
            Font = new Font("Segoe UI", 10F, FontStyle.Underline, GraphicsUnit.Point),
            LinkColor = AccentColor,
            ActiveLinkColor = Color.White,
            VisitedLinkColor = AccentColor,
            Text = AuthorGitHubUrl
        };
        githubLink.LinkClicked += (_, _) => OpenAuthorGitHub();
        githubRow.Controls.Add(githubLink);

        var supportNote = CreateLabel(
            "如果 ProcessToBurp 为你的调试工作带来帮助，欢迎扫描右侧赞赏码，支持项目持续维护与改进。",
            10F,
            FontStyle.Regular,
            SecondaryTextColor);
        supportNote.Dock = DockStyle.Fill;
        supportNote.AutoSize = false;
        supportNote.AutoEllipsis = false;
        supportNote.TextAlign = ContentAlignment.TopLeft;
        supportNote.Padding = new Padding(0, 18, 0, 0);

        informationLayout.Controls.Add(productName, 0, 0);
        informationLayout.Controls.Add(productDescription, 0, 1);
        informationLayout.Controls.Add(versionRow, 0, 2);
        informationLayout.Controls.Add(authorRow, 0, 3);
        informationLayout.Controls.Add(githubRow, 0, 4);
        informationLayout.Controls.Add(supportNote, 0, 5);

        var donationLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = ElevatedSurfaceColor,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(22, 18, 22, 20)
        };
        donationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        donationLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var donationTitle = CreateLabel("赞赏码", 12F, FontStyle.Bold, PrimaryTextColor);
        donationTitle.Dock = DockStyle.Fill;
        donationTitle.TextAlign = ContentAlignment.MiddleCenter;
        _donationQrImage = LoadDonationQrImage();
        var donationCode = new PictureBox
        {
            BackColor = Color.White,
            Dock = DockStyle.Fill,
            Image = _donationQrImage,
            SizeMode = PictureBoxSizeMode.Zoom
        };
        donationLayout.Controls.Add(donationTitle, 0, 0);
        donationLayout.Controls.Add(donationCode, 0, 1);

        layout.Controls.Add(informationLayout, 0, 0);
        layout.Controls.Add(donationLayout, 1, 0);
        page.Controls.Add(layout);
        return page;
    }

    private static Control CreateAboutRow(string caption, string value)
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = SurfaceColor,
            ColumnCount = 2,
            Margin = Padding.Empty,
            Padding = new Padding(0, 8, 0, 0)
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var captionLabel = CreateLabel(caption, 10F, FontStyle.Bold, PrimaryTextColor);
        captionLabel.Dock = DockStyle.Fill;
        captionLabel.TextAlign = ContentAlignment.MiddleLeft;
        var valueLabel = CreateLabel(value, 10F, FontStyle.Regular, SecondaryTextColor);
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.TextAlign = ContentAlignment.MiddleLeft;
        row.Controls.Add(captionLabel, 0, 0);
        row.Controls.Add(valueLabel, 1, 0);
        return row;
    }

    private Image LoadDonationQrImage()
    {
        var imagePath = Path.Combine(_appPaths.InstallationDirectory, "Assets", "donation-qr.jpg");
        using var stream = File.OpenRead(imagePath);
        using var source = Image.FromStream(stream);
        return new Bitmap(source);
    }

    private void OpenAuthorGitHub()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = AuthorGitHubUrl,
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            SetWorkspaceHint($"无法打开 GitHub 链接：{exception.Message}", WarningColor);
        }
    }

    private Control CreateWorkspaceHint()
    {
        _workspaceHintLabel.Dock = DockStyle.Fill;
        _workspaceHintLabel.ForeColor = SecondaryTextColor;
        _workspaceHintLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        _workspaceHintLabel.TextAlign = ContentAlignment.MiddleLeft;
        _workspaceHintLabel.Text = "准备就绪。正在读取当前进程。";
        return _workspaceHintLabel;
    }

    private ContextMenuStrip CreateProcessContextMenu()
    {
        var menu = new ContextMenuStrip
        {
            BackColor = ElevatedSurfaceColor,
            ForeColor = PrimaryTextColor
        };

        var copyProcessId = new ToolStripMenuItem("复制 PID");
        copyProcessId.Click += (_, _) => CopySelectedProcessValue(process => process.ProcessId.ToString(CultureInfo.InvariantCulture));

        var copyPath = new ToolStripMenuItem("复制完整路径");
        copyPath.Click += (_, _) => CopySelectedProcessValue(process => process.ExecutablePath);

        var usePathMatch = new ToolStripMenuItem("固定为路径匹配");
        usePathMatch.Click += (_, _) => SetSelectedProcessMatchType(ProcessRuleMatchType.Path);

        var useNameMatch = new ToolStripMenuItem("固定为名称匹配");
        useNameMatch.Click += (_, _) => SetSelectedProcessMatchType(ProcessRuleMatchType.Name);

        menu.Items.AddRange([copyProcessId, copyPath, new ToolStripSeparator(), usePathMatch, useNameMatch]);
        return menu;
    }

    private void AddSettingRow(
        TableLayoutPanel layout,
        int row,
        string name,
        Control editor,
        string description,
        string valueHint)
    {
        var label = CreateLabel(name, 9F, FontStyle.Regular, PrimaryTextColor);
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.Dock = DockStyle.Fill;
        editor.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        editor.Margin = new Padding(0, 3, 0, 0);

        var detail = CreateLabel($"{description}  {valueHint}", 8.5F, FontStyle.Regular, SecondaryTextColor);
        detail.TextAlign = ContentAlignment.MiddleLeft;
        detail.Dock = DockStyle.Fill;

        layout.Controls.Add(label, 0, row);
        layout.Controls.Add(editor, 1, row);
        layout.Controls.Add(detail, 2, row);
    }

    private static ListView CreateReadOnlyListView(params string[] columns)
    {
        var listView = new ListView
        {
            Dock = DockStyle.Fill,
            BackColor = ElevatedSurfaceColor,
            ForeColor = PrimaryTextColor,
            BorderStyle = BorderStyle.None,
            FullRowSelect = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            HideSelection = false,
            View = View.Details
        };

        foreach (var column in columns)
        {
            listView.Columns.Add(column, 132);
        }

        return listView;
    }

    private void ConfigureConnectionListView()
    {
        _connectionListView.Dock = DockStyle.Fill;
        _connectionListView.BackColor = ElevatedSurfaceColor;
        _connectionListView.ForeColor = PrimaryTextColor;
        _connectionListView.BorderStyle = BorderStyle.None;
        _connectionListView.FullRowSelect = true;
        _connectionListView.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _connectionListView.HideSelection = false;
        _connectionListView.MultiSelect = false;
        _connectionListView.View = View.Details;
        _connectionListView.Columns.Add("开始时间", 102);
        _connectionListView.Columns.Add("进程", 146);
        _connectionListView.Columns.Add("进程路径", 220);
        _connectionListView.Columns.Add("协议", 64);
        _connectionListView.Columns.Add("来源", 156);
        _connectionListView.Columns.Add("目标", 236);
        _connectionListView.Columns.Add("命中规则", 180);
        _connectionListView.Columns.Add("代理链", 170);
        _connectionListView.Columns.Add("上传", 96, HorizontalAlignment.Right);
        _connectionListView.Columns.Add("下载", 96, HorizontalAlignment.Right);
        _connectionListView.MouseDown += ConnectionListView_MouseDown;
        _connectionListView.ContextMenuStrip = CreateConnectionContextMenu();
    }

    private ContextMenuStrip CreateConnectionContextMenu()
    {
        var menu = new ContextMenuStrip
        {
            BackColor = ElevatedSurfaceColor,
            ForeColor = PrimaryTextColor
        };
        var copyDestination = new ToolStripMenuItem("复制目标地址");
        copyDestination.Click += (_, _) => CopySelectedConnectionValue(item => item.Destination);
        var copyProcessPath = new ToolStripMenuItem("复制进程路径");
        copyProcessPath.Click += (_, _) => CopySelectedConnectionValue(item => item.ProcessPath);
        var closeConnection = new ToolStripMenuItem("关闭此连接");
        closeConnection.Click += async (_, _) => await CloseSelectedConnectionAsync();

        menu.Items.AddRange([copyDestination, copyProcessPath, new ToolStripSeparator(), closeConnection]);
        return menu;
    }

    private static TabPage CreateTabPage(string title)
    {
        return new TabPage(title)
        {
            BackColor = SurfaceColor,
            ForeColor = PrimaryTextColor,
            Padding = Padding.Empty
        };
    }

    private static Label CreateLabel(string text, float size, FontStyle style, Color color, Padding? margin = null)
    {
        return new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", size, style, GraphicsUnit.Point),
            ForeColor = color,
            Margin = margin ?? Padding.Empty,
            Text = text
        };
    }

    private static Button CreateButton(string text, Color backColor, Color foreColor)
    {
        var button = new Button { Text = text };
        ConfigureButton(button, backColor, foreColor);
        return button;
    }

    private static void ConfigureButton(Button button, Color backColor, Color foreColor)
    {
        button.AutoSize = true;
        button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        button.BackColor = backColor;
        button.Cursor = Cursors.Hand;
        button.FlatAppearance.BorderColor = BorderColor;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(backColor, 0.12F);
        button.FlatAppearance.MouseOverBackColor = ControlPaint.Light(backColor, 0.08F);
        button.FlatStyle = FlatStyle.Flat;
        button.ForeColor = foreColor;
        button.Margin = new Padding(0, 0, 8, 0);
        button.Padding = new Padding(12, 5, 12, 5);
        button.UseVisualStyleBackColor = false;
    }

    private static void ConfigureTextBox(TextBox textBox)
    {
        textBox.BackColor = ElevatedSurfaceColor;
        textBox.BorderStyle = BorderStyle.FixedSingle;
        textBox.ForeColor = PrimaryTextColor;
        textBox.Margin = new Padding(0);
    }

    private static void ConfigureNumericUpDown(NumericUpDown numericUpDown, int minimum, int maximum)
    {
        numericUpDown.BackColor = ElevatedSurfaceColor;
        numericUpDown.BorderStyle = BorderStyle.FixedSingle;
        numericUpDown.ForeColor = PrimaryTextColor;
        numericUpDown.Minimum = minimum;
        numericUpDown.Maximum = maximum;
        numericUpDown.Width = 140;
    }

    private static void ConfigureComboBox(ComboBox comboBox)
    {
        comboBox.BackColor = ElevatedSurfaceColor;
        comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        comboBox.FlatStyle = FlatStyle.Flat;
        comboBox.ForeColor = PrimaryTextColor;
        comboBox.Width = 220;
    }

    private static void ConfigureCheckBox(CheckBox checkBox)
    {
        checkBox.AutoSize = true;
        checkBox.ForeColor = PrimaryTextColor;
        checkBox.Margin = new Padding(0, 9, 0, 0);
    }

    private static Control CreateStatusGroup(string caption, Label valueLabel, string value, Color valueColor)
    {
        var group = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = StatusItemColor,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(6, 0, 0, 0),
            Padding = new Padding(10, 6, 8, 6)
        };
        group.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        group.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var captionLabel = CreateLabel(caption, 8.5F, FontStyle.Bold, StatusCaptionColor);
        captionLabel.AutoSize = false;
        captionLabel.Dock = DockStyle.Fill;
        captionLabel.TextAlign = ContentAlignment.MiddleLeft;
        valueLabel.AutoSize = false;
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.AutoEllipsis = true;
        valueLabel.TextAlign = ContentAlignment.MiddleLeft;
        valueLabel.Font = new Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point);
        valueLabel.ForeColor = valueColor;
        valueLabel.Text = value;

        group.Controls.Add(captionLabel, 0, 0);
        group.Controls.Add(valueLabel, 0, 1);
        return group;
    }

    private async void MainForm_Shown(object? sender, EventArgs e)
    {
        try
        {
            var loadResult = await _settingsManager.LoadAsync(CancellationToken.None);
            _settings = loadResult.Settings;
            ApplySettingsToControls();

            if (loadResult.RecoveredFromInvalidFile)
            {
                SetWorkspaceHint("设置文件已损坏，已保留原文件并恢复为默认设置。", WarningColor);
            }

            await RefreshProcessesAsync();
        }
        catch (Exception exception)
        {
            SetWorkspaceHint($"初始化失败：{exception.Message}", WarningColor);
        }
    }

    private async Task RefreshProcessesAsync()
    {
        if (_isRefreshing || IsDisposed)
        {
            return;
        }

        _isRefreshing = true;
        _refreshProcessesButton.Enabled = false;
        _refreshPulseTimer.Start();
        SetWorkspaceHint("正在刷新 Windows 进程…", AccentColor);

        _processRefreshCancellationTokenSource?.Cancel();
        _processRefreshCancellationTokenSource?.Dispose();
        _processRefreshCancellationTokenSource = new CancellationTokenSource();

        try
        {
            var processes = await _processManager.GetProcessesAsync(
                _onlyWindowedCheckBox.Checked,
                _processRefreshCancellationTokenSource.Token);

            var selectionRules = _hasInitializedProcessSelections
                ? _processSelectionService.CreateRules(_processes)
                : _settings.RestorePreviousRules
                    ? _settings.SavedRules
                    : [];

            _processes = processes.ToList();
            _processSelectionService.RestoreSelections(_processes, selectionRules);
            _hasInitializedProcessSelections = true;
            ClearProcessImageCache();
            ApplyProcessFilter();
            SetWorkspaceHint($"已读取 {_processes.Count} 个进程。勾选的进程将在启动抓包时进入 Burp。", SecondaryTextColor);
        }
        catch (OperationCanceledException)
        {
            SetWorkspaceHint("进程刷新已取消。", SecondaryTextColor);
        }
        catch (Exception exception)
        {
            SetWorkspaceHint($"无法刷新进程：{exception.Message}", WarningColor);
        }
        finally
        {
            _isRefreshing = false;
            _refreshProcessesButton.Enabled = true;
            _refreshPulseTimer.Stop();
        }
    }

    private void ApplyProcessFilter()
    {
        if (IsDisposed)
        {
            return;
        }

        var searchTerm = _processSearchTextBox.Text.Trim();
        var visibleProcesses = _processes
            .Where(process => MatchesSearch(process, searchTerm))
            .ToArray();

        _bindingProcessList = true;
        _processListView.BeginUpdate();

        try
        {
            _processListView.Items.Clear();

            foreach (var process in visibleProcesses)
            {
                var item = new ListViewItem(process.ProcessName)
                {
                    Checked = process.IsSelected,
                    ImageKey = GetProcessImageKey(process),
                    Tag = process,
                    UseItemStyleForSubItems = false
                };
                item.SubItems.Add(process.ProcessId.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(process.IsAccessible ? process.ExecutablePath : "无权限读取");
                item.SubItems.Add(process.MatchType == ProcessRuleMatchType.Path ? "路径" : "名称");
                item.SubItems.Add(process.IsSelected ? "已选择" : "未选择");

                if (!process.IsAccessible)
                {
                    item.SubItems[2].ForeColor = WarningColor;
                    item.SubItems[3].ForeColor = WarningColor;
                }

                _processListView.Items.Add(item);
            }
        }
        finally
        {
            _processListView.EndUpdate();
            _bindingProcessList = false;
        }

        _processCountLabel.Text = $"显示 {visibleProcesses.Length} / {_processes.Count}";
    }

    private static bool MatchesSearch(ProcessItem process, string searchTerm)
    {
        return string.IsNullOrWhiteSpace(searchTerm) ||
            process.ProcessName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
            process.ExecutablePath.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
            process.ProcessId.ToString(CultureInfo.InvariantCulture).Contains(searchTerm, StringComparison.Ordinal);
    }

    private string GetProcessImageKey(ProcessItem process)
    {
        var imageKey = process.ProcessId.ToString(CultureInfo.InvariantCulture);
        if (_processImages.Images.ContainsKey(imageKey))
        {
            return imageKey;
        }

        using var icon = _processIconProvider.GetIcon(process.ExecutablePath);
        var image = icon.ToBitmap();
        _ownedProcessImages.Add(image);
        _processImages.Images.Add(imageKey, image);
        return imageKey;
    }

    private void ClearProcessImageCache()
    {
        _processListView.Items.Clear();
        _processImages.Images.Clear();

        foreach (var image in _ownedProcessImages)
        {
            image.Dispose();
        }

        _ownedProcessImages.Clear();
    }

    private void ProcessListView_ItemChecked(object? sender, ItemCheckedEventArgs e)
    {
        if (_bindingProcessList || e.Item.Tag is not ProcessItem process)
        {
            return;
        }

        process.IsSelected = e.Item.Checked;
        if (!process.IsAccessible)
        {
            process.MatchType = ProcessRuleMatchType.Name;
        }

        BeginInvoke(() =>
        {
            if (!IsDisposed && e.Item.Index >= 0 && e.Item.SubItems.Count >= 5)
            {
                e.Item.SubItems[3].Text = process.MatchType == ProcessRuleMatchType.Path ? "路径" : "名称";
                e.Item.SubItems[4].Text = process.IsSelected ? "已选择" : "未选择";
            }
        });
    }

    private void ProcessListView_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right)
        {
            return;
        }

        var hit = _processListView.HitTest(e.Location);
        if (hit.Item is not null)
        {
            _processListView.SelectedItems.Clear();
            hit.Item.Selected = true;
        }
    }

    private void CopySelectedProcessValue(Func<ProcessItem, string> selector)
    {
        var process = GetSelectedProcess();
        if (process is null)
        {
            return;
        }

        var value = selector(process);
        if (!string.IsNullOrWhiteSpace(value))
        {
            Clipboard.SetText(value);
            SetWorkspaceHint("已复制到剪贴板。", SecondaryTextColor);
        }
    }

    private void SetSelectedProcessMatchType(ProcessRuleMatchType matchType)
    {
        var process = GetSelectedProcess();
        if (process is null)
        {
            return;
        }

        if (matchType == ProcessRuleMatchType.Path && !process.IsAccessible)
        {
            SetWorkspaceHint("该进程的完整路径不可读，无法使用路径匹配。", WarningColor);
            return;
        }

        process.MatchType = matchType;
        ApplyProcessFilter();
    }

    private ProcessItem? GetSelectedProcess()
    {
        return _processListView.SelectedItems.Count == 1
            ? _processListView.SelectedItems[0].Tag as ProcessItem
            : null;
    }

    private async Task StartCaptureAsync()
    {
        if (_applicationController.State != AppRunState.Stopped)
        {
            SetWorkspaceHint("当前状态不能启动新的抓包会话。", WarningColor);
            return;
        }

        CaptureSettingsFromControls();
        var rules = _processSelectionService.CreateRules(_processes).ToArray();
        await SaveSettingsAsync(showSuccess: false);

        try
        {
            var result = await _applicationController.StartAsync(_settings, rules, CancellationToken.None);
            if (result.Started && !string.IsNullOrWhiteSpace(result.Version))
            {
                _activeCoreVersion = result.Version;
                ApplyRunState(_applicationController.State, message: null);
            }

            if (!result.Started && !string.IsNullOrWhiteSpace(result.ErrorMessage))
            {
                SetWorkspaceHint(result.ErrorMessage, ErrorColor);
            }
        }
        catch (OperationCanceledException)
        {
            SetWorkspaceHint("启动抓包已取消。", WarningColor);
        }
        catch (Exception exception)
        {
            SetWorkspaceHint($"启动抓包失败：{exception.Message}", ErrorColor);
        }
    }

    private async Task StopCaptureAsync()
    {
        try
        {
            var result = await _applicationController.StopAsync(CancellationToken.None);
            if (result.Warnings.Count > 0)
            {
                SetWorkspaceHint($"Mihomo 已停止，但有 {result.Warnings.Count} 项关闭警告。", WarningColor);
            }
        }
        catch (Exception exception)
        {
            SetWorkspaceHint($"停止抓包失败：{exception.Message}", ErrorColor);
        }
    }

    private async Task ApplyRulesAsync()
    {
        CaptureSettingsFromControls();
        var rules = _processSelectionService.CreateRules(_processes).ToArray();
        await SaveSettingsAsync(showSuccess: false);

        if (_applicationController.State != AppRunState.Running)
        {
            SetWorkspaceHint("设置和规则已保存；启动抓包后会自动生效。", SecondaryTextColor);
            return;
        }

        try
        {
            await _applicationController.ApplyRulesAsync(_settings, rules, CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            SetWorkspaceHint("应用进程规则已取消。", WarningColor);
        }
        catch (Exception exception)
        {
            SetWorkspaceHint($"应用进程规则失败：{exception.Message}", ErrorColor);
        }
    }

    private async Task CloseAllConnectionsAsync()
    {
        if (_applicationController.State != AppRunState.Running)
        {
            SetWorkspaceHint("Mihomo 未运行，无法关闭连接。", WarningColor);
            return;
        }

        try
        {
            await _applicationController.CloseAllConnectionsAsync(CancellationToken.None);
            SetWorkspaceHint("已请求关闭全部活动连接。", SecondaryTextColor);
        }
        catch (Exception exception)
        {
            SetWorkspaceHint($"关闭连接失败：{exception.Message}", ErrorColor);
        }
    }

    private async Task RepairNetworkAsync()
    {
        if (_applicationController.State is not AppRunState.Stopped and not AppRunState.Faulted)
        {
            SetWorkspaceHint("请先停止当前抓包会话，再修复网络。", WarningColor);
            return;
        }

        var confirmation = MessageBox.Show(
            "修复仅会结束 PID、启动时间和可执行路径均匹配的 ProcessToBurp 残留 Core，随后短暂加载 tun.enable=false 的安全配置。\n\n不会执行 route -f、IP 栈重置或防火墙重置。\n\n选择“是”同时刷新 DNS 缓存；选择“否”跳过该可选操作。",
            "修复网络",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button3);
        if (confirmation == DialogResult.Cancel)
        {
            return;
        }

        CaptureSettingsFromControls();
        await SaveSettingsAsync(showSuccess: false);

        try
        {
            var result = await _applicationController.RepairNetworkAsync(
                _settings,
                flushDns: confirmation == DialogResult.Yes,
                CancellationToken.None);
            if (result.Warnings.Count == 0)
            {
                SetWorkspaceHint("网络修复已完成。", AccentColor);
                return;
            }

            SetWorkspaceHint("网络修复完成，但有提示需要检查。", WarningColor);
            MessageBox.Show(
                string.Join(Environment.NewLine, result.Warnings),
                "网络修复提示",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
        catch (OperationCanceledException)
        {
            SetWorkspaceHint("网络修复已取消。", WarningColor);
        }
        catch (Exception exception)
        {
            SetWorkspaceHint($"网络修复失败：{exception.Message}", ErrorColor);
        }
    }

    private async Task CloseSelectedConnectionAsync()
    {
        var connection = GetSelectedConnection();
        if (connection is null)
        {
            return;
        }

        if (_applicationController.State != AppRunState.Running)
        {
            SetWorkspaceHint("Mihomo 未运行，无法关闭连接。", WarningColor);
            return;
        }

        try
        {
            await _applicationController.CloseConnectionAsync(connection.Id, CancellationToken.None);
            SetWorkspaceHint("已请求关闭所选连接。", SecondaryTextColor);
        }
        catch (Exception exception)
        {
            SetWorkspaceHint($"关闭连接失败：{exception.Message}", ErrorColor);
        }
    }

    private void ConnectionListView_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right)
        {
            return;
        }

        var hit = _connectionListView.HitTest(e.Location);
        if (hit.Item is not null)
        {
            _connectionListView.SelectedItems.Clear();
            hit.Item.Selected = true;
        }
    }

    private ConnectionViewItem? GetSelectedConnection()
    {
        return _connectionListView.SelectedItems.Count == 1
            ? _connectionListView.SelectedItems[0].Tag as ConnectionViewItem
            : null;
    }

    private void CopySelectedConnectionValue(Func<ConnectionViewItem, string> selector)
    {
        var connection = GetSelectedConnection();
        if (connection is null)
        {
            return;
        }

        var value = selector(connection);
        if (!string.IsNullOrWhiteSpace(value))
        {
            Clipboard.SetText(value);
            SetWorkspaceHint("已复制到剪贴板。", SecondaryTextColor);
        }
    }

    private void ApplicationController_StateChanged(object? sender, AppRunStateChangedEventArgs e)
    {
        InvokeOnUi(() => ApplyRunState(e.CurrentState, e.Message));
    }

    private void ApplicationController_ConnectionsUpdated(object? sender, MihomoConnectionsUpdatedEventArgs e)
    {
        InvokeOnUi(() => UpdateConnectionList(e));
    }

    private void ApplicationController_TrafficUpdated(object? sender, MihomoTrafficUpdatedEventArgs e)
    {
        InvokeOnUi(() =>
        {
            _trafficStateValue.Text = $"↑ {FormatRate(e.UploadBytesPerSecond)}  ↓ {FormatRate(e.DownloadBytesPerSecond)}";
            _trafficStateValue.ForeColor = AccentColor;
        });
    }

    private void ApplicationController_LogsUpdated(object? sender, MihomoLogsUpdatedEventArgs e)
    {
        InvokeOnUi(() => AppendLogs(e));
    }

    private void InvokeOnUi(Action action)
    {
        if (IsDisposed || Disposing || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke(action);
        }
        catch (InvalidOperationException)
        {
            // The form can be disposed between the state check and BeginInvoke.
        }
    }

    private void ApplyRunState(AppRunState state, string? message)
    {
        _trayIconManager.UpdateState(state, message);
        _startCaptureButton.Enabled = state == AppRunState.Stopped;
        _stopCaptureButton.Enabled = state is AppRunState.Running or AppRunState.Faulted;
        _applyRulesButton.Enabled = state == AppRunState.Running;
        _repairNetworkButton.Enabled = state is AppRunState.Stopped or AppRunState.Faulted;
        _clearConnectionsButton.Enabled = state == AppRunState.Running;

        switch (state)
        {
            case AppRunState.Stopped:
                _activeCoreVersion = null;
                SetStatusValues("未启动", StatusInactiveColor, "未就绪", StatusInactiveColor, "未开启", StatusInactiveColor);
                SetBurpStatus($"{GetConfiguredBurpEndpoint()} 未验证", StatusInactiveColor);
                _trafficStateValue.Text = "↑ —  ↓ —";
                _trafficStateValue.ForeColor = StatusInactiveColor;
                _connectionListView.Items.Clear();
                _connectionsHeaderLabel.Text = "活动连接会在 Mihomo 启动后显示。";
                break;
            case AppRunState.Running:
                SetStatusValues(
                    "运行中",
                    AccentColor,
                    string.IsNullOrWhiteSpace(_activeCoreVersion) ? "运行中" : _activeCoreVersion,
                    AccentColor,
                    "已开启",
                    AccentColor);
                SetBurpStatus($"{GetConfiguredBurpEndpoint()} 可用", AccentColor);
                break;
            case AppRunState.Faulted:
                SetStatusValues("异常", ErrorColor, "异常", ErrorColor, "需检查", WarningColor);
                SetBurpStatus($"{GetConfiguredBurpEndpoint()} 需检查", WarningColor);
                _trafficStateValue.ForeColor = ErrorColor;
                break;
            case AppRunState.Stopping:
                SetStatusValues("停止中", WarningColor, "停止中", WarningColor, "关闭中", WarningColor);
                SetBurpStatus($"{GetConfiguredBurpEndpoint()} 保留", StatusInactiveColor);
                break;
            default:
                SetStatusValues("启动中", WarningColor, "准备中", WarningColor, "等待中", WarningColor);
                SetBurpStatus(
                    state == AppRunState.Preparing
                        ? $"{GetConfiguredBurpEndpoint()} 验证中"
                        : $"{GetConfiguredBurpEndpoint()} 可用",
                    WarningColor);
                break;
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            SetWorkspaceHint(message, state == AppRunState.Faulted ? ErrorColor : state == AppRunState.Stopped ? SecondaryTextColor : WarningColor);
        }
    }

    private void SetStatusValues(
        string coreText,
        Color coreColor,
        string mihomoText,
        Color mihomoColor,
        string tunText,
        Color tunColor)
    {
        _coreStateValue.Text = coreText;
        _coreStateValue.ForeColor = coreColor;
        _mihomoStateValue.Text = mihomoText;
        _mihomoStateValue.ForeColor = mihomoColor;
        _tunStateValue.Text = tunText;
        _tunStateValue.ForeColor = tunColor;
    }

    private void SetBurpStatus(string text, Color color)
    {
        var separatorIndex = text.LastIndexOf(' ');
        _burpStateValue.Text = separatorIndex >= 0 ? text[(separatorIndex + 1)..] : text;
        _burpStateValue.ForeColor = color;
        _toolTip.SetToolTip(_burpStateValue, text);
    }

    private string GetConfiguredBurpEndpoint()
    {
        var host = string.IsNullOrWhiteSpace(_burpHostTextBox.Text)
            ? _settings.BurpHost
            : _burpHostTextBox.Text.Trim();
        var port = _burpPortNumeric.Value is < 1 or > 65535
            ? _settings.BurpPort
            : decimal.ToInt32(_burpPortNumeric.Value);
        return $"{host}:{port}";
    }

    private void UpdateConnectionList(MihomoConnectionsUpdatedEventArgs update)
    {
        _connectionListView.BeginUpdate();

        try
        {
            _connectionListView.Items.Clear();

            foreach (var connection in update.Connections)
            {
                var item = new ListViewItem(FormatConnectionTime(connection.StartTime))
                {
                    Tag = connection
                };
                item.SubItems.Add(string.IsNullOrWhiteSpace(connection.ProcessName) ? "未知进程" : connection.ProcessName);
                item.SubItems.Add(string.IsNullOrWhiteSpace(connection.ProcessPath) ? "—" : connection.ProcessPath);
                item.SubItems.Add(string.IsNullOrWhiteSpace(connection.Network) ? "—" : connection.Network);
                item.SubItems.Add(string.IsNullOrWhiteSpace(connection.Source) ? "—" : connection.Source);
                item.SubItems.Add(string.IsNullOrWhiteSpace(connection.Destination) ? "—" : connection.Destination);
                item.SubItems.Add(string.IsNullOrWhiteSpace(connection.Rule) ? "—" : connection.Rule);
                item.SubItems.Add(string.IsNullOrWhiteSpace(connection.ProxyChain) ? "—" : connection.ProxyChain);
                item.SubItems.Add(FormatBytes(connection.UploadBytes));
                item.SubItems.Add(FormatBytes(connection.DownloadBytes));
                _connectionListView.Items.Add(item);
            }
        }
        finally
        {
            _connectionListView.EndUpdate();
        }

        _connectionsHeaderLabel.Text = $"活动连接 {update.Connections.Count} · 累计 ↑ {FormatBytes(update.UploadTotal)}  ↓ {FormatBytes(update.DownloadTotal)} · 内存 {FormatBytes(update.MemoryBytes)}";
    }

    private void AppendLogs(MihomoLogsUpdatedEventArgs update)
    {
        if (update.Entries.Count == 0)
        {
            return;
        }

        const int maxLogCharacters = 200_000;
        if (_logTextBox.Text.StartsWith("等待 Mihomo Core", StringComparison.Ordinal))
        {
            _logTextBox.Clear();
        }

        var lines = new StringBuilder();
        foreach (var entry in update.Entries)
        {
            lines.Append('[')
                .Append(entry.Time)
                .Append("] [")
                .Append(entry.Level.ToUpperInvariant())
                .Append("] ")
                .AppendLine(entry.Message);
        }

        _logTextBox.AppendText(lines.ToString());
        if (_logTextBox.TextLength > maxLogCharacters)
        {
            _logTextBox.Text = _logTextBox.Text[^maxLogCharacters..];
        }

        _logTextBox.SelectionStart = _logTextBox.TextLength;
        _logTextBox.ScrollToCaret();
    }

    private static string FormatConnectionTime(DateTimeOffset value)
    {
        return value == default ? "—" : value.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture);
    }

    private static string FormatRate(long bytesPerSecond)
    {
        return $"{FormatBytes(bytesPerSecond)}/s";
    }

    private static string FormatBytes(long bytes)
    {
        var value = Math.Max(bytes, 0);
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var unitIndex = 0;
        var scaledValue = (double)value;

        while (scaledValue >= 1024 && unitIndex < units.Length - 1)
        {
            scaledValue /= 1024;
            unitIndex++;
        }

        return unitIndex == 0
            ? $"{value} {units[unitIndex]}"
            : $"{scaledValue:0.0} {units[unitIndex]}";
    }

    private void ApplySettingsToControls()
    {
        _burpHostTextBox.Text = _settings.BurpHost;
        _burpPortNumeric.Value = ClampToNumericRange(_settings.BurpPort, _burpPortNumeric);
        _controllerPortNumeric.Value = ClampToNumericRange(_settings.ControllerPort ?? 19090, _controllerPortNumeric);
        _autoSelectControllerPortCheckBox.Checked = _settings.AutoSelectControllerPort;
        _controllerPortNumeric.Enabled = !_settings.AutoSelectControllerPort;
        _tunStackComboBox.SelectedItem = _settings.TunStack;
        if (_tunStackComboBox.SelectedIndex < 0)
        {
            _tunStackComboBox.SelectedItem = "mixed";
        }

        _udpPolicyComboBox.SelectedItem = _settings.UdpPolicy;
        _enableIpv6CheckBox.Checked = _settings.EnableIpv6;
        _strictRouteCheckBox.Checked = _settings.StrictRoute;
        _enableSnifferCheckBox.Checked = _settings.EnableSniffer;
        _logLevelComboBox.SelectedItem = NormalizeLogLevel(_settings.LogLevel);
        _restorePreviousRulesCheckBox.Checked = _settings.RestorePreviousRules;
        _minimizeToTrayCheckBox.Checked = _settings.MinimizeToTray;
        _closeToTrayCheckBox.Checked = _settings.CloseToTray;
    }

    private async Task SaveSettingsAsync(bool showSuccess)
    {
        try
        {
            CaptureSettingsFromControls();
            _settings.SavedRules = _processSelectionService.CreateRules(_processes).ToList();
            await _settingsManager.SaveAsync(_settings, CancellationToken.None);

            if (showSuccess)
            {
                SetWorkspaceHint("设置和进程规则已保存。", AccentColor);
            }
        }
        catch (Exception exception)
        {
            SetWorkspaceHint($"无法保存设置：{exception.Message}", WarningColor);
        }
    }

    private void CaptureSettingsFromControls()
    {
        _settings.BurpHost = _burpHostTextBox.Text.Trim();
        _settings.BurpPort = decimal.ToInt32(_burpPortNumeric.Value);
        _settings.ControllerPort = _autoSelectControllerPortCheckBox.Checked
            ? null
            : decimal.ToInt32(_controllerPortNumeric.Value);
        _settings.AutoSelectControllerPort = _autoSelectControllerPortCheckBox.Checked;
        _settings.TunStack = _tunStackComboBox.SelectedItem?.ToString() ?? "mixed";
        _settings.UdpPolicy = _udpPolicyComboBox.SelectedItem is UdpPolicy udpPolicy
            ? udpPolicy
            : UdpPolicy.RejectForSelectedProcesses;
        _settings.EnableIpv6 = _enableIpv6CheckBox.Checked;
        _settings.StrictRoute = _strictRouteCheckBox.Checked;
        _settings.EnableSniffer = _enableSnifferCheckBox.Checked;
        _settings.LogLevel = NormalizeLogLevel(_logLevelComboBox.SelectedItem?.ToString());
        _settings.RestorePreviousRules = _restorePreviousRulesCheckBox.Checked;
        _settings.MinimizeToTray = _minimizeToTrayCheckBox.Checked;
        _settings.CloseToTray = _closeToTrayCheckBox.Checked;
    }

    private static string NormalizeLogLevel(string? logLevel)
    {
        return logLevel?.Trim().ToLowerInvariant() switch
        {
            "debug" => "debug",
            "info" => "info",
            "warning" => "warning",
            "error" => "error",
            _ => "info"
        };
    }

    private void SetWorkspaceHint(string text, Color color)
    {
        _workspaceHintLabel.Text = text;
        _workspaceHintLabel.ForeColor = color;
    }

    private void RefreshPulseTimer_Tick(object? sender, EventArgs e)
    {
        _pulseVisible = !_pulseVisible;
        _workspaceHintLabel.ForeColor = _pulseVisible ? AccentColor : SecondaryTextColor;
        _refreshProcessesButton.Text = _pulseVisible ? "正在刷新 ·" : "正在刷新";
    }

    private void WorkspaceTabs_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (sender is not TabControl tabs)
        {
            return;
        }

        var isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var background = isSelected ? ElevatedSurfaceColor : SurfaceColor;
        var foreground = isSelected ? AccentColor : SecondaryTextColor;

        using var backgroundBrush = new SolidBrush(background);
        using var textBrush = new SolidBrush(foreground);
        e.Graphics.FillRectangle(backgroundBrush, e.Bounds);
        e.Graphics.DrawString(tabs.TabPages[e.Index].Text, Font, textBrush, e.Bounds, new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        });
    }

    private void MainForm_Resize(object? sender, EventArgs e)
    {
        if (_allowClose || WindowState != FormWindowState.Minimized || !_minimizeToTrayCheckBox.Checked)
        {
            return;
        }

        HideToTray();
    }

    private void TrayIconManager_OpenRequested(object? sender, EventArgs e)
    {
        ShowMainWindow();
    }

    private async void TrayIconManager_StartRequested(object? sender, EventArgs e)
    {
        await StartCaptureAsync();
    }

    private async void TrayIconManager_StopRequested(object? sender, EventArgs e)
    {
        await StopCaptureAsync();
    }

    private void TrayIconManager_ExitRequested(object? sender, EventArgs e)
    {
        _exitRequested = true;
        Close();
    }

    private void HideToTray()
    {
        if (_isHiddenToTray || IsDisposed)
        {
            return;
        }

        _isHiddenToTray = true;
        Hide();
        _trayIconManager.ShowHiddenNotice();
    }

    private void ShowMainWindow()
    {
        if (IsDisposed)
        {
            return;
        }

        _isHiddenToTray = false;
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }

        Show();
        Activate();
        BringToFront();
    }

    private async void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_allowClose)
        {
            return;
        }

        if (!_exitRequested && e.CloseReason == CloseReason.UserClosing && _closeToTrayCheckBox.Checked)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }

        e.Cancel = true;
        _allowClose = true;
        _processRefreshCancellationTokenSource?.Cancel();
        await SaveSettingsAsync(showSuccess: false);

        try
        {
            if (!_controllerDisposed)
            {
                await _applicationController.DisposeAsync();
                _controllerDisposed = true;
            }
        }
        catch (Exception exception)
        {
            SetWorkspaceHint($"关闭 Mihomo 时发生错误：{exception.Message}", WarningColor);
        }

        BeginInvoke(Close);
    }

    private static decimal ClampToNumericRange(int value, NumericUpDown numericUpDown)
    {
        return Math.Clamp((decimal)value, numericUpDown.Minimum, numericUpDown.Maximum);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _processRefreshCancellationTokenSource?.Cancel();
            _processRefreshCancellationTokenSource?.Dispose();
            _applicationController.StateChanged -= ApplicationController_StateChanged;
            _applicationController.ConnectionsUpdated -= ApplicationController_ConnectionsUpdated;
            _applicationController.TrafficUpdated -= ApplicationController_TrafficUpdated;
            _applicationController.LogsUpdated -= ApplicationController_LogsUpdated;
            _trayIconManager.OpenRequested -= TrayIconManager_OpenRequested;
            _trayIconManager.StartRequested -= TrayIconManager_StartRequested;
            _trayIconManager.StopRequested -= TrayIconManager_StopRequested;
            _trayIconManager.ExitRequested -= TrayIconManager_ExitRequested;
            _trayIconManager.Dispose();
            _refreshPulseTimer.Dispose();
            ClearProcessImageCache();
            _donationQrImage?.Dispose();
            _processImages.Dispose();
            _toolTip.Dispose();
            _settingsManager.Dispose();
        }

        base.Dispose(disposing);
    }
}
