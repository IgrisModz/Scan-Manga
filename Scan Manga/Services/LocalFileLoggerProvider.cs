using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Scan_Manga.Services;

public sealed partial class LocalFileLoggerProvider : ILoggerProvider, IDiagnosticLogService
{
	const long maxFileSizeBytes = 512 * 1024;
	const int maxEntryCharacters = 16 * 1024;
	const int backupFileCount = 2;
	const string logFileName = "diagnostics.log";
	static readonly Regex urlPattern = UrlPattern();
	readonly object syncRoot = new();
	bool disposed;

	public ILogger CreateLogger(string categoryName) => new LocalFileLogger(this, categoryName);

	public async Task ShareAsync()
	{
		var logPath = GetLogPath();
		var archivePath = Path.Combine(FileSystem.CacheDirectory, "diagnostic-logs.zip");
		lock (syncRoot)
		{
			var logPaths = Enumerable.Range(0, backupFileCount + 1)
				.Select(index => index == 0 ? logPath : $"{logPath}.{index}")
				.Where(File.Exists)
				.OrderByDescending(path => path, StringComparer.Ordinal)
				.ToArray();
			if (logPaths.Length == 0)
			{
				throw new FileNotFoundException("No diagnostic logs are available yet.", logPath);
			}

			Directory.CreateDirectory(FileSystem.CacheDirectory);
			if (File.Exists(archivePath))
			{
				File.Delete(archivePath);
			}

			using var archive = ZipFile.Open(archivePath, ZipArchiveMode.Create);
			foreach (var path in logPaths)
			{
				archive.CreateEntryFromFile(path, Path.GetFileName(path), CompressionLevel.Optimal);
			}
		}

		await Share.Default.RequestAsync(new ShareFileRequest
		{
			Title = "Partager les journaux de diagnostic",
			File = new ShareFile(archivePath)
		}).ConfigureAwait(true);
	}

	internal bool IsEnabled(string categoryName, LogLevel logLevel) =>
		!disposed && logLevel is >= LogLevel.Warning and < LogLevel.None &&
		(categoryName == "Scan_Manga" || categoryName.StartsWith("Scan_Manga.", StringComparison.Ordinal));

	internal void Write(string categoryName, LogLevel logLevel, EventId eventId, string message, Exception? exception)
	{
		var safeMessage = RedactUrls(message);
		if (safeMessage.Length > maxEntryCharacters)
		{
			safeMessage = safeMessage[..maxEntryCharacters] + " [message tronqué]";
		}

		var exceptionInfo = exception is null ? string.Empty : $" Exception={exception.GetType().Name}";
		var line = $"{DateTimeOffset.UtcNow:O} [{logLevel}] {categoryName} EventId={eventId.Id}: {safeMessage}{exceptionInfo}{Environment.NewLine}";
		var path = GetLogPath();

		lock (syncRoot)
		{
			if (disposed)
			{
				return;
			}

			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(path)!);
				RotateIfNeeded(path, Encoding.UTF8.GetByteCount(line));
				File.AppendAllText(path, line, Encoding.UTF8);
			}
			catch (IOException ex)
			{
				System.Diagnostics.Trace.TraceError($"Unable to write the diagnostic log: {ex.GetType().Name}");
			}
			catch (UnauthorizedAccessException ex)
			{
				System.Diagnostics.Trace.TraceError($"Unable to write the diagnostic log: {ex.GetType().Name}");
			}
		}
	}

	static string RedactUrls(string message) => urlPattern.Replace(message, "[URL masquée]");

	static void RotateIfNeeded(string path, int incomingBytes)
	{
		if (!File.Exists(path) || new FileInfo(path).Length + incomingBytes <= maxFileSizeBytes)
		{
			return;
		}

		var oldestBackup = $"{path}.{backupFileCount}";
		if (File.Exists(oldestBackup))
		{
			File.Delete(oldestBackup);
		}

		for (var index = backupFileCount - 1; index >= 1; index--)
		{
			var source = $"{path}.{index}";
			if (File.Exists(source))
			{
				File.Move(source, $"{path}.{index + 1}");
			}
		}

		File.Move(path, $"{path}.1");
	}

	static string GetLogPath() => Path.Combine(FileSystem.AppDataDirectory, logFileName);

	public void Dispose() => disposed = true;

	[GeneratedRegex(@"\bhttps?://\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex UrlPattern();

	sealed class LocalFileLogger(LocalFileLoggerProvider provider, string categoryName) : ILogger
	{
		public IDisposable? BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

		public bool IsEnabled(LogLevel logLevel) => provider.IsEnabled(categoryName, logLevel);

		public void Log<TState>(
			LogLevel logLevel,
			EventId eventId,
			TState state,
			Exception? exception,
			Func<TState, Exception?, string> formatter)
		{
			if (!IsEnabled(logLevel))
			{
				return;
			}

			ArgumentNullException.ThrowIfNull(formatter);
			provider.Write(categoryName, logLevel, eventId, formatter(state, exception), exception);
		}
	}

	sealed partial class NullScope : IDisposable
	{
		public static NullScope Instance { get; } = new();

		public void Dispose() { }
	}
}
