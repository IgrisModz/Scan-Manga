namespace Scan_Manga.Constants;

public static class WebConstants
{
#if ANDROID || IOS
	public const string DefaultUrl = "https://m.scan-manga.com/?po";
#else
	public const string DefaultUrl = "https://www.scan-manga.com/?home";
#endif
}
