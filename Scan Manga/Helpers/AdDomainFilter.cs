using System.Net.Http;
using Microsoft.Extensions.Logging;
using Scan_Manga.Services;

namespace Scan_Manga.Helpers;

static class AdDomainFilter
{
	const string listUrl = "https://raw.githubusercontent.com/StevenBlack/hosts/master/hosts";
	const int maxListSize = 10 * 1024 * 1024;
	static readonly TimeSpan refreshInterval = TimeSpan.FromDays(1);
	static readonly TimeSpan retryInterval = TimeSpan.FromMinutes(1);
	static readonly HttpClient client = new() { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = maxListSize };
	static readonly SemaphoreSlim mutex = new(1, 1);
	static HashSet<string>? domains;
	static DateTime nextRefreshUtc;

	public static async Task<bool?> IsBlockedAsync(string host)
	{
		await mutex.WaitAsync().ConfigureAwait(false);
		try
		{
			var path = Path.Combine(FileSystem.AppDataDirectory, "ad-domains-hosts.txt");
			if (domains is null && File.Exists(path))
			{
				try
				{
					if (new FileInfo(path).Length <= maxListSize)
					{
						domains = Parse(await File.ReadAllTextAsync(path).ConfigureAwait(false));
						if (domains.Count < 1000)
						{
							domains = null;
							AppLogger.For(nameof(AdDomainFilter)).LogWarning("The cached ad-block list is invalid.");
						}
						else
						{
							nextRefreshUtc = File.GetLastWriteTimeUtc(path) + refreshInterval;
						}
					}
					else
					{
						AppLogger.For(nameof(AdDomainFilter)).LogWarning("The cached ad-block list exceeds the allowed size.");
					}
				}
				catch (IOException ex)
				{
					AppLogger.For(nameof(AdDomainFilter)).LogWarning(ex, "Unable to read the cached ad-block list.");
				}
				catch (UnauthorizedAccessException ex)
				{
					AppLogger.For(nameof(AdDomainFilter)).LogWarning(ex, "Unable to read the cached ad-block list.");
				}
			}

			if (DateTime.UtcNow >= nextRefreshUtc)
			{
				try
				{
					var content = await client.GetStringAsync(listUrl).ConfigureAwait(false);
					var updated = Parse(content);
					if (updated.Count < 1000)
					{
						throw new InvalidDataException("La liste téléchargée est incomplète.");
					}
					domains = updated;
					nextRefreshUtc = DateTime.UtcNow + refreshInterval;
					try
					{
						var temporaryPath = path + ".tmp";
						await File.WriteAllTextAsync(temporaryPath, content).ConfigureAwait(false);
						File.Move(temporaryPath, path, true);
					}
					catch (IOException ex)
					{
						AppLogger.For(nameof(AdDomainFilter)).LogWarning(ex, "Unable to cache the updated ad-block list.");
					}
					catch (UnauthorizedAccessException ex)
					{
						AppLogger.For(nameof(AdDomainFilter)).LogWarning(ex, "Unable to cache the updated ad-block list.");
					}
				}
				catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidDataException)
				{
					AppLogger.For(nameof(AdDomainFilter)).LogWarning(ex, "Unable to refresh the ad-block list.");
					nextRefreshUtc = DateTime.UtcNow + retryInterval;
				}
			}

			return domains is null ? null : ContainsDomain(domains, host);
		}
		finally
		{
			mutex.Release();
		}
	}

	internal static HashSet<string> Parse(string content)
	{
		var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		using var reader = new StringReader(content);
		while (reader.ReadLine() is { } line)
		{
			var comment = line.IndexOf('#');
			if (comment >= 0)
			{
				line = line[..comment];
			}
			var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
			if (parts.Length < 2 || parts[0] != "0.0.0.0")
			{
				continue;
			}
			foreach (var host in parts.Skip(1))
			{
				if (Uri.CheckHostName(host) == UriHostNameType.Dns && host.Contains('.'))
				{
					result.Add(host.TrimEnd('.'));
				}
			}
		}
		return result;
	}

	internal static bool ContainsDomain(HashSet<string> blockedDomains, string host)
	{
		host = host.TrimEnd('.');
		while (host.Length > 0)
		{
			if (blockedDomains.Contains(host))
			{
				return true;
			}
			var dot = host.IndexOf('.');
			if (dot < 0)
			{
				break;
			}
			host = host[(dot + 1)..];
		}
		return false;
	}
}
