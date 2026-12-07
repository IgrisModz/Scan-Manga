using MauiFullScreen;
using Microsoft.Extensions.Logging;
using Scan_Manga.Controls;
using Scan_Manga.Services;
using Scan_Manga.ViewModels;

namespace Scan_Manga.Pages;

public partial class MainPage : PageBase, IDisposable
{
    readonly IScreenAwakeService screenAwakeService;
    readonly MainViewModel viewModel;
    readonly ILogger<MainPage> logger;
    readonly ModalNavigationService navigationService;
    readonly WebViewNavigationController webViewNavigationController;
    bool isFirstAppearance = true;
    bool isNavigating;
    CancellationTokenSource? fullScreenCts;
    bool disposed;

    public MainViewModel ViewModel => viewModel;

    public MainPage(
        IScreenAwakeService screenAwakeService,
        MainViewModel viewModel,
        ModalNavigationService navigationService,
        ILogger<MainPage> logger,
        ILoggerFactory loggerFactory)
    {
        this.screenAwakeService = screenAwakeService ?? throw new ArgumentNullException(nameof(screenAwakeService));
        this.viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        this.navigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        ArgumentNullException.ThrowIfNull(loggerFactory);

        InitializeComponent();
        this.navigationService.Attach(this);
        ConfigureWebViewContainer();

        webViewNavigationController = new WebViewNavigationController(
            MainWebView,
            this.viewModel,
            OnNavigationCommitted,
            loggerFactory.CreateLogger<WebViewNavigationController>());

        BindingContext = this.viewModel;
    }

    partial void ConfigureWebViewContainer();

    #region Life cycle

    protected override void OnAppearing()
    {
        base.OnAppearing();
        isNavigating = false;
        webViewNavigationController.Activate();
        var returning = !isFirstAppearance;

        if (isFirstAppearance)
        {
            isFirstAppearance = false;
            ApplyUserTheme();
            MainWebView.Source = viewModel.GetStartupUrl();
        }

        if (returning)
        {
            _ = webViewNavigationController.InjectVisitedLinksAsync();
        }
        screenAwakeService.Activate(viewModel.CurrentUrl);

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
            logger.LogError(ex, "Unable to apply the requested full-screen mode after retries.");
        }
    }

    protected override void OnDisappearing()
    {
        isNavigating = true;
        webViewNavigationController.Deactivate();
        fullScreenCts?.Cancel();
        screenAwakeService.Deactivate();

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
            logger.LogError(ex, "An error occurred while updating the full-screen mode after a handler change.");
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

	void OnNavigationCommitted(string url)
	{
		fullScreenCts?.Cancel();
		var enableFullScreen = viewModel.ShouldEnableFullScreen(url);
		Window?.SetFullScreen(enableFullScreen);
		ApplySafeArea(enableFullScreen);
		screenAwakeService.UpdateUrl(url);
	}

	#endregion

    #region Helpers

    void ApplyUserTheme() => Application.Current!.UserAppTheme = viewModel.AppTheme;

    void ApplySafeArea(bool isFullScreen)
    {
        SafeAreaEdges = isFullScreen ? SafeAreaEdges.None : SafeAreaEdges.Default;
    }

    #endregion

    #region UI Events

    void OnRefresh(object? sender, EventArgs e) => RefreshWebView();

    void RefreshWebView() => webViewNavigationController.Reload();

    protected override bool OnBackButtonPressed()
    {
        if (MainWebView.CanGoBack)
        {
            MainWebView.GoBack();
            return true;
        }
        return base.OnBackButtonPressed();
    }

	#endregion

    protected virtual void Dispose(bool disposing)
    {
        if (!disposed)
        {
            if (disposing)
            {
                webViewNavigationController.Dispose();
                navigationService.Detach(this);
                screenAwakeService.Deactivate();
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
