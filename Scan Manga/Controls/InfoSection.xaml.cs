namespace Scan_Manga.Controls;

public partial class InfoSection : ContentView
{
	public static readonly BindableProperty TitleProperty = BindableProperty.Create(
		nameof(Title), typeof(string), typeof(InfoSection), string.Empty);

	public string Title
	{
		get => (string)GetValue(TitleProperty);
		set => SetValue(TitleProperty, value);
	}

	public InfoSection()
	{
		InitializeComponent();
	}
}
