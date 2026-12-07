using System.Collections.ObjectModel;
using Microsoft.Maui.Controls;

namespace Scan_Manga.Controls;

[ContentProperty(nameof(Items))]
public sealed partial class NavigationGroup : BindableObject
{
	public static readonly BindableProperty TitleProperty =
		BindableProperty.Create(nameof(Title), typeof(string), typeof(NavigationGroup), string.Empty);

	public string Title
	{
		get => (string)GetValue(TitleProperty);
		set => SetValue(TitleProperty, value);
	}

	public ObservableCollection<NavigationItem> Items { get; } = [];
}
