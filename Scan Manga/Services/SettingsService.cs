using Scan_Manga.Constants;
using Scan_Manga.Controls;
using Scan_Manga.Models;
using System.Text.Json;

namespace Scan_Manga.Services;

public class SettingsService : ISettingsService
{
    public AppTheme GetAppTheme()
    {
        var themeString = Preferences.Get(PreferenceKeys.SelectedAppTheme, AppTheme.Unspecified.ToString());
        return Enum.TryParse<AppTheme>(themeString, out var theme) ? theme : AppTheme.Unspecified;
    }

    public void SetAppTheme(AppTheme theme)
    {
        Preferences.Set(PreferenceKeys.SelectedAppTheme, theme.ToString());
    }

    public FullScreenMode GetFullScreenMode()
    {
        var modeString = Preferences.Get(PreferenceKeys.SelectedFullScreenMode, FullScreenMode.Disabled.ToString());
        return Enum.TryParse<FullScreenMode>(modeString, out var mode) ? mode : FullScreenMode.Disabled;
    }

    public void SetFullScreenMode(FullScreenMode mode)
    {
        Preferences.Set(PreferenceKeys.SelectedFullScreenMode, mode.ToString());
    }

    public KeepScreenOnMode GetKeepScreenOnMode()
    {
        var modeString = Preferences.Get(PreferenceKeys.SelectedKeepScreenOnMode, KeepScreenOnMode.Disabled.ToString());
        return Enum.TryParse<KeepScreenOnMode>(modeString, out var mode) ? mode : KeepScreenOnMode.Disabled;
    }

    public void SetKeepScreenOnMode(KeepScreenOnMode mode)
    {
        Preferences.Set(PreferenceKeys.SelectedKeepScreenOnMode, mode.ToString());
    }

    public bool IsAdBlockerEnabled()
    {
        return Preferences.Get(PreferenceKeys.IsAdBlockerEnabled, true);
    }

    public void SetAdBlockerEnabled(bool enabled)
    {
        Preferences.Set(PreferenceKeys.IsAdBlockerEnabled, enabled);
    }

    public bool LoadLastUrlOnStartup()
    {
        return Preferences.Get(PreferenceKeys.LoadLastUrlOnStartup, true);
    }

    public void SetLoadLastUrlOnStartup(bool enabled)
    {
        Preferences.Set(PreferenceKeys.LoadLastUrlOnStartup, enabled);
    }

    public bool IsHistoryEnabled()
    {
        return Preferences.Get(PreferenceKeys.IsHistoryEnabled, true);
    }

    public void SetHistoryEnabled(bool enabled)
    {
        Preferences.Set(PreferenceKeys.IsHistoryEnabled, enabled);
    }

    public string GetLastUrl()
    {
        return Preferences.Get(PreferenceKeys.LastUrl, CustomWebView.DefaultUrl);
    }

    public void SetLastUrl(string url)
    {
        Preferences.Set(PreferenceKeys.LastUrl, url);
    }

    public void ClearLastUrl() => Preferences.Remove(PreferenceKeys.LastUrl);

    public HistoryRetention GetHistoryRetention()
    {
        var value = Preferences.Get(PreferenceKeys.HistoryRetention, (int)HistoryRetention.Never);
        return Enum.IsDefined(typeof(HistoryRetention), value) ? (HistoryRetention)value : HistoryRetention.Never;
    }

    public void SetHistoryRetention(HistoryRetention retention)
    {
        if (!Enum.IsDefined(retention))
        {
            throw new ArgumentOutOfRangeException(nameof(retention));
        }

        Preferences.Set(PreferenceKeys.HistoryRetention, (int)retention);
        _ = GetHistory();
    }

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

        var days = (int)GetHistoryRetention();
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

    public void ClearVisitedUrls()
    {
        Preferences.Remove(PreferenceKeys.VisitedUrls);
        Preferences.Remove(PreferenceKeys.HistoryEntries);
    }

    static void SaveHistory(List<HistoryEntry> entries) =>
        Preferences.Set(PreferenceKeys.HistoryEntries, JsonSerializer.Serialize(entries));
}
