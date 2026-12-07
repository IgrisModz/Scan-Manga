using Microsoft.Extensions.Logging;
using Scan_Manga.Helpers;

namespace Scan_Manga.Services;

sealed class PageActionService : IPageActionService
{
	public async Task ShareAsync(string url)
	{
		try
		{
			await Share.Default.RequestAsync(new ShareTextRequest { Uri = url, Title = "Partager la page" });
		}
		catch (Exception ex)
		{
			AppLogger.For(nameof(PageActionService)).LogError(ex, "An error occurred while sharing the page.");
		}
	}

	public async Task CopyAddressAsync(string url)
	{
		try
		{
			await Clipboard.Default.SetTextAsync(url);
		}
		catch (Exception ex)
		{
			AppLogger.For(nameof(PageActionService)).LogError(ex, "An error occurred while copying the page address.");
		}
	}

	public Task OpenInBrowserAsync(string url) => WebNavigationHelper.OpenExternalAsync(url);
}
