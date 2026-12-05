using MauiFullScreen;
using Plugin.DeviceCharging;
using Scan_Manga.Controls;
using Scan_Manga.ViewModels;

namespace Scan_Manga.Pages;

public partial class MainPage : PageBase, IDisposable
{
    readonly IChargingService chargingService;
    readonly MainViewModel viewModel;
    bool isFirstAppearance = true;
    bool isNavigating;
    CancellationTokenSource? fullScreenCts;
    bool disposed;

    public MainPage(IChargingService chargingService, MainViewModel viewModel)
    {
        this.chargingService = chargingService ?? throw new ArgumentNullException(nameof(chargingService));
        this.viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

        InitializeComponent();
        ConfigureWebViewContainer();

        this.chargingService.ChargingStateChanged += OnChargingChanged;
        MainWebView.Navigated += OnWebViewNavigated;
        MainWebView.HttpErrorOccurred += OnHttpErrorOccurred;
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
        this.viewModel.RefreshRequested += OnRefreshRequested;

        BindingContext = this.viewModel;
    }

    partial void ConfigureWebViewContainer();

    #region Lifecycle

    protected override void OnAppearing()
    {
        base.OnAppearing();
        isNavigating = false;
        var returning = !isFirstAppearance;

        if (isFirstAppearance)
        {
            isFirstAppearance = false;
            ApplyUserTheme();
            MainWebView.Source = viewModel.GetStartupUrl();
        }

        if (returning)
        {
            _ = InjectScriptWithVisitedLinksAsync();
        }
        UpdateKeepScreenOn(viewModel.CurrentUrl);

        if (viewModel.CurrentUrl is not null && Window is { } window)
        {
            if (window.Handler is not null)
            {
                ApplyFullScreen(window);
            }
            else
            {
                // The native window handler is attached after the Window is set; SetFullScreen requires it.
                void OnWindowHandlerChanged(object? sender, EventArgs e)
                {
                    if (sender is not Window w || w.Handler is null)
                    {
                        return;
                    }

                    w.HandlerChanged -= OnWindowHandlerChanged;
                    if (!isNavigating && viewModel.CurrentUrl is not null)
                    {
                        ApplyFullScreen(w);
                    }
                }

                window.HandlerChanged += OnWindowHandlerChanged;
            }
        }
    }

