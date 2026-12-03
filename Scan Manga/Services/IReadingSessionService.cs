namespace Scan_Manga.Services;

public interface IReadingSessionService
{
	string GetStartupUrl();
	void RecordNavigation(string url);
	bool ShouldEnableFullScreen(string? url);
	bool ShouldKeepScreenOn(string? url, bool isCharging);
	Task<string> CreatePageScriptAsync();
}
