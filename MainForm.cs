using Microsoft.Web.WebView2.WinForms;

namespace VibeShootoutGemini;

public class MainForm : Form
{
    private readonly WebView2 _webView = new();
    private readonly string? _initialUrl;

    public MainForm(string? initialUrl = null)
    {
        _initialUrl = initialUrl;
        Text = ".NET 8 Git Diff Reviewer";
        Width = 1100;
        Height = 800;
        StartPosition = FormStartPosition.CenterScreen;
        _webView.Dock = DockStyle.Fill;
        Controls.Add(_webView);
        Load += async (_, _) =>
        {
            await InitializeWebViewAsync();
            if (!string.IsNullOrWhiteSpace(_initialUrl))
            {
                _webView.Source = new Uri(_initialUrl);
            }
        };
    }

    public async Task NavigateToAsync(string url)
    {
        await InitializeWebViewAsync();
        _webView.Source = new Uri(url);
    }

    private async Task InitializeWebViewAsync()
    {
        if (_webView.CoreWebView2 != null) return;
        await _webView.EnsureCoreWebView2Async();
    }
}
