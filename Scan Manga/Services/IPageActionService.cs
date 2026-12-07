namespace Scan_Manga.Services;

public interface IPageActionService
{
	Task ShareAsync(string url);
	Task CopyAddressAsync(string url);
	Task OpenInBrowserAsync(string url);
}
