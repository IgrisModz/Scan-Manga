namespace Scan_Manga.Services;

public interface IScreenAwakeService
{
	void Activate(string? url);
	void UpdateUrl(string? url);
	void Deactivate();
}
