using System.Windows.Input;
using MauiIcons.MaterialSymbols.Rounded;

namespace Scan_Manga.Controls;

public sealed partial class NavigationItem : BindableObject
{
	public static readonly BindableProperty TextProperty =
		BindableProperty.Create(nameof(Text), typeof(string), typeof(NavigationItem), string.Empty);

	public static readonly BindableProperty IconProperty =
		BindableProperty.Create(nameof(Icon), typeof(MaterialSymbolsRoundedIcons), typeof(NavigationItem));

	public static readonly BindableProperty CommandProperty =
		BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(NavigationItem), propertyChanged: OnCommandChanged);

	public static readonly BindableProperty CommandParameterProperty =
		BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(NavigationItem));

	public static readonly BindableProperty RotateIconOnClickProperty =
		BindableProperty.Create(nameof(RotateIconOnClick), typeof(bool), typeof(NavigationItem), false);

	public static readonly BindableProperty IsEnabledProperty =
		BindableProperty.Create(nameof(IsEnabled), typeof(bool), typeof(NavigationItem), true);

	public static readonly BindableProperty IsVisibleProperty =
		BindableProperty.Create(nameof(IsVisible), typeof(bool), typeof(NavigationItem), true);

	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}

	public MaterialSymbolsRoundedIcons Icon
	{
		get => (MaterialSymbolsRoundedIcons)GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}

	public ICommand? Command
	{
		get => (ICommand?)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	public object? CommandParameter
	{
		get => GetValue(CommandParameterProperty);
		set => SetValue(CommandParameterProperty, value);
	}

	public bool RotateIconOnClick
	{
		get => (bool)GetValue(RotateIconOnClickProperty);
		set => SetValue(RotateIconOnClickProperty, value);
	}

	public bool IsEnabled
	{
		get => (bool)GetValue(IsEnabledProperty);
		set => SetValue(IsEnabledProperty, value);
	}

	public bool IsVisible
	{
		get => (bool)GetValue(IsVisibleProperty);
		set => SetValue(IsVisibleProperty, value);
	}

	public bool CanExecute => IsEnabled && Command?.CanExecute(CommandParameter) == true;

	protected override void OnPropertyChanged(string? propertyName = null)
	{
		base.OnPropertyChanged(propertyName);
		if (propertyName is nameof(IsEnabled) or nameof(CommandParameter))
		{
			OnPropertyChanged(nameof(CanExecute));
		}
	}

	static void OnCommandChanged(BindableObject bindable, object oldValue, object newValue)
	{
		var item = (NavigationItem)bindable;
		if (oldValue is ICommand oldCommand)
		{
			oldCommand.CanExecuteChanged -= item.OnCanExecuteChanged;
		}
		if (newValue is ICommand newCommand)
		{
			newCommand.CanExecuteChanged += item.OnCanExecuteChanged;
		}
		item.OnPropertyChanged(nameof(CanExecute));
	}

	void OnCanExecuteChanged(object? sender, EventArgs e) => OnPropertyChanged(nameof(CanExecute));
}
