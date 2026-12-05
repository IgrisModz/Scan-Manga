using System.Diagnostics;

namespace Scan_Manga.Helpers;

static class WebNavigationHelper
{
	static readonly string[] imageExtensions = [".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".svg"];
	static readonly string[] imageKeywords = ["/uploads/", "/images/", "static.scan-manga", "img-manga"];

	public static bool IsCloudflareChallenge(string url) =>
		IsInternalDomain(url) && Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
		uri.AbsolutePath.StartsWith("/cdn-cgi/", StringComparison.OrdinalIgnoreCase);

	public static bool IsInternalDomain(string url) => IsDomain(url, "scan-manga.com");

	public static bool CanOpenExternal(string url, bool isUserInitiated) =>
		isUserInitiated && TryGetHttpUri(url, out _);

	static bool TryGetHttpUri(string url, out Uri? uri) =>
		Uri.TryCreate(url, UriKind.Absolute, out uri) &&
		(uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) &&
		!string.IsNullOrEmpty(uri.Host) && string.IsNullOrEmpty(uri.UserInfo);

	static bool IsDomain(string url, string domain) =>
		Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
		(uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) &&
		(uri.Host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
		 uri.Host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase));

	public static bool IsImageUrl(string url) =>
		imageExtensions.Any(extension => url.Contains(extension, StringComparison.OrdinalIgnoreCase)) ||
		imageKeywords.Any(keyword => url.Contains(keyword, StringComparison.OrdinalIgnoreCase));

	public static async Task OpenExternalAsync(string url)
	{
		if (!TryGetHttpUri(url, out var uri))
		{
			Trace.TraceWarning("Ouverture d'un lien externe invalide bloquée.");
			return;
		}

		var blocked = await AdDomainFilter.IsBlockedAsync(uri!.IdnHost);
		if (blocked is null)
		{
			Trace.TraceWarning("Ouverture bloquée : la liste publicitaire est indisponible.");
			var page = Application.Current?.Windows.FirstOrDefault()?.Page;
			if (page is not null)
			{
				await page.DisplayAlertAsync("Lien externe bloqué", "La liste de blocage des publicités est indisponible. Vérifiez votre connexion Internet et réessayez.", "OK");
			}
			return;
		}
		if (blocked.Value)
		{
			return;
		}

		try
		{
			if (!await Launcher.Default.OpenAsync(url))
			{
				Trace.TraceError($"Impossible d'ouvrir le lien externe : {url}");
			}
		}
		catch (Exception ex)
		{
			Trace.TraceError($"Impossible d'ouvrir le lien externe : {ex}");
		}
	}
}
