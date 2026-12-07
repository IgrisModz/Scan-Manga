using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Scan_Manga.Services;

namespace Scan_Manga.ViewModels;

public partial class MainViewModel : ObservableObject
{
	readonly IReadingSessionService readingSessionService;
	readonly ISettingsService settingsService;
	readonly IModalNavigationService navigationService;
	readonly IPageActionService pageActionService;

	public MainViewModel(IReadingSessionService readingSessionService, ISettingsService settingsService, IModalNavigationService navigationService, IPageActionService pageActionService)
	{
		this.pageActionService = pageActionService;
		this.readingSessionService = readingSessionService;
		this.settingsService = settingsService;
		this.navigationService = navigationService;
		this.navigationService.HistoryUrlSelected += OnHistoryUrlSelected;
	}

	[ObservableProperty] public partial bool IsRefreshing { get; set; }
	[ObservableProperty] public partial bool IsOffline { get; set; }
	[ObservableProperty] public partial string ErrorTitle { get; set; } = string.Empty;
	[ObservableProperty] public partial string ErrorMessage { get; set; } = "⚠️ Impossible de charger la page.\r\nVérifiez votre connexion Internet.";
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(ShareCurrentPageCommand))]
	[NotifyCanExecuteChangedFor(nameof(CopyCurrentUrlCommand))]
	[NotifyCanExecuteChangedFor(nameof(OpenCurrentUrlInBrowserCommand))]
	public partial string? CurrentUrl { get; set; }
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(GoBackCommand))]
	public partial bool CanGoBack { get; set; }
	[ObservableProperty]
	[NotifyCanExecuteChangedFor(nameof(GoForwardCommand))]
	public partial bool CanGoForward { get; set; }

	public AppTheme AppTheme => settingsService.GetAppTheme();

	public event EventHandler? RefreshRequested;
	public event EventHandler? HomeRequested;
	public event EventHandler? GoBackRequested;
	public event EventHandler? GoForwardRequested;
	public event EventHandler<string>? UrlRequested;

	public string GetStartupUrl()
	{
		CurrentUrl = readingSessionService.GetStartupUrl();
		return CurrentUrl;
	}

	public bool ShouldEnableFullScreen(string? url) => readingSessionService.ShouldEnableFullScreen(url);

	public bool ShouldKeepScreenOn(string? url, bool isCharging) =>
		readingSessionService.ShouldKeepScreenOn(url, isCharging);

	public void SetHttpError(string title, string message)
	{
		ErrorTitle = title;
		ErrorMessage = message;
		IsOffline = true;
	}

	public async Task<string> RecordNavigationAsync(string url)
	{
		CurrentUrl = url;
		IsOffline = false;
		readingSessionService.RecordNavigation(url);
		return await readingSessionService.CreatePageScriptAsync().ConfigureAwait(true);
	}

	public Task<string> CreatePageScriptAsync() => readingSessionService.CreatePageScriptAsync();

	[RelayCommand]
	void Refresh()
	{
		IsRefreshing = true;
		RefreshRequested?.Invoke(this, EventArgs.Empty);
	}

	[RelayCommand]
	void Home() => HomeRequested?.Invoke(this, EventArgs.Empty);

	[RelayCommand(CanExecute = nameof(CanGoBack))]
	void GoBack() => GoBackRequested?.Invoke(this, EventArgs.Empty);

	[RelayCommand(CanExecute = nameof(CanGoForward))]
	void GoForward() => GoForwardRequested?.Invoke(this, EventArgs.Empty);

	[RelayCommand]
	Task NavigateAsync(ModalDestination destination) => navigationService.NavigateAsync(destination);

	bool HasShareableUrl() =>
		Uri.TryCreate(CurrentUrl, UriKind.Absolute, out var uri) &&
		(uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

	[RelayCommand(CanExecute = nameof(HasShareableUrl))]
	Task ShareCurrentPageAsync() => pageActionService.ShareAsync(CurrentUrl!);

	[RelayCommand(CanExecute = nameof(HasShareableUrl))]
	Task CopyCurrentUrlAsync() => pageActionService.CopyAddressAsync(CurrentUrl!);

	[RelayCommand(CanExecute = nameof(HasShareableUrl))]
	Task OpenCurrentUrlInBrowserAsync() => pageActionService.OpenInBrowserAsync(CurrentUrl!);

	void OnHistoryUrlSelected(object? sender, string url) => UrlRequested?.Invoke(this, url);
}