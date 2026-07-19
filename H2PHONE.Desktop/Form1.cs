using H2PHONE.Desktop.Services;
using Microsoft.Web.WebView2.WinForms;

namespace H2PHONE.Desktop;

public partial class Form1 : Form
{
    private readonly ServerProcessService _serverService = new();
    private readonly WebProcessService _webService = new();

    private readonly WebView2 _webView = new();
    private readonly CancellationTokenSource _shutdownCts = new();

    public Form1()
    {
        InitializeComponent();

        Text = "H2PHONE";
        WindowState = FormWindowState.Maximized;
        StartPosition = FormStartPosition.CenterScreen;

        _webView.Dock = DockStyle.Fill;
        Controls.Add(_webView);

        Shown += Form1_Shown;
        FormClosing += Form1_FormClosing;
    }

    private async void Form1_Shown(
        object? sender,
        EventArgs eventArgs)
    {
        try
        {
            Text = "H2PHONE - Đang khởi động Server...";

            await _serverService.StartAsync(
                _shutdownCts.Token
            );

            Text = "H2PHONE - Đang khởi động giao diện Web...";

            await _webService.StartAsync(
                _shutdownCts.Token
            );

            Text = "H2PHONE - Đang tải giao diện...";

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

            _webView.Source = new Uri(
                WebProcessService.WebUrl
            );

            Text = "H2PHONE";
        }
        catch (OperationCanceledException)
        {
            // App đang đóng, không cần hiển thị lỗi.
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                exception.Message,
                "Không thể khởi động H2PHONE",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );

            Close();
        }
    }

    private void Form1_FormClosing(
        object? sender,
        FormClosingEventArgs eventArgs)
    {
        _shutdownCts.Cancel();

        _webService.Dispose();
        _serverService.Dispose();
        _shutdownCts.Dispose();
    }
}