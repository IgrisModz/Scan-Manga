using Microsoft.Extensions.Logging;
using Scan_Manga.Controls;
using Scan_Manga.ViewModels;

namespace Scan_Manga.Pages;

sealed partial class WebViewNavigationController : IDisposable
{
	readonly CustomWebView webView;
	readonly MainViewModel viewModel;
	readonly Action<string> onNavigationCommitted;
	readonly ILogger<WebViewNavigationController> logger;
	bool isActive;
	bool disposed;

	public WebViewNavigationController(
		CustomWebView webView,
		MainViewModel viewModel,
		Action<string> onNavigationCommitted,
		ILogger<WebViewNavigationController> logger)
	{
		this.webView = webView ?? throw new ArgumentNullException(nameof(webView));
		this.viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
		this.onNavigationCommitted = onNavigationCommitted ?? throw new ArgumentNullException(nameof(onNavigationCommitted));
		this.logger = logger ?? throw new ArgumentNullException(nameof(logger));

		this.webView.Navigated += OnWebViewNavigated;
		this.webView.HttpErrorOccurred += OnHttpErrorOccurred;
		Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
		this.viewModel.RefreshRequested += OnRefreshRequested;
	}

	public void Activate() => isActive = true;

	public void Deactivate() => isActive = false;

	public void Reload() => webView.ReloadPage();

	public async Task InjectVisitedLinksAsync()
	{
		if (viewModel.CurrentUrl is null)
		{
			return;
		}

		try
		{
			var script = await viewModel.CreatePageScriptAsync().ConfigureAwait(true);
			await webView.EvaluateJavaScriptAsync(script).ConfigureAwait(true);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Failed to inject the visited-links script into the WebView.");
		}
	}

	void OnHttpErrorOccurred(object? sender, WebViewErrorEventArgs e)
	{
		viewModel.SetHttpError(e.Title, e.Message);
	}

	void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
	{
		if (isActive && e.NetworkAccess == NetworkAccess.Internet && viewModel.IsOffline)
		{
			Reload();
		}
	}

	void OnRefreshRequested(object? sender, EventArgs e) => Reload();

	async void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
	{
		viewModel.IsRefreshing = false;

		try
		{
			if (!isActive)
			{
				return;
			}

			if (webView.HasError)
			{
				viewModel.IsOffline = true;
				return;
			}

			if (string.IsNullOrEmpty(e.Url))
			{
				return;
			}

			viewModel.IsOffline = false;
			onNavigationCommitted(e.Url);

			var script = await viewModel.RecordNavigationAsync(e.Url).ConfigureAwait(true);
			await webView.EvaluateJavaScriptAsync(script).ConfigureAwait(true);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "An error occurred while processing WebView navigation.");
		}
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}

		webView.Navigated -= OnWebViewNavigated;
		webView.HttpErrorOccurred -= OnHttpErrorOccurred;
		Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;
		viewModel.RefreshRequested -= OnRefreshRequested;
		disposed = true;
	}
}
