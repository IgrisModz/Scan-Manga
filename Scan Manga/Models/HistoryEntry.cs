namespace Scan_Manga.Models;

public sealed class HistoryEntry
{
	public required string Url { get; init; }
	public DateTimeOffset? LastVisitedUtc { get; init; }

	public string VisitDate => LastVisitedUtc is { } date
		? date.ToLocalTime().ToString("g")
		: "Date inconnue (ancien historique)";
}
