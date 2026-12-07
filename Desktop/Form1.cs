using H2.Desktop.Services;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Text.Json;


namespace H2.Desktop;

public partial class Form1 : Form
{
    private readonly ServerProcessService _serverService = new();
    private readonly WebProcessService _webService = new();

    private readonly WebView2 _webView = new();
    private readonly CancellationTokenSource _shutdownCts = new();
    private readonly Panel _loadingPanel = new();
    private readonly Label _loadingStatusLabel = new();
    private readonly Image _loadingLogo;
    private bool _closeConfirmed;
    private bool _closeCheckInProgress;
    private bool _resourcesDisposed;

    public Form1()
    {
        InitializeComponent();

        _loadingLogo = Image.FromFile(
            Path.Combine(AppContext.BaseDirectory, "meo.png")
        );

        Text = "H2PHONE";
        WindowState = FormWindowState.Maximized;
        StartPosition = FormStartPosition.CenterScreen;

        _webView.Dock = DockStyle.Fill;
        Controls.Add(_webView);

        InitializeLoadingView();

        Shown += Form1_Shown;
        FormClosing += Form1_FormClosing;
    }
    private static bool IsWebView2RuntimeInstalled()
    {
        try
        {
            string version =
                CoreWebView2Environment.GetAvailableBrowserVersionString();

            return !string.IsNullOrWhiteSpace(version);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            return false;
        }
    }

    private void InitializeLoadingView()
    {
        _loadingPanel.Dock = DockStyle.Fill;
        _loadingPanel.BackColor = Color.FromArgb(245, 247, 251);

        TableLayoutPanel loadingLayout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            BackColor = Color.Transparent
        };

        loadingLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        loadingLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        loadingLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        loadingLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        loadingLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        loadingLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        PictureBox logoPictureBox = new()
        {
            Anchor = AnchorStyles.None,
            Width = 140,
            Height = 140,
            Image = _loadingLogo,
            SizeMode = PictureBoxSizeMode.Zoom,
            Margin = new Padding(0, 0, 0, 16)
        };

        Label titleLabel = new()
        {
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Font = new Font("Segoe UI", 22, FontStyle.Bold),
            ForeColor = Color.FromArgb(35, 80, 219),
            Margin = new Padding(0, 0, 0, 12),
            Text = "H2PHONE"
        };

        _loadingStatusLabel.AutoSize = true;
        _loadingStatusLabel.Anchor = AnchorStyles.None;
        _loadingStatusLabel.Font = new Font("Segoe UI", 10);
        _loadingStatusLabel.ForeColor = Color.FromArgb(71, 85, 105);
        _loadingStatusLabel.Margin = new Padding(0, 0, 0, 16);
        _loadingStatusLabel.Text = "Đang khởi động...";

        LoadingSpinner spinner = new()
        {
            Anchor = AnchorStyles.None,
            Width = 34,
            Height = 34,
            Margin = new Padding(0)
        };

        loadingLayout.Controls.Add(logoPictureBox, 0, 1);
        loadingLayout.Controls.Add(titleLabel, 0, 2);
        loadingLayout.Controls.Add(_loadingStatusLabel, 0, 3);
        loadingLayout.Controls.Add(spinner, 0, 4);

