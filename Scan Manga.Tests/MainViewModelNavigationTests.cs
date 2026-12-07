using Scan_Manga.Controls;
using Scan_Manga.Services;
using Scan_Manga.ViewModels;

namespace Scan_Manga.Tests;

[TestClass]
public sealed class MainViewModelNavigationTests
{
	[TestMethod]
	public void BrowserCommands_TrackAvailabilityAndRaiseRequests()
	{
		var viewModel = CreateViewModel(new StubNavigationService());
		var backRequests = 0;
		var forwardRequests = 0;
		var backChanges = 0;
		var forwardChanges = 0;
		viewModel.GoBackRequested += (_, _) => backRequests++;
		viewModel.GoForwardRequested += (_, _) => forwardRequests++;
		viewModel.GoBackCommand.CanExecuteChanged += (_, _) => backChanges++;
		viewModel.GoForwardCommand.CanExecuteChanged += (_, _) => forwardChanges++;

		Assert.IsFalse(viewModel.GoBackCommand.CanExecute(null));
		Assert.IsFalse(viewModel.GoForwardCommand.CanExecute(null));
		viewModel.CanGoBack = true;
		viewModel.CanGoForward = true;
		Assert.IsTrue(viewModel.GoBackCommand.CanExecute(null));
		Assert.IsTrue(viewModel.GoForwardCommand.CanExecute(null));
		viewModel.GoBackCommand.Execute(null);
		viewModel.GoForwardCommand.Execute(null);
		Assert.AreEqual(1, backRequests);
		Assert.AreEqual(1, forwardRequests);
		viewModel.CanGoBack = false;
		viewModel.CanGoForward = false;
		Assert.IsFalse(viewModel.GoBackCommand.CanExecute(null));
		Assert.IsFalse(viewModel.GoForwardCommand.CanExecute(null));
		Assert.AreEqual(2, backChanges);
		Assert.AreEqual(2, forwardChanges);
	}

	[TestMethod]
	public async Task NavigateCommand_DelegatesDestinationAndRelaysSelectedHistoryUrl()
	{
		var navigation = new StubNavigationService();
		var viewModel = CreateViewModel(navigation);
		string? requestedUrl = null;
		viewModel.UrlRequested += (_, url) => requestedUrl = url;

		await viewModel.NavigateCommand.ExecuteAsync(ModalDestination.History);
		navigation.SelectHistoryUrl("https://example.test/reading");

		Assert.AreEqual(ModalDestination.History, navigation.Destination);
		Assert.AreEqual("https://example.test/reading", requestedUrl);
	}

	[TestMethod]
	public void NavigationItem_UsesItsModalDestinationParameter()
	{
		var navigation = new StubNavigationService();
		var viewModel = CreateViewModel(navigation);
		var item = new NavigationItem { CommandParameter = ModalDestination.Settings, Command = viewModel.NavigateCommand };

		Assert.IsTrue(item.CanExecute);
		item.Command!.Execute(item.CommandParameter);
		Assert.AreEqual(ModalDestination.Settings, navigation.Destination);
	}

	[TestMethod]
	public void RefreshAndHomeCommands_RaiseRequestsAndSetRefreshState()
	{
		var viewModel = CreateViewModel(new StubNavigationService());
		var refreshRequests = 0;
		var homeRequests = 0;
		viewModel.RefreshRequested += (_, _) => refreshRequests++;
		viewModel.HomeRequested += (_, _) => homeRequests++;

		viewModel.RefreshCommand.Execute(null);
		viewModel.HomeCommand.Execute(null);

		Assert.IsTrue(viewModel.IsRefreshing);
		Assert.AreEqual(1, refreshRequests);
		Assert.AreEqual(1, homeRequests);
	}

	static MainViewModel CreateViewModel(StubNavigationService navigation) =>
		new(new StubReadingSessionService(), new SettingsService(), navigation);

	sealed class StubNavigationService : IModalNavigationService
	{
		public event EventHandler<string>? HistoryUrlSelected;
		public ModalDestination? Destination { get; private set; }
		public Task NavigateAsync(ModalDestination destination)
		{
			Destination = destination;
			return Task.CompletedTask;
		}
		public void SelectHistoryUrl(string url) => HistoryUrlSelected?.Invoke(this, url);
	}

	sealed class StubReadingSessionService : IReadingSessionService
	{
		public string GetStartupUrl() => throw new NotSupportedException();
		public void RecordNavigation(string url) => throw new NotSupportedException();
		public bool ShouldEnableFullScreen(string? url) => throw new NotSupportedException();
		public bool ShouldKeepScreenOn(string? url, bool isCharging) => throw new NotSupportedException();
		public Task<string> CreatePageScriptAsync() => throw new NotSupportedException();
	}
}
