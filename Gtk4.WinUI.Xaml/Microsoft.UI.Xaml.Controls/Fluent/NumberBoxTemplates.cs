using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using static Microsoft.UI.Xaml.Controls.FluentKit;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The Fluent default style of NumberBox (generic.xaml). Parts: HeaderContentPresenter, InputBox, UpDownPopup with
/// PopupContentRoot, PopupUpSpinButton and PopupDownSpinButton, UpSpinButton, DownSpinButton, DescriptionPresenter.
/// State groups: CommonStates, SpinButtonStates, UpSpinButtonEnabledStates, DownSpinButtonEnabledStates.
/// </summary>
static class NumberBoxTemplates
{
	public static Style CreateStyle()
	{
		var style = new Style(typeof(NumberBox));
		style.Setters.Add(new Setter(Control.TemplateProperty, Create()));
		style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
		style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 64.0));
		style.Seal();
		return style;
	}

	static RepeatButton Spin(string name, string glyph, double width, double fontSize) => new RepeatButton
	{
		Content = glyph, MinWidth = width, FontSize = fontSize, Padding = new Thickness(0),
		VerticalAlignment = VerticalAlignment.Stretch, Visibility = Visibility.Collapsed,
	}.Named(name);

	public static ControlTemplate Create() => GtkTemplateRuntime.CreateControlTemplate(typeof(NumberBox), owner =>
	{
		var box = (NumberBox)owner!;
		var root = new Grid();
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

		var header = new ContentPresenter { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 8) }
			.Named("HeaderContentPresenter").Theme(ContentPresenter.ForegroundProperty, "TextFillColorPrimaryBrush")
			.Bind(ContentPresenter.ContentProperty, "Header").Bind(ContentPresenter.ContentTemplateProperty, "HeaderTemplate");
		Grid.SetColumnSpan(header, 3);

		var input = new TextBox().Named("InputBox").Bind(TextBox.PlaceholderTextProperty, "PlaceholderText");
		Grid.SetRow(input, 1);
		Grid.SetColumnSpan(input, 3);

		var popupContent = new Grid().Named("PopupContentRoot");
		popupContent.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		popupContent.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		var popupUp = Spin("PopupUpSpinButton", "\uE70E", 36, 16);
		popupUp.Visibility = Visibility.Visible;
		popupUp.Height = 36;
		popupUp.Margin = new Thickness(0, 0, 0, 4);
		var popupDown = Spin("PopupDownSpinButton", "\uE70D", 36, 16);
		popupDown.Visibility = Visibility.Visible;
		popupDown.Height = 36;
		Grid.SetRow(popupDown, 1);
		popupContent.Children.Add(popupUp);
		popupContent.Children.Add(popupDown);
		var border = new Border { Padding = new Thickness(6), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Child = popupContent }
			.Theme(Border.BackgroundProperty, "SolidBackgroundFillColorSecondaryBrush")
			.Theme(Border.BorderBrushProperty, "SurfaceStrokeColorFlyoutBrush");
		var popup = new Popup { Child = border, VerticalOffset = 4 }.Named("UpDownPopup");
		Grid.SetRow(popup, 1);
		Grid.SetColumn(popup, 1);

		var up = Spin("UpSpinButton", "\uE70E", 32, 12);
		Grid.SetRow(up, 1);
		Grid.SetColumn(up, 1);
		var down = Spin("DownSpinButton", "\uE70D", 32, 12);
		Grid.SetRow(down, 1);
		Grid.SetColumn(down, 2);

		var description = new ContentPresenter { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 0) }
			.Named("DescriptionPresenter").Theme(ContentPresenter.ForegroundProperty, "TextFillColorSecondaryBrush")
			.Bind(ContentPresenter.ContentProperty, "Description");
		Grid.SetRow(description, 2);
		Grid.SetColumnSpan(description, 3);

		foreach (var element in new FrameworkElement[] { header, input, popup, up, down, description })
			root.Children.Add(element);

		void UpdateVisibility()
		{
			header.Visibility = box.Header != null ? Visibility.Visible : Visibility.Collapsed;
			description.Visibility = box.Description != null ? Visibility.Visible : Visibility.Collapsed;
		}

		UpdateVisibility();
		box.RegisterPropertyChangedCallback(NumberBox.HeaderProperty, (o, p) => UpdateVisibility());
		box.RegisterPropertyChangedCallback(NumberBox.DescriptionProperty, (o, p) => UpdateVisibility());

		return root.Groups(
			Group("CommonStates", State("Normal"), State("Disabled")),
			Group("SpinButtonStates",
				State("SpinButtonsCollapsed"),
				State("SpinButtonsVisible",
					ValueSetter("UpSpinButton.Visibility", Visibility.Visible),
					ValueSetter("DownSpinButton.Visibility", Visibility.Visible)),
				State("SpinButtonsPopup")),
			Group("UpSpinButtonEnabledStates",
				State("UpSpinButtonEnabled"), State("UpSpinButtonDisabled", ValueSetter("UpSpinButton.IsEnabled", false))),
			Group("DownSpinButtonEnabledStates",
				State("DownSpinButtonEnabled"), State("DownSpinButtonDisabled", ValueSetter("DownSpinButton.IsEnabled", false))));
	});
}
