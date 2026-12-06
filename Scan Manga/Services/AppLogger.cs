using Microsoft.Extensions.Logging;

namespace Scan_Manga.Services;

static class AppLogger
{
	static ILoggerFactory? loggerFactory;

	public static void Initialize(ILoggerFactory factory)
	{
		loggerFactory = factory ?? throw new ArgumentNullException(nameof(factory));
	}

	public static ILogger<T> For<T>() => GetFactory().CreateLogger<T>();

	public static ILogger For(string categoryName) => GetFactory().CreateLogger($"Scan_Manga.{categoryName}");

	static ILoggerFactory GetFactory() =>
		loggerFactory ?? throw new InvalidOperationException("Application logging has not been initialized.");
}
