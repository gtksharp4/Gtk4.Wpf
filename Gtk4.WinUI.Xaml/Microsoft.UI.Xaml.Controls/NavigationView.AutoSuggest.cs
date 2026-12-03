namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// NavigationView.AutoSuggestBox: shown at the top of the left pane (above PaneCustomContent) while the pane is
/// open. The compact strip shows no search button and the Top pane mode does not show the box.
/// </summary>
public partial class NavigationView
{
	readonly StackPanel _suggestStack = new StackPanel();
	readonly Border _suggestInset = new Border { Padding = new Thickness(12, 4, 12, 4) };

	public static DependencyProperty AutoSuggestBoxProperty { get; } = DependencyProperty.Register(
		nameof(AutoSuggestBox), typeof(AutoSuggestBox), typeof(NavigationView), new PropertyMetadata(null!));

	public AutoSuggestBox AutoSuggestBox
	{
		get => (AutoSuggestBox)GetValue(AutoSuggestBoxProperty);
		set => SetValue(AutoSuggestBoxProperty, value);
	}

	/// <summary>What the pane's custom row shows: the custom content, with the AutoSuggestBox above it when set.</summary>
	UIElement? PaneCustomOrSuggest()
	{
		var box = AutoSuggestBox;
		var custom = PaneCustomContent;
		if (box == null)
		{
			if (_suggestStack.Children.Count > 0)
			{
				_suggestInset.Child = null!;
				_suggestStack.Children.Clear();
			}
			return custom;
		}
		bool same = _suggestStack.Children.Count == (custom != null ? 2 : 1)
			&& ReferenceEquals(_suggestInset.Child, box)
			&& (custom == null || ReferenceEquals(_suggestStack.Children[1], custom));
		if (!same)
		{
			_suggestStack.Children.Clear();
			_suggestInset.Child = box;
			_suggestStack.Children.Add(_suggestInset);
			if (custom != null)
				_suggestStack.Children.Add(custom);
		}
		return _suggestStack;
	}
}
