using System.Text.Json;
using Scan_Manga.Constants;

namespace Scan_Manga.Services;

public sealed class ReadingSessionService(ISettingsService settingsService, IHistoryService historyService) : IReadingSessionService
{
	public string GetStartupUrl()
	{
		return settingsService.LoadLastUrlOnStartup()
			? settingsService.GetLastUrl()
			: WebConstants.DefaultUrl;
	}

	public void RecordNavigation(string url)
	{
		settingsService.SetLastUrl(url);

		if (settingsService.IsHistoryEnabled())
		{
			historyService.RecordVisit(url);
		}
	}

	public bool ShouldEnableFullScreen(string? url)
	{
		return settingsService.GetFullScreenMode() switch
		{
			FullScreenMode.AllPages => true,
			FullScreenMode.ReadingOnly => IsLecturePage(url),
			_ => false
		};
	}

	public bool ShouldKeepScreenOn(string? url, bool isCharging)
	{
		var isLecture = IsLecturePage(url);

		return settingsService.GetKeepScreenOnMode() switch
		{
			KeepScreenOnMode.AllPages => true,
			KeepScreenOnMode.ReadingOnly => isLecture,
			KeepScreenOnMode.ChargingOnly => isLecture && isCharging,
			_ => false
		};
	}

	public async Task<string> CreatePageScriptAsync()
	{
		using var stream = await FileSystem.OpenAppPackageFileAsync("adsRemover.js").ConfigureAwait(true);
		using var reader = new StreamReader(stream);
		var script = await reader.ReadToEndAsync().ConfigureAwait(true);
		var visitedUrls = settingsService.IsHistoryEnabled()
			? historyService.GetHistory().Select(entry => entry.Url).ToHashSet()
			: [];

		return script
			.Replace("{isAdBlockEnabled}", settingsService.IsAdBlockerEnabled().ToString().ToLowerInvariant())
			.Replace("{isHistoryEnabled}", settingsService.IsHistoryEnabled().ToString().ToLowerInvariant())
			.Replace("{visitedJoined}", JsonSerializer.Serialize(visitedUrls));
	}

	static bool IsLecturePage(string? url) => url?.Contains("/lecture-en-ligne", StringComparison.Ordinal) == true;
}
