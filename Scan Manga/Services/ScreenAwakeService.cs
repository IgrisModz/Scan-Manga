using Plugin.DeviceCharging;

namespace Scan_Manga.Services;

public sealed class ScreenAwakeService(
	IChargingService chargingService,
	IReadingSessionService readingSessionService) : IScreenAwakeService
{
	bool isActive;
	string? currentUrl;

	public void Activate(string? url)
	{
		currentUrl = url;
		if (!isActive)
		{
			isActive = true;
			chargingService.ChargingStateChanged += OnChargingStateChanged;
		}

		UpdateKeepScreenOn();
	}

	public void UpdateUrl(string? url)
	{
		currentUrl = url;
		if (isActive)
		{
			UpdateKeepScreenOn();
		}
	}

	public void Deactivate()
	{
		if (!isActive)
		{
			return;
		}

		isActive = false;
		chargingService.ChargingStateChanged -= OnChargingStateChanged;
		DeviceDisplay.KeepScreenOn = false;
	}

	void OnChargingStateChanged(object? sender, bool isCharging)
	{
		MainThread.BeginInvokeOnMainThread(() =>
		{
			if (isActive)
			{
				UpdateKeepScreenOn();
			}
		});
	}

	void UpdateKeepScreenOn()
	{
		DeviceDisplay.KeepScreenOn = readingSessionService.ShouldKeepScreenOn(currentUrl, chargingService.IsCharging);
	}
}
