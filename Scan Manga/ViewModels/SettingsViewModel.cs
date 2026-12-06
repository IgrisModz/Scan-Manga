using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MauiIcons.MaterialSymbols.Rounded;
using Scan_Manga.Models;
using Scan_Manga.Services;

namespace Scan_Manga.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    enum OverlayContext { None, ClearHistory, ClearLastUrl, Help }
    OverlayContext currentContext = OverlayContext.None;

    readonly ISettingsService settingsService;
    readonly IHistoryService historyService;
    readonly IDiagnosticLogService diagnosticLogService;
    readonly ILogger<SettingsViewModel> logger;

    public List<SelectOption> ThemeOptions { get; } =
    [
        new("Système", MaterialSymbolsRoundedIcons.SettingsSuggest, AppTheme.Unspecified),
        new("Clair", MaterialSymbolsRoundedIcons.LightMode, AppTheme.Light),
        new("Sombre", MaterialSymbolsRoundedIcons.DarkMode, AppTheme.Dark)
    ];

    public List<SelectOption> FullScreenOptions { get; } =
    [
        new("Lecture uniquement", MaterialSymbolsRoundedIcons.AutoStories, FullScreenMode.ReadingOnly),
        new("Toutes les pages", MaterialSymbolsRoundedIcons.Fullscreen, FullScreenMode.AllPages),
        new("Désactivé", MaterialSymbolsRoundedIcons.FullscreenExit, FullScreenMode.Disabled)
    ];

    public List<SelectOption> KeepScreenOnOptions { get; } =
    [
        new("Toutes les pages", MaterialSymbolsRoundedIcons.ScreenLockPortrait, KeepScreenOnMode.AllPages),
        new("Lecture uniquement", MaterialSymbolsRoundedIcons.MenuBook, KeepScreenOnMode.ReadingOnly),
        new("Charge uniquement (Lecture)", MaterialSymbolsRoundedIcons.BatteryChargingFull, KeepScreenOnMode.ChargingOnly),
        new("Désactivé", MaterialSymbolsRoundedIcons.ScreenLockRotation, KeepScreenOnMode.Disabled)
    ];

    public List<SelectOption> HistoryRetentionOptions { get; } =
    [
        new("Jamais", MaterialSymbolsRoundedIcons.History, HistoryRetention.Never),
        new("7 jours", MaterialSymbolsRoundedIcons.History, HistoryRetention.SevenDays),
        new("30 jours", MaterialSymbolsRoundedIcons.History, HistoryRetention.ThirtyDays),
        new("90 jours", MaterialSymbolsRoundedIcons.History, HistoryRetention.NinetyDays)
    ];

    [ObservableProperty] public partial SelectOption SelectedAppTheme { get; set; }

    [ObservableProperty] public partial SelectOption SelectedFullScreenMode { get; set; }
    [ObservableProperty] public partial SelectOption SelectedKeepScreenOnMode { get; set; }
    [ObservableProperty] public partial SelectOption SelectedHistoryRetention { get; set; }
    [ObservableProperty] public partial bool IsAdBlockerEnabled { get; set; }
    [ObservableProperty] public partial bool LoadLastUrlOnStartup { get; set; }
    [ObservableProperty] public partial bool IsHistoryEnabled { get; set; }

    [ObservableProperty] public partial Overlay? Overlay { get; set; }

	public SettingsViewModel(
		ISettingsService settingsService,
		IHistoryService historyService,
		IDiagnosticLogService diagnosticLogService,
		ILogger<SettingsViewModel> logger)
	{
		this.settingsService = settingsService;
		this.historyService = historyService;
		this.diagnosticLogService = diagnosticLogService;
		this.logger = logger;

        var savedTheme = settingsService.GetAppTheme();
        SelectedAppTheme = ThemeOptions.First(t => (AppTheme)t.Value == savedTheme);

        var savedFullScreenMode = settingsService.GetFullScreenMode();
        SelectedFullScreenMode = FullScreenOptions.First(m => (FullScreenMode)m.Value == savedFullScreenMode);

        var savedKeepScreenOnMode = settingsService.GetKeepScreenOnMode();
        SelectedKeepScreenOnMode = KeepScreenOnOptions.First(m => (KeepScreenOnMode)m.Value == savedKeepScreenOnMode);

        SelectedHistoryRetention = HistoryRetentionOptions.First(option => (HistoryRetention)option.Value == settingsService.GetHistoryRetention());
        IsAdBlockerEnabled = settingsService.IsAdBlockerEnabled();
        LoadLastUrlOnStartup = settingsService.LoadLastUrlOnStartup();
        IsHistoryEnabled = settingsService.IsHistoryEnabled();
    }

    partial void OnSelectedAppThemeChanged(SelectOption value)
    {
        var theme = (AppTheme)value.Value;
        settingsService.SetAppTheme(theme);
        Application.Current?.UserAppTheme = theme;
    }

    partial void OnSelectedFullScreenModeChanged(SelectOption value) => settingsService.SetFullScreenMode((FullScreenMode)value.Value);
    partial void OnSelectedKeepScreenOnModeChanged(SelectOption value) => settingsService.SetKeepScreenOnMode((KeepScreenOnMode)value.Value);
    partial void OnSelectedHistoryRetentionChanged(SelectOption value)
    {
        settingsService.SetHistoryRetention((HistoryRetention)value.Value);
        _ = historyService.GetHistory();
    }
    partial void OnIsAdBlockerEnabledChanged(bool value) => settingsService.SetAdBlockerEnabled(value);
    partial void OnLoadLastUrlOnStartupChanged(bool value) => settingsService.SetLoadLastUrlOnStartup(value);
    partial void OnIsHistoryEnabledChanged(bool value) => settingsService.SetHistoryEnabled(value);

    [RelayCommand]
    async Task ShareDiagnosticLogs()
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page;
        if (page is null)
        {
            logger.LogWarning("Cannot open the diagnostic log sharing prompt because no page is available.");
            return;
        }

        var confirmed = await page.DisplayAlertAsync(
            "Partager les journaux",
            "Le journal contient des avertissements et erreurs techniques récents. Les URL sont masquées et rien n'est envoyé automatiquement. Continuer vers la feuille de partage ?",
            "Continuer",
            "Annuler");
        if (!confirmed)
        {
            return;
        }

        try
        {
            await diagnosticLogService.ShareAsync();
        }
        catch (FileNotFoundException)
        {
            await page.DisplayAlertAsync("Aucun journal", "Aucun journal de diagnostic n'est disponible pour le moment.", "OK");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unable to share diagnostic logs.");
            await page.DisplayAlertAsync("Partage impossible", "Les journaux n'ont pas pu être partagés.", "OK");
        }
    }

    [RelayCommand]
    void ClearHistory()
    {
        currentContext = OverlayContext.ClearHistory;
        Overlay = new Overlay
        {
            Title = "Historique",
            Message = "Effacer tous les liens de l'historique ? La dernière page reste enregistrée séparément.",
            ConfirmText = "Oui",
            CancelText = "Non",
            IsVisible = true
        };
    }

    [RelayCommand]
    void ClearLastUrl()
    {
        currentContext = OverlayContext.ClearLastUrl;
        Overlay = new Overlay
        {
            Title = "Dernière page",
            Message = "Oublier la dernière page enregistrée ? L'historique ne sera pas modifié.",
            ConfirmText = "Oui",
            CancelText = "Non",
            IsVisible = true
        };
    }

    [RelayCommand]
    void ShowRestoreHelp()
    {
        currentContext = OverlayContext.Help;
        Overlay = new Overlay
        {
            Title = "Reprendre la lecture",
            Message = "Si activé, l'application ouvre la dernière page enregistrée au démarrage. Cette page est enregistrée séparément de l'historique.",
            ConfirmText = "Ok",
            CancelText = string.Empty, // Cache le bouton annuler
            IsVisible = true
        };
    }

    [RelayCommand]
    void OverlayResult(bool confirmed) // Paramètre explicite
    {
        Overlay?.IsVisible = false;

        if (!confirmed)
        {
            currentContext = OverlayContext.None;
            return;
        }

        switch (currentContext)
        {
            case OverlayContext.ClearHistory:
                historyService.Clear();
                currentContext = OverlayContext.None;
                ShowSuccessAlert("L'historique a été vidé.");
                break;
            case OverlayContext.ClearLastUrl:
                settingsService.ClearLastUrl();
                currentContext = OverlayContext.None;
                ShowSuccessAlert("La dernière page enregistrée a été oubliée.");
                break;
            case OverlayContext.Help:
                currentContext = OverlayContext.None;
                break;
        }
    }

    void ShowSuccessAlert(string message)
    {
        Overlay = new Overlay
        {
            Title = "Succès",
            Message = message,
            ConfirmText = "OK",
            CancelText = string.Empty,
            IsVisible = true
        };
    }
}
