using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Scan_Manga.Services;

namespace Scan_Manga.ViewModels;

public partial class MainViewModel(IReadingSessionService readingSessionService, ISettingsService settingsService) : ObservableObject
{
	readonly IReadingSessionService readingSessionService = readingSessionService;
	readonly ISettingsService settingsService = settingsService;

	[ObservableProperty] public partial bool IsRefreshing { get; set; }
	[ObservableProperty] public partial bool IsOffline { get; set; }
	[ObservableProperty] public partial string ErrorTitle { get; set; } = string.Empty;
	[ObservableProperty] public partial string ErrorMessage { get; set; } = "⚠️ Impossible de charger la page.\r\nVérifiez votre connexion Internet.";
	[ObservableProperty] public partial string? CurrentUrl { get; set; }

	public AppTheme AppTheme => settingsService.GetAppTheme();

	public event EventHandler? RefreshRequested;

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
}