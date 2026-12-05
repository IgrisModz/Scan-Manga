using Scan_Manga.Models;

namespace Scan_Manga.Services;

public interface IHistoryService
{
	List<HistoryEntry> GetHistory();
	void RecordVisit(string url);
	void RemoveHistoryEntry(string url);
	void Clear();
}
