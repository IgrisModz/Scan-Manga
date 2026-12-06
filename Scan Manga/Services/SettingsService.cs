using Scan_Manga.Constants;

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
		if (!Enum.IsDefined(theme))
		{
			throw new ArgumentOutOfRangeException(nameof(theme));
		}

		Preferences.Set(PreferenceKeys.SelectedAppTheme, theme.ToString());
    }

    public FullScreenMode GetFullScreenMode()
    {
        var modeString = Preferences.Get(PreferenceKeys.SelectedFullScreenMode, FullScreenMode.Disabled.ToString());
        return Enum.TryParse<FullScreenMode>(modeString, out var mode) ? mode : FullScreenMode.Disabled;
    }

    public void SetFullScreenMode(FullScreenMode mode)
	{
		if (!Enum.IsDefined(mode))
		{
			throw new ArgumentOutOfRangeException(nameof(mode));
		}

		Preferences.Set(PreferenceKeys.SelectedFullScreenMode, mode.ToString());
    }

    public KeepScreenOnMode GetKeepScreenOnMode()
    {
		var modeString = Preferences.Get(PreferenceKeys.SelectedKeepScreenOnMode, KeepScreenOnMode.Disabled.ToString());
        return Enum.TryParse<KeepScreenOnMode>(modeString, out var mode) ? mode : KeepScreenOnMode.Disabled;
    }

    public void SetKeepScreenOnMode(KeepScreenOnMode mode)
    {
		if (!Enum.IsDefined(mode))
		{
			throw new ArgumentOutOfRangeException(nameof(mode));
		}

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
        return Preferences.Get(PreferenceKeys.LastUrl, WebConstants.DefaultUrl);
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
    }
}
