using Scan_Manga.Constants;
using Scan_Manga.Models;
using Scan_Manga.Services;

namespace Scan_Manga.Tests;

[TestClass]
public sealed class ReadingSessionServiceTests
{
	[TestMethod]
	public void GetStartupUrl_ReturnsSavedUrlWhenRestoreIsEnabled()
	{
		var settings = new StubSettingsService
		{
			LoadLastUrlAtStartup = true,
			LastUrl = "https://example.test/last"
		};
		var service = CreateService(settings);

		var result = service.GetStartupUrl();

		Assert.AreEqual("https://example.test/last", result);
	}

	[TestMethod]
	public void GetStartupUrl_ReturnsDefaultUrlWhenRestoreIsDisabled()
	{
		var settings = new StubSettingsService
		{
			LoadLastUrlAtStartup = false,
			LastUrl = "https://example.test/last"
		};
		var service = CreateService(settings);

		var result = service.GetStartupUrl();

		Assert.AreEqual(WebConstants.DefaultUrl, result);
	}

	[TestMethod]
	public void ShouldEnableFullScreen_ReadingOnlyModeMatchesLecturePages()
	{
		var settings = new StubSettingsService { FullScreenMode = FullScreenMode.ReadingOnly };
		var service = CreateService(settings);

		Assert.IsTrue(service.ShouldEnableFullScreen("https://example.test/lecture-en-ligne/123"));
		Assert.IsFalse(service.ShouldEnableFullScreen("https://example.test/catalogue"));
	}

	[TestMethod]
	public void ShouldKeepScreenOn_ChargingOnlyRequiresLectureAndCharging()
	{
		var settings = new StubSettingsService { KeepScreenOnMode = KeepScreenOnMode.ChargingOnly };
		var service = CreateService(settings);

		Assert.IsTrue(service.ShouldKeepScreenOn("https://example.test/lecture-en-ligne/123", isCharging: true));
		Assert.IsFalse(service.ShouldKeepScreenOn("https://example.test/lecture-en-ligne/123", isCharging: false));
		Assert.IsFalse(service.ShouldKeepScreenOn("https://example.test/catalogue", isCharging: true));
	}

	[TestMethod]
	public void RecordNavigation_AlwaysSavesLastUrlAndOnlyRecordsEnabledHistory()
	{
		var settings = new StubSettingsService { HistoryEnabled = false };
		var history = new StubHistoryService();
		var service = new ReadingSessionService(settings, history);
		const string url = "https://example.test/lecture-en-ligne/123";

		service.RecordNavigation(url);

		Assert.AreEqual(url, settings.LastUrl);
		Assert.AreEqual(0, history.RecordedUrls.Count);

		settings.HistoryEnabled = true;
		service.RecordNavigation(url);

		Assert.AreEqual(url, settings.LastUrl);
		CollectionAssert.AreEqual(new[] { url }, history.RecordedUrls);
	}

	static ReadingSessionService CreateService(StubSettingsService settings) =>
		new(settings, new StubHistoryService());

	sealed class StubSettingsService : ISettingsService
	{
		public AppTheme AppTheme { get; set; } = AppTheme.Unspecified;
		public FullScreenMode FullScreenMode { get; set; } = FullScreenMode.Disabled;
		public KeepScreenOnMode KeepScreenOnMode { get; set; } = KeepScreenOnMode.Disabled;
		public bool AdBlockerEnabled { get; set; } = true;
		public bool LoadLastUrlAtStartup { get; set; } = true;
		public bool HistoryEnabled { get; set; } = true;
		public string LastUrl { get; set; } = WebConstants.DefaultUrl;
		public HistoryRetention HistoryRetention { get; set; } = HistoryRetention.Never;

		public AppTheme GetAppTheme() => AppTheme;
		public void SetAppTheme(AppTheme theme) => AppTheme = theme;
		public FullScreenMode GetFullScreenMode() => FullScreenMode;
		public void SetFullScreenMode(FullScreenMode mode) => FullScreenMode = mode;
		public KeepScreenOnMode GetKeepScreenOnMode() => KeepScreenOnMode;
		public void SetKeepScreenOnMode(KeepScreenOnMode mode) => KeepScreenOnMode = mode;
		public bool IsAdBlockerEnabled() => AdBlockerEnabled;
		public void SetAdBlockerEnabled(bool enabled) => AdBlockerEnabled = enabled;
		public bool LoadLastUrlOnStartup() => LoadLastUrlAtStartup;
		public void SetLoadLastUrlOnStartup(bool enabled) => LoadLastUrlAtStartup = enabled;
		public bool IsHistoryEnabled() => HistoryEnabled;
		public void SetHistoryEnabled(bool enabled) => HistoryEnabled = enabled;
		public string GetLastUrl() => LastUrl;
		public void SetLastUrl(string url) => LastUrl = url;
		public void ClearLastUrl() => LastUrl = WebConstants.DefaultUrl;
		public HistoryRetention GetHistoryRetention() => HistoryRetention;
		public void SetHistoryRetention(HistoryRetention retention) => HistoryRetention = retention;
	}

	sealed class StubHistoryService : IHistoryService
	{
		public List<string> RecordedUrls { get; } = [];

		public List<HistoryEntry> GetHistory() => [];
		public void RecordVisit(string url) => RecordedUrls.Add(url);
		public void RemoveHistoryEntry(string url) => RecordedUrls.RemoveAll(recordedUrl => recordedUrl == url);
		public void Clear() => RecordedUrls.Clear();
	}
}
