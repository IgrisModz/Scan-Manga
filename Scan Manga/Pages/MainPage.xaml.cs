using MauiFullScreen;
using Plugin.DeviceCharging;
using Scan_Manga.Controls;
using Scan_Manga.Services;
using Scan_Manga.ViewModels;

namespace Scan_Manga.Pages;

public partial class MainPage : PageBase, IDisposable
{
    readonly IChargingService chargingService;
    readonly ISettingsService settingsService;
    readonly IReadingSessionService readingSessionService;

    string? lastUrl;
    bool isFirstAppearance = true;
    bool isNavigating;
    CancellationTokenSource? fullScreenCts;
    bool disposed;

    public MainPage(
        IChargingService chargingService,
        ISettingsService settingsService,
        IReadingSessionService readingSessionService)
    {
        this.chargingService = chargingService ?? throw new ArgumentNullException(nameof(chargingService));
        this.settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        this.readingSessionService = readingSessionService ?? throw new ArgumentNullException(nameof(readingSessionService));

        InitializeComponent();
        ConfigureWebViewContainer();

        this.chargingService.ChargingStateChanged += OnChargingChanged;
        MainWebView.Navigated += OnWebViewNavigated;
        MainWebView.HttpErrorOccurred += OnHttpErrorOccurred;
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;

        BindingContext = new MainViewModel(MainWebView.ReloadPage);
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
            lastUrl = readingSessionService.GetStartupUrl();
            MainWebView.Source = lastUrl;
        }

        if (returning)
        {
            _ = InjectScriptWithVisitedLinksAsync();
        }
        UpdateKeepScreenOn(lastUrl);

        if (lastUrl is not null && Window is not null)
        {
            fullScreenCts?.Cancel();
            var fullScreen = readingSessionService.ShouldEnableFullScreen(lastUrl);
            Window.SetFullScreen(fullScreen);
            ApplySafeArea(fullScreen);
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

        if (Handler?.MauiContext is null || lastUrl is null || isNavigating)
        {
            return;
        }

        var shouldBeFullScreen = readingSessionService.ShouldEnableFullScreen(lastUrl);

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
		ErrorTitleLabel.Text = e.Title;
		ErrorMessageLabel.Text = e.Message;
	}

	void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
	{
		if (e.NetworkAccess == NetworkAccess.Internet && MainWebView.HasError)
		{
			MainWebView.ReloadPage();
		}
	}

	async void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
	{
		if (BindingContext is MainViewModel viewModel)
		{
			viewModel.IsRefreshing = false;
		}

		try
		{
			if (isNavigating)
			{
				return;
			}

			if (MainWebView.HasError)
			{
				OfflineOverlay.IsVisible = true;
				return;
			}

			if (string.IsNullOrEmpty(e.Url))
			{
				return;
			}

			OfflineOverlay.IsVisible = false;

			if (!isNavigating)
			{
				fullScreenCts?.Cancel();
				var enableFullScreen = readingSessionService.ShouldEnableFullScreen(e.Url);
				Window?.SetFullScreen(enableFullScreen);
				ApplySafeArea(enableFullScreen);
				UpdateKeepScreenOn(e.Url);
			}

			lastUrl = e.Url;
			readingSessionService.RecordNavigation(e.Url);

			await InjectScriptWithVisitedLinksAsync().ConfigureAwait(true);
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
		if (lastUrl is null)
		{
			return;
		}

		try
		{
			var script = await readingSessionService.CreatePageScriptAsync().ConfigureAwait(true);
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
                UpdateKeepScreenOn(lastUrl);
            }
        });
    }

    void UpdateKeepScreenOn(string? url)
    {
        DeviceDisplay.KeepScreenOn = readingSessionService.ShouldKeepScreenOn(url, chargingService.IsCharging);
    }

    void ApplyUserTheme()
    {
        var theme = settingsService.GetAppTheme();
        Application.Current!.UserAppTheme = theme;
    }

    void ApplySafeArea(bool isFullScreen)
    {
        SafeAreaEdges = isFullScreen ? SafeAreaEdges.None : SafeAreaEdges.Default;
        MainRoot.SafeAreaEdges = isFullScreen ? SafeAreaEdges.None : SafeAreaEdges.Default;
    }

    #endregion

    #region UI Events

    void OnRefresh(object? sender, EventArgs e) => MainWebView.ReloadPage();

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

    void OnHistoryUrlSelected(object? sender, string url) => MainWebView.Source = url;

    #endregion

    protected virtual void Dispose(bool disposing)
    {
        if (!disposed)
        {
            if (disposing)
            {
                chargingService.ChargingStateChanged -= OnChargingChanged;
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
