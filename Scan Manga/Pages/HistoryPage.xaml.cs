using Scan_Manga.Controls;
using Scan_Manga.Models;
using Scan_Manga.Services;

namespace Scan_Manga.Pages;

public sealed partial class HistoryPage : InfoPage
{
	readonly ISettingsService settingsService;
	readonly Action<string> openUrl;
	List<HistoryEntry> entries = [];
	bool isOpening;

	public HistoryPage(ISettingsService settingsService, Action<string> openUrl) : base(false)
	{
		this.settingsService = settingsService;
		this.openUrl = openUrl;
		InitializeComponent();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		entries = settingsService.GetHistory();
		RefreshEntries();
	}

	void OnSearchChanged(object? sender, TextChangedEventArgs e) => RefreshEntries();

	void RefreshEntries()
	{
		var query = HistorySearch.Text?.Trim() ?? string.Empty;
		var filtered = query.Length == 0
			? entries
			: entries.Where(entry => entry.Url.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
		HistoryList.ItemsSource = filtered;
		StatusLabel.Text = $"{filtered.Count} lien(s) · du plus récent au plus ancien";
	}

	async void OnOpenClicked(object? sender, EventArgs e)
	{
		if (isOpening || sender is not Button { CommandParameter: HistoryEntry entry })
		{
			return;
		}

		if (!Uri.TryCreate(entry.Url, UriKind.Absolute, out var uri) ||
			(uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
		{
			await DisplayAlertAsync("Historique", "Cette adresse ne peut pas être ouverte.", "OK");
			return;
		}

		isOpening = true;
		try
		{
			await Navigation.PopModalAsync(true);
			openUrl(entry.Url);
		}
		finally
		{
			isOpening = false;
		}
	}

	void OnDeleteClicked(object? sender, EventArgs e)
	{
		if (sender is Button { CommandParameter: HistoryEntry entry })
		{
			settingsService.RemoveHistoryEntry(entry.Url);
			entries = entries.Where(item => item.Url != entry.Url).ToList();
			RefreshEntries();
		}
	}
}
