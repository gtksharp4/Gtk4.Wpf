using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Shapes;
using static Microsoft.UI.Xaml.Controls.FluentKit;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The Fluent default styles of ComboBox and ComboBoxItem (WinUI 3, generic.xaml DefaultComboBoxStyle and
/// DefaultComboBoxItemStyle). Parts: LayoutRoot, HeaderContentPresenter, HighlightBackground, Background, Pill,
/// ContentPresenter (with PlaceholderTextBlock), EditableText, DropDownOverlay, DropDownGlyph, DescriptionPresenter,
/// Popup, PopupBorder, ScrollViewer. Not reproduced: the animated chevron, the open/close theme animations, the
/// carousel placement of the list, the touch and game-controller padding.
/// </summary>
static class ComboBoxTemplates
{
	public static Style CreateStyle()
	{
		var style = new Style(typeof(ComboBox));
		style.Setters.Add(new Setter(Control.TemplateProperty, Create()));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12, 5, 0, 7)));
		style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 32.0));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
		style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
		style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
		style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top));
		style.Setters.Add(new Setter(Control.CornerRadiusProperty, new CornerRadius(4)));
		style.Seal();
		return style;
	}

	public static Style CreateItemStyle()
	{
		var style = new Style(typeof(ComboBoxItem));
		style.Setters.Add(new Setter(Control.TemplateProperty, CreateItem()));
		style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(11, 5, 11, 7)));
		style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
		style.Setters.Add(new Setter(Control.CornerRadiusProperty, new CornerRadius(4)));
		style.Seal();
		return style;
	}

	public static ControlTemplate Create() => GtkTemplateRuntime.CreateControlTemplate(typeof(ComboBox), owner =>
	{
		var box = (ComboBox)owner!;
		var root = new Grid().Named("LayoutRoot");
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });

		var header = new ContentPresenter
		{
			Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 4), VerticalAlignment = VerticalAlignment.Top,
		}.Named("HeaderContentPresenter").Theme(ContentPresenter.ForegroundProperty, "TextFillColorPrimaryBrush")
			.Bind(ContentPresenter.ContentProperty, "Header").Bind(ContentPresenter.ContentTemplateProperty, "HeaderTemplate");
		Place(header, 0, 0, 2);

		var highlight = new Border
		{
			Margin = new Thickness(-4), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(8),
			Opacity = 0, IsHitTestVisible = false,
		}.Named("HighlightBackground").Theme(Border.BorderBrushProperty, "FocusStrokeColorOuterBrush")
			.Theme(Border.BackgroundProperty, "ControlFillColorDefaultBrush");
		Place(highlight, 1, 0, 2);

		var background = new Border { MinWidth = 64 }.Named("Background")
			.ThemeUnlessSet(Border.BackgroundProperty, "ControlFillColorDefaultBrush", box, Control.BackgroundProperty)
			.ThemeUnlessSet(Border.BorderBrushProperty, "ControlElevationBorderBrush", box, Control.BorderBrushProperty)
			.Bind(Border.BorderThicknessProperty, "BorderThickness").Bind(Border.CornerRadiusProperty, "CornerRadius");
		Place(background, 1, 0, 2);

		var pill = new Rectangle
		{
			Width = 3, Height = 16, RadiusX = 1.5, RadiusY = 1.5, Margin = new Thickness(1, 0, 0, 0), Opacity = 0,
			HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
		}.Named("Pill").Theme(Shape.FillProperty, "AccentFillColorDefaultBrush");
		Place(pill, 1, 0, 1);

		var placeholder = new TextBlock()
			.ThemeUnlessSet(
				TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush", box, ComboBox.PlaceholderForegroundProperty)
			.Bind(TextBlock.TextProperty, "PlaceholderText");
		box.PlaceholderPart = placeholder;
		var presenter = new ContentPresenter { Content = placeholder }.Named("ContentPresenter")
			.ThemeUnlessSet(ContentPresenter.ForegroundProperty, "TextFillColorPrimaryBrush", box, Control.ForegroundProperty)
			.Bind(ContentPresenter.MarginProperty, "Padding")
			.Bind(ContentPresenter.HorizontalAlignmentProperty, "HorizontalContentAlignment")
			.Bind(ContentPresenter.VerticalAlignmentProperty, "VerticalContentAlignment");
		Place(presenter, 1, 0, 1);

		var editable = new TextBox
		{
			Padding = new Thickness(11, 5, 38, 6), Visibility = Visibility.Collapsed,
			Background = Transparent(), BorderBrush = Transparent(), VerticalAlignment = VerticalAlignment.Stretch,
		}.Named("EditableText").Bind(TextBox.TextProperty, "Text", Data.BindingMode.TwoWay, Data.UpdateSourceTrigger.PropertyChanged)
			.Bind(TextBox.PlaceholderTextProperty, "PlaceholderText");
		Place(editable, 1, 0, 2);

		var overlay = new Border
		{
			Margin = new Thickness(4), Width = 30, CornerRadius = new CornerRadius(4), Visibility = Visibility.Collapsed,
			HorizontalAlignment = HorizontalAlignment.Right, Background = Transparent(),
		}.Named("DropDownOverlay");
		overlay.Tapped += (s, e) =>
		{
			box.IsDropDownOpen = !box.IsDropDownOpen;
			e.Handled = true;
		};
		Place(overlay, 1, 1, 1);

		// The chevron is drawn: the Segoe Fluent Icons font of the real glyph (E70D) is not on every platform.
		var glyph = new Polyline
		{
			Width = 12, Height = 12, StrokeThickness = 1, Margin = new Thickness(0, 0, 14, 0), IsHitTestVisible = false,
			HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
			StrokeStartLineCap = Media.PenLineCap.Round, StrokeEndLineCap = Media.PenLineCap.Round,
			StrokeLineJoin = Media.PenLineJoin.Round,
		}.Named("DropDownGlyph").Theme(Shape.StrokeProperty, "TextFillColorSecondaryBrush");
		glyph.Points.Add(new global::Windows.Foundation.Point(1.5, 3.5));
		glyph.Points.Add(new global::Windows.Foundation.Point(6, 8));
		glyph.Points.Add(new global::Windows.Foundation.Point(10.5, 3.5));
		Place(glyph, 1, 1, 1);

		var description = new ContentPresenter { Visibility = Visibility.Collapsed }.Named("DescriptionPresenter")
			.Theme(ContentPresenter.ForegroundProperty, "TextFillColorSecondaryBrush")
			.Bind(ContentPresenter.ContentProperty, "Description");
		Place(description, 2, 0, 2);

		if (box.Presenter.ParentCore is ScrollViewer old)
			old.Content = null!;
		var scroll = new ScrollViewer
		{
			Content = box.Presenter, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = box.MaxDropDownHeight,
		}.Named("ScrollViewer");
		box.Presenter.Margin = new Thickness(0, 4, 0, 4);
		var popupBorder = new Border
		{
			BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Child = scroll,
			HorizontalAlignment = HorizontalAlignment.Stretch,
		}.Named("PopupBorder").Theme(Border.BackgroundProperty, "SolidBackgroundFillColorSecondaryBrush")
			.Theme(Border.BorderBrushProperty, "SurfaceStrokeColorFlyoutBrush");
		var popup = new Primitives.Popup
		{
			Child = popupBorder, IsLightDismissEnabled = true, TakesFocus = false,
		}.Named("Popup");

		foreach (var element in new FrameworkElement[]
			{ header, highlight, background, pill, presenter, editable, overlay, glyph, description, popup })
			root.Children.Add(element);

		void UpdateVisibility()
		{
			header.Visibility = box.Header != null ? Visibility.Visible : Visibility.Collapsed;
			description.Visibility = box.Description != null ? Visibility.Visible : Visibility.Collapsed;
		}

		UpdateVisibility();
		box.OnPropertyChanged(root, ComboBox.HeaderProperty, UpdateVisibility);
		box.OnPropertyChanged(root, ComboBox.DescriptionProperty, UpdateVisibility);

		return root.Groups(
			Group("CommonStates",
				State("Normal"),
				State("PointerOver",
					ThemeSetter("Background.Background", "ControlFillColorSecondaryBrush"),
					ThemeSetter("Background.BorderBrush", "ControlStrongStrokeColorDefaultBrush"),
					ThemeSetter("ContentPresenter.Foreground", "TextFillColorPrimaryBrush")),
				State("Pressed",
					ThemeSetter("Background.Background", "ControlFillColorTertiaryBrush"),
					ThemeSetter("Background.BorderBrush", "ControlStrokeColorDefaultBrush"),
					ThemeSetter("ContentPresenter.Foreground", "TextFillColorSecondaryBrush")),
				State("Disabled",
					ThemeSetter("Background.Background", "ControlFillColorDisabledBrush"),
					ThemeSetter("Background.BorderBrush", "ControlStrokeColorDefaultBrush"),
					ThemeSetter("HeaderContentPresenter.Foreground", "TextFillColorDisabledBrush"),
					ThemeSetter("ContentPresenter.Foreground", "TextFillColorDisabledBrush"),
					ThemeSetter("DropDownGlyph.Stroke", "TextFillColorDisabledBrush"))),
			Group("FocusStates",
				State("Focused",
					ValueSetter("HighlightBackground.Opacity", 1.0), ValueSetter("Pill.Opacity", 1.0)),
				State("FocusedPressed",
					ValueSetter("HighlightBackground.Opacity", 1.0), ValueSetter("Pill.Opacity", 1.0)),
				State("Unfocused"),
				State("PointerFocused"),
				State("FocusedDropDown")),
			Group("DropDownStates", State("Opened"), State("Closed")));
	});

	public static ControlTemplate CreateItem() => GtkTemplateRuntime.CreateControlTemplate(typeof(ComboBoxItem), owner =>
	{
		var item = (ComboBoxItem)owner!;
		var root = new Border { Margin = new Thickness(5, 2, 5, 2) }.Named("LayoutRoot")
			.ThemeUnlessSet(Border.BackgroundProperty, "SubtleFillColorTransparentBrush", item, Control.BackgroundProperty)
			.Bind(Border.CornerRadiusProperty, "CornerRadius");
		var pill = new Rectangle
		{
			Width = 3, Height = 16, RadiusX = 1.5, RadiusY = 1.5, Opacity = 0,
			HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
		}.Named("Pill").Theme(Shape.FillProperty, "AccentFillColorDefaultBrush");
		var presenter = new ContentPresenter().Named("ContentPresenter")
			.ThemeUnlessSet(ContentPresenter.ForegroundProperty, "TextFillColorPrimaryBrush", item, Control.ForegroundProperty)
			.Bind(ContentPresenter.ContentProperty, "Content").Bind(ContentPresenter.ContentTemplateProperty, "ContentTemplate")
			.Bind(ContentPresenter.ContentTemplateSelectorProperty, "ContentTemplateSelector")
			.Bind(ContentPresenter.MarginProperty, "Padding")
			.Bind(ContentPresenter.HorizontalAlignmentProperty, "HorizontalContentAlignment")
			.Bind(ContentPresenter.VerticalAlignmentProperty, "VerticalContentAlignment");
		var inner = new Grid();
		root.Child = inner;
		inner.Children.Add(pill);
		inner.Children.Add(presenter);

		VisualState Item(string name, string background, string foreground, bool selected)
		{
			var setters = new global::System.Collections.Generic.List<Setter>
			{
				ThemeSetter("LayoutRoot.Background", background),
				ThemeSetter("ContentPresenter.Foreground", foreground),
			};
			if (selected)
				setters.Add(ValueSetter("Pill.Opacity", 1.0));
			return State(name, setters.ToArray());
		}

		return root.Groups(Group("CommonStates",
			State("Normal"),
			Item("PointerOver", "SubtleFillColorSecondaryBrush", "TextFillColorPrimaryBrush", false),
			Item("Disabled", "SubtleFillColorDisabledBrush", "TextFillColorDisabledBrush", false),
			Item("Pressed", "SubtleFillColorTertiaryBrush", "TextFillColorSecondaryBrush", false),
			Item("Selected", "SubtleFillColorSecondaryBrush", "TextFillColorPrimaryBrush", true),
			Item("SelectedUnfocused", "SubtleFillColorTertiaryBrush", "TextFillColorPrimaryBrush", true),
			Item("SelectedDisabled", "SubtleFillColorSecondaryBrush", "TextFillColorDisabledBrush", true),
			Item("SelectedPointerOver", "SubtleFillColorTertiaryBrush", "TextFillColorPrimaryBrush", true),
			Item("SelectedPressed", "SubtleFillColorSecondaryBrush", "TextFillColorSecondaryBrush", true)));
	});

	static void Place(FrameworkElement element, int row, int column, int columnSpan)
	{
		Grid.SetRow(element, row);
		Grid.SetColumn(element, column);
		Grid.SetColumnSpan(element, columnSpan);
	}

	static Media.Brush Transparent() => new Media.SolidColorBrush(global::Windows.UI.Color.FromArgb(0, 0, 0, 0));
}
