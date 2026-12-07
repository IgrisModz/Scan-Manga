namespace Scan_Manga.Services;

public enum ModalDestination
{
	Donate,
	Settings,
	History,
	LegalNotices,
	TermsOfUse,
	PrivacyPolicy,
	About
}

public interface IModalNavigationService
{
	event EventHandler<string>? HistoryUrlSelected;
	Task NavigateAsync(ModalDestination destination);
}
