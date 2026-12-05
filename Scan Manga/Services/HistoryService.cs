using System.Text.Json;
using Scan_Manga.Constants;
using Scan_Manga.Models;

namespace Scan_Manga.Services;

public sealed class HistoryService(ISettingsService settingsService) : IHistoryService
{
	public List<HistoryEntry> GetHistory()
	{
		var saved = Preferences.Get(PreferenceKeys.HistoryEntries, string.Empty);
		List<HistoryEntry> entries;

		if (string.IsNullOrEmpty(saved))
		{
			var legacy = Preferences.Get(PreferenceKeys.VisitedUrls, string.Empty);
			var urls = string.IsNullOrEmpty(legacy)
				? []
				: JsonSerializer.Deserialize<HashSet<string>>(legacy) ?? throw new JsonException("Invalid legacy history.");
			entries = urls.Select(url => new HistoryEntry { Url = url }).ToList();
			SaveHistory(entries);
			Preferences.Remove(PreferenceKeys.VisitedUrls);
		}
		else
		{
			entries = JsonSerializer.Deserialize<List<HistoryEntry>>(saved) ?? throw new JsonException("Invalid history.");
		}

		var days = (int)settingsService.GetHistoryRetention();
		if (days > 0)
		{
			var cutoff = DateTimeOffset.UtcNow.AddDays(-days);
			if (entries.RemoveAll(entry => entry.LastVisitedUtc is { } date && date <= cutoff) > 0)
			{
				SaveHistory(entries);
			}
		}

		return entries.OrderByDescending(entry => entry.LastVisitedUtc).ToList();
	}

	public void RecordVisit(string url)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(url);

		var entries = GetHistory();
		entries.RemoveAll(entry => entry.Url == url);
		entries.Insert(0, new HistoryEntry { Url = url, LastVisitedUtc = DateTimeOffset.UtcNow });
		if (entries.Count > 2000)
		{
			entries.RemoveRange(2000, entries.Count - 2000);
		}
		SaveHistory(entries);
	}

	public void RemoveHistoryEntry(string url)
	{
		var entries = GetHistory();
		entries.RemoveAll(entry => entry.Url == url);
		SaveHistory(entries);
	}

	public void Clear()
	{
		Preferences.Remove(PreferenceKeys.VisitedUrls);
		Preferences.Remove(PreferenceKeys.HistoryEntries);
	}

	static void SaveHistory(List<HistoryEntry> entries) =>
		Preferences.Set(PreferenceKeys.HistoryEntries, JsonSerializer.Serialize(entries));
}