    void ApplyFullScreen(Window window, int attempt = 0)
    {
        fullScreenCts?.Cancel();
        var fullScreen = viewModel.ShouldEnableFullScreen(viewModel.CurrentUrl!);

        try
        {
            window.SetFullScreen(fullScreen);
            ApplySafeArea(fullScreen);
        }
        catch (InvalidOperationException) when (attempt < 5)
        {
            // Window.Handler can be set before the native window is attached (first Shell appearance); retry shortly.
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100), () =>
            {
                if (!isNavigating && viewModel.CurrentUrl is not null && Window is { } w)
                {
                    ApplyFullScreen(w, attempt + 1);
                }
            });
        }
        catch (InvalidOperationException ex)
        {
            System.Diagnostics.Trace.TraceError($"Full-screen transition error: {ex}");
        }
    }

    protected override void OnDisappearing()
    {
        isNavigating = true;
        fullScreenCts?.Cancel();
        DeviceDisplay.KeepScreenOn = false;

        base.OnDisappearing();
    }

    protected override async void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        fullScreenCts?.Cancel();

        if (Handler?.MauiContext is null || viewModel.CurrentUrl is null || isNavigating)
        {
            return;
        }

        var shouldBeFullScreen = viewModel.ShouldEnableFullScreen(viewModel.CurrentUrl);

        if (!shouldBeFullScreen)
        {
            Window?.DisableFullScreen();
            ApplySafeArea(false);
            return;
        }

        using var cancellation = new CancellationTokenSource();
        fullScreenCts = cancellation;

        try
        {
            await Task.Delay(80, cancellation.Token).ConfigureAwait(true);

            if (!isNavigating && !cancellation.IsCancellationRequested)
            {
                Window?.EnableFullScreen();
                ApplySafeArea(true);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError($"Full-screen transition error: {ex}");
        }
        finally
        {
            if (fullScreenCts == cancellation)
            {
                fullScreenCts = null;
            }
        }
    }

    #endregion

	#region WebView

	void OnHttpErrorOccurred(object? sender, WebViewErrorEventArgs e)
	{
		viewModel.SetHttpError(e.Title, e.Message);
	}

	void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
	{
		if (e.NetworkAccess == NetworkAccess.Internet && viewModel.IsOffline)
		{
			MainWebView.ReloadPage();
		}
	}

	async void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
	{
		viewModel.IsRefreshing = false;

		try
		{
			if (isNavigating)
			{
				return;
			}

			if (MainWebView.HasError)
			{
				viewModel.IsOffline = true;
				return;
			}

			if (string.IsNullOrEmpty(e.Url))
			{
				return;
			}

			viewModel.IsOffline = false;

			if (!isNavigating)
			{
				fullScreenCts?.Cancel();
				var enableFullScreen = viewModel.ShouldEnableFullScreen(e.Url);
				Window?.SetFullScreen(enableFullScreen);
				ApplySafeArea(enableFullScreen);
				UpdateKeepScreenOn(e.Url);
			}

			var script = await viewModel.RecordNavigationAsync(e.Url).ConfigureAwait(true);
			await MainWebView.EvaluateJavaScriptAsync(script).ConfigureAwait(true);
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"WebView navigation error: {ex}");
		}
	}

	#endregion

	#region JavaScript Injection

	async Task InjectScriptWithVisitedLinksAsync()
	{
		if (viewModel.CurrentUrl is null)
		{
			return;
		}

		try
		{
			var script = await viewModel.CreatePageScriptAsync().ConfigureAwait(true);
			await MainWebView.EvaluateJavaScriptAsync(script).ConfigureAwait(true);
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"JS Injection Error: {ex.Message}");
		}
	}

	#endregion

    #region Helpers

    void OnChargingChanged(object? _, bool isCharging)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (!isNavigating && !disposed)
            {
                UpdateKeepScreenOn(viewModel.CurrentUrl);
            }
        });
    }

    void UpdateKeepScreenOn(string? url)
    {
        DeviceDisplay.KeepScreenOn = viewModel.ShouldKeepScreenOn(url, chargingService.IsCharging);
    }

    void ApplyUserTheme() => Application.Current!.UserAppTheme = viewModel.AppTheme;

    void ApplySafeArea(bool isFullScreen)
    {
        SafeAreaEdges = isFullScreen ? SafeAreaEdges.None : SafeAreaEdges.Default;
    }

    #endregion

    #region UI Events

    void OnRefresh(object? sender, EventArgs e) => MainWebView.ReloadPage();

    void OnRefreshRequested(object? sender, EventArgs e) => MainWebView.ReloadPage();

    protected override bool OnBackButtonPressed()
    {
        if (MainWebView.CanGoBack)
        {
            MainWebView.GoBack();
            return true;
        }
        return base.OnBackButtonPressed();
    }

    void OnHomeClicked(object? sender, EventArgs e) => MainWebView.Source = CustomWebView.DefaultUrl;

	void OnHistoryUrlSelected(object? _, string url) => MainWebView.Source = url;

    #endregion

    protected virtual void Dispose(bool disposing)
    {
        if (!disposed)
        {
            if (disposing)
            {
                chargingService.ChargingStateChanged -= OnChargingChanged;
                viewModel.RefreshRequested -= OnRefreshRequested;
                MainWebView.Navigated -= OnWebViewNavigated;
                MainWebView.HttpErrorOccurred -= OnHttpErrorOccurred;
                Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;

                fullScreenCts?.Cancel();
            }

            disposed = true;
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
