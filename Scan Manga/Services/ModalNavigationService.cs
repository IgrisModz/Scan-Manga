using Microsoft.Extensions.Logging;
using Scan_Manga.Controls;
using Scan_Manga.Pages;

namespace Scan_Manga.Services;

public sealed class ModalNavigationService(IServiceProvider services, ILogger<ModalNavigationService> logger) : IModalNavigationService
{
	Page? host;

	public event EventHandler<string>? HistoryUrlSelected;

	public void Attach(Page page) => host = page ?? throw new ArgumentNullException(nameof(page));

	public void Detach(Page page)
	{
		if (host == page)
		{
			host = null;
		}
	}

	public async Task NavigateAsync(ModalDestination destination)
	{
		var pageHost = host ?? throw new InvalidOperationException("Navigation host is unavailable.");
		try
		{
			InfoPage page = destination switch
			{
				ModalDestination.Donate => services.GetRequiredService<DonatePage>(),
				ModalDestination.Settings => services.GetRequiredService<SettingsPage>(),
				ModalDestination.History => services.GetRequiredService<HistoryPage>(),
				ModalDestination.LegalNotices => services.GetRequiredService<LegalNoticesPage>(),
				ModalDestination.TermsOfUse => services.GetRequiredService<TermsOfUsePage>(),
				ModalDestination.PrivacyPolicy => services.GetRequiredService<PrivacyPolicyPage>(),
				ModalDestination.About => services.GetRequiredService<AboutPage>(),
				_ => throw new ArgumentOutOfRangeException(nameof(destination), destination, "Unknown modal destination.")
			};

			if (page is HistoryPage historyPage)
			{
				historyPage.UrlSelected += OnHistoryUrlSelected;
			}
#if WINDOWS
			var window = pageHost.Window ?? throw new InvalidOperationException("Navigation window is unavailable.");
			page.PrepareModalOpening(window.Height);
#endif
			await pageHost.Navigation.PushModalAsync(page, true);
#if WINDOWS
			await page.AnimateModalOpeningAsync();
#endif
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "An error occurred while opening modal page {Destination}.", destination);
			await pageHost.DisplayAlertAsync("Navigation", "Impossible d'ouvrir cette page.", "OK");
		}
	}

	void OnHistoryUrlSelected(object? sender, string url) => HistoryUrlSelected?.Invoke(this, url);
}
