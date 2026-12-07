using CommunityToolkit.Mvvm.Input;
using Scan_Manga.Controls;

namespace Scan_Manga.Tests;

[TestClass]
public sealed class NavigationItemTests
{
	[TestMethod]
	public void CanExecute_ReflectsCommandAvailabilityAndItemState()
	{
		var allowed = false;
		var command = new RelayCommand(() => { }, () => allowed);
		var item = new NavigationItem { Command = command };
		var notifications = 0;
		item.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(NavigationItem.CanExecute))
			{
				notifications++;
			}
		};

		Assert.IsFalse(item.CanExecute);
		allowed = true;
		command.NotifyCanExecuteChanged();
		Assert.IsTrue(item.CanExecute);
		Assert.AreEqual(1, notifications);

		item.IsEnabled = false;
		Assert.IsFalse(item.CanExecute);
		Assert.AreEqual(2, notifications);
	}

	[TestMethod]
	public void ChangingCommand_DetachesOldCommandAndUsesParameter()
	{
		var oldCommand = new RelayCommand(() => { });
		var newCommand = new RelayCommand<string>(_ => { }, value => value == "allowed");
		var item = new NavigationItem { Command = oldCommand };
		var notifications = 0;
		item.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(NavigationItem.CanExecute))
			{
				notifications++;
			}
		};

		item.Command = newCommand;
		Assert.IsFalse(item.CanExecute);
		Assert.AreEqual(1, notifications);
		oldCommand.NotifyCanExecuteChanged();
		Assert.AreEqual(1, notifications);

		item.CommandParameter = "allowed";
		Assert.IsTrue(item.CanExecute);
		Assert.AreEqual(2, notifications);
	}

	[TestMethod]
	public void Groups_KeepIndependentOrderedItemCollections()
	{
		var first = new NavigationItem { Text = "Premier" };
		var second = new NavigationItem { Text = "Deuxième" };
		var group = new NavigationGroup();
		var otherGroup = new NavigationGroup();
		group.Items.Add(first);
		group.Items.Add(second);

		group.Items.Move(1, 0);
		otherGroup.Items.Add(first);
		group.Items.Remove(first);

		Assert.AreSame(second, group.Items[0]);
		Assert.HasCount(1, group.Items);
		Assert.AreSame(first, otherGroup.Items[0]);
	}
}