        _loadingPanel.Controls.Add(loadingLayout);
        Controls.Add(_loadingPanel);
        _loadingPanel.BringToFront();
    }

    private void SetLoadingStatus(string status)
    {
        _loadingStatusLabel.Text = status;
    }

    private sealed class LoadingSpinner : Control
    {
        private readonly System.Windows.Forms.Timer _animationTimer = new()
        {
            Interval = 16
        };

        private int _startAngle;

        public LoadingSpinner()
        {
            SetStyle(
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true
            );

            BackColor = Color.Transparent;

            _animationTimer.Tick += (_, _) =>
            {
                _startAngle = (_startAngle + 7) % 360;
                Invalidate();
            };

            _animationTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs eventArgs)
        {
            base.OnPaint(eventArgs);

            eventArgs.Graphics.SmoothingMode =
                System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            eventArgs.Graphics.PixelOffsetMode =
                System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;

            const float strokeWidth = 4;
            RectangleF bounds = new(
                strokeWidth / 2,
                strokeWidth / 2,
                Width - strokeWidth,
                Height - strokeWidth
            );

            using Pen backgroundPen = new(
                Color.FromArgb(219, 234, 254),
                strokeWidth
            );

            using Pen activePen = new(
                Color.FromArgb(37, 99, 235),
                strokeWidth
            )
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round
            };

            eventArgs.Graphics.DrawEllipse(backgroundPen, bounds);
            eventArgs.Graphics.DrawArc(activePen, bounds, _startAngle, 255);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animationTimer.Stop();
                _animationTimer.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    private async void Form1_Shown(
        object? sender,
        EventArgs eventArgs)
    {
        try
        {
            SetLoadingStatus("Đang khởi động Server...");

            await _serverService.StartAsync(
                _shutdownCts.Token
            );

            SetLoadingStatus("Đang build giao diện Web...");

            await _webService.StartAsync(
                _shutdownCts.Token
            );

            SetLoadingStatus("Đang kiểm tra WebView2...");

            if (!IsWebView2RuntimeInstalled())
            {
                throw new InvalidOperationException(
                    "Máy chưa cài Microsoft Edge WebView2 Runtime."
                );
            }

            await _webView.EnsureCoreWebView2Async();

            if (_webView.CoreWebView2 is null)
            {
                throw new InvalidOperationException(
                    "Không thể khởi tạo WebView2."
                );
            }

            _webView.CoreWebView2.Settings.AreDevToolsEnabled = true;
            _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
            _webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
            _webView.CoreWebView2.WebMessageReceived += HandleWebMessageReceived;

            TaskCompletionSource<bool> navigationCompleted =
                new(TaskCreationOptions.RunContinuationsAsynchronously);

            void HandleNavigationCompleted(
                object? navigationSender,
                Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs navigationArgs)
            {
                if (navigationArgs.IsSuccess)
                {
                    navigationCompleted.TrySetResult(true);
                    return;
                }

                navigationCompleted.TrySetException(
                    new InvalidOperationException(
                        $"Không thể tải giao diện Web: {navigationArgs.WebErrorStatus}"
                    )
                );
            }

            _webView.NavigationCompleted += HandleNavigationCompleted;

            try
            {
                _webView.Source = new Uri(WebProcessService.WebUrl);

                await navigationCompleted.Task.WaitAsync(
                    TimeSpan.FromSeconds(30),
                    _shutdownCts.Token
                );
            }
            finally
            {
                _webView.NavigationCompleted -= HandleNavigationCompleted;
            }

            Text = "H2PHONE";
            _loadingPanel.Visible = false;
        }
        catch (OperationCanceledException)
        {
            // App đang đóng, không cần hiển thị lỗi.
        }
        catch (Exception exception)
        {
            SetLoadingStatus("Khởi động thất bại");

            MessageBox.Show(
                exception.Message,
                "Không thể khởi động H2PHONE",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );

            Close();
        }
    }

    private async void Form1_FormClosing(
        object? sender,
        FormClosingEventArgs eventArgs)
    {
        if (!_closeConfirmed && eventArgs.CloseReason == CloseReason.UserClosing)
        {
            eventArgs.Cancel = true;
            if (_closeCheckInProgress) return;

            _closeCheckInProgress = true;
            try
            {
                int? runningWorkflowCount = await _serverService
                    .GetRunningWorkflowCountAsync();

                if (runningWorkflowCount is null or > 0)
                {
                    string message = JsonSerializer.Serialize(new
                    {
                        type = "confirm-app-close",
                        runningWorkflowCount = runningWorkflowCount ?? -1
                    });
                    if (_webView.CoreWebView2 is null)
                    {
                        DialogResult result = MessageBox.Show(
                            "Không kiểm tra được workflow đang chạy. Tắt H2PHONE có thể dừng các workflow. Bạn vẫn muốn tắt?",
                            "Xác nhận tắt H2PHONE",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Warning
                        );
                        if (result == DialogResult.Yes)
                        {
                            await CloseApplicationAsync();
                        }
                        return;
                    }
                    _webView.CoreWebView2.PostWebMessageAsJson(message);
                    return;
                }

                await CloseApplicationAsync();
            }
            finally
            {
                _closeCheckInProgress = false;
            }
            return;
        }

        DisposeApplicationResources();
    }

    private void HandleWebMessageReceived(
        object? sender,
        CoreWebView2WebMessageReceivedEventArgs eventArgs)
    {
        try
        {
            using JsonDocument message = JsonDocument.Parse(
                eventArgs.WebMessageAsJson
            );

            if (!message.RootElement.TryGetProperty("type", out JsonElement type) ||
                type.GetString() != "app-close-confirmed")
            {
                return;
            }

            _ = CloseApplicationAsync();
        }
        catch (JsonException)
        {
            // Bỏ qua message không đúng định dạng từ nội dung WebView.
        }
    }

    private void DisposeApplicationResources()
    {
        if (_resourcesDisposed) return;
        _resourcesDisposed = true;

        _shutdownCts.Cancel();

        if (_webView.CoreWebView2 is not null)
        {
            _webView.CoreWebView2.WebMessageReceived -= HandleWebMessageReceived;
        }

        _webService.Dispose();
        _serverService.Dispose();
        _shutdownCts.Dispose();
        _loadingLogo.Dispose();
    }

    private async Task CloseApplicationAsync()
    {
        if (_resourcesDisposed) return;
        _resourcesDisposed = true;
        _closeConfirmed = true;

        Hide();
        _shutdownCts.Cancel();

        if (_webView.CoreWebView2 is not null)
        {
            _webView.CoreWebView2.WebMessageReceived -= HandleWebMessageReceived;
        }

        await Task.WhenAll(
            Task.Run(_webService.Dispose),
            Task.Run(_serverService.Dispose)
        );

        _shutdownCts.Dispose();
        _loadingLogo.Dispose();
        Close();
    }


}
