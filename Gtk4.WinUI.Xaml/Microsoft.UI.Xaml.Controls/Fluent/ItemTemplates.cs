using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Shapes;
using static Microsoft.UI.Xaml.Controls.FluentKit;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The Fluent default styles of ListViewItem and GridViewItem. WinUI draws these with the native
/// ListViewItemPresenter, whose states are not published; this template reproduces its look with the same theme
/// brushes (ListViewItemBackground*, GridViewItemBackground*, the accent selection indicator, the multi-select check
/// box). Parts: Root, FocusVisual, SelectionIndicator, CheckBox (with CheckGlyph), ContentPresenter. State groups:
/// CommonStates (Normal, PointerOver, Pressed, Selected, SelectedPointerOver, SelectedPressed, Disabled,
/// SelectedDisabled), MultiSelectStates (MultiSelectDisabled, MultiSelectEnabled), SelectionIndicatorStates,
/// CheckStates and FocusStates (item states of this layer, not the native presenter's).
/// </summary>
static class ItemTemplates
{
	public static Style CreateListViewItemStyle()
	{
		var style = new Style(typeof(ListViewItem));
		style.Setters.Add(new Setter(Control.TemplateProperty, Create(typeof(ListViewItem), false)));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(16, 0, 12, 0)));
		style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 88.0));
		style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 40.0));
		style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
		style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
		style.Seal();
		return style;
	}

	public static Style CreateGridViewItemStyle()
	{
		var style = new Style(typeof(GridViewItem));
		style.Setters.Add(new Setter(Control.TemplateProperty, Create(typeof(GridViewItem), true)));
		style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0, 0, 4, 4)));
		style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 44.0));
		style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 44.0));
		style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
		style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
		style.Seal();
		return style;
	}

	static ControlTemplate Create(global::System.Type target, bool grid) => GtkTemplateRuntime.CreateControlTemplate(target, owner =>
	{
		var item = (SelectorItem)owner!;
		// A list row is inset 4 px from the sides and 2 px from the rows around it; the selected pill is that inset box.
		var root = new Border
		{
			CornerRadius = new CornerRadius(4), Margin = grid ? default : new Thickness(4, 2, 4, 2),
		}.Named("Root")
			.ThemeUnlessSet(Border.BackgroundProperty, "SubtleFillColorTransparentBrush", item, Control.BackgroundProperty);
		var layout = new Grid();
		layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		// The indicator and the focus visual overlay the layout: spanning its columns would widen the Auto one.
		var overlay = new Grid();

		var focus = new Border
		{
			BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(4), Opacity = 0, IsHitTestVisible = false,
			Margin = grid ? default : new Thickness(4, 2, 4, 2),
		}.Named("FocusVisual").Theme(Border.BorderBrushProperty, "FocusStrokeColorOuterBrush");

		var pill = new Rectangle
		{
			Width = 3, Height = 16, RadiusX = 1.5, RadiusY = 1.5, Opacity = 0, Margin = new Thickness(4, 0, 0, 0),
			HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
		}.Named("SelectionIndicator").Theme(Shape.FillProperty, "AccentFillColorDefaultBrush");

		var glyph = new FontIcon { Glyph = "", FontSize = 12, Opacity = 0 }.Named("CheckGlyph")
			.Theme(IconElement.ForegroundProperty, "TextOnAccentFillColorPrimaryBrush");
		var check = new Border
		{
			Width = 20, Height = 20, CornerRadius = new CornerRadius(grid ? 3 : 4), BorderThickness = new Thickness(1),
			Margin = grid ? new Thickness(0, 4, 4, 0) : new Thickness(10, 0, 0, 0), Visibility = Visibility.Collapsed,
			HorizontalAlignment = grid ? HorizontalAlignment.Right : HorizontalAlignment.Left,
			VerticalAlignment = grid ? VerticalAlignment.Top : VerticalAlignment.Center, Child = glyph,
		}.Named("CheckBox").Theme(Border.BorderBrushProperty, "ControlStrongStrokeColorDefaultBrush")
			.Theme(Border.BackgroundProperty, grid ? "ControlOnImageFillColorDefaultBrush" : "ControlAltFillColorSecondaryBrush");
		if (grid)
			Grid.SetColumnSpan(check, 2);

		var presenter = new ContentPresenter().Named("ContentPresenter")
			.ThemeUnlessSet(ContentPresenter.ForegroundProperty, "TextFillColorPrimaryBrush", item, Control.ForegroundProperty)
			.Bind(ContentPresenter.ContentProperty, "Content").Bind(ContentPresenter.ContentTemplateProperty, "ContentTemplate")
			.Bind(ContentPresenter.ContentTemplateSelectorProperty, "ContentTemplateSelector")
			.Bind(ContentPresenter.MarginProperty, "Padding")
			.Bind(ContentPresenter.HorizontalAlignmentProperty, "HorizontalContentAlignment")
			.Bind(ContentPresenter.VerticalAlignmentProperty, "VerticalContentAlignment");
		Grid.SetColumn(presenter, 1);
		if (grid)
			Grid.SetColumn(presenter, 0);
		if (grid)
			Grid.SetColumnSpan(presenter, 2);

		overlay.Children.Add(root);
		overlay.Children.Add(pill);
		overlay.Children.Add(layout);
		layout.Children.Add(presenter);
		if (!grid)
			Grid.SetColumn(check, 0);
		layout.Children.Add(check);
		overlay.Children.Add(focus);

		string[] backgrounds = grid
			? new[]
			{
				"SubtleFillColorTransparentBrush", "SubtleFillColorSecondaryBrush", "SubtleFillColorTertiaryBrush",
				"SubtleFillColorTertiaryBrush", "SubtleFillColorTertiaryBrush", "SubtleFillColorSecondaryBrush",
			}
			: new[]
			{
				"SubtleFillColorTransparentBrush", "SubtleFillColorSecondaryBrush", "SubtleFillColorTertiaryBrush",
				"SubtleFillColorSecondaryBrush", "SubtleFillColorTertiaryBrush", "SubtleFillColorSecondaryBrush",
			};
		VisualState Common(string name, int index, string foreground, bool disabled = false)
		{
			var setters = new List<Setter>
			{
				ThemeSetter("Root.Background", backgrounds[index]),
				ThemeSetter("ContentPresenter.Foreground", foreground),
			};
			if (disabled)
				setters.Add(ValueSetter("Root.Opacity", 0.3));
			if (grid && name.StartsWith("Selected"))
			{
				setters.Add(ValueSetter("Root.BorderThickness", new Thickness(2)));
				setters.Add(ThemeSetter("Root.BorderBrush", name == "SelectedPointerOver" ? "AccentFillColorSecondaryBrush"
					: name == "SelectedPressed" ? "AccentFillColorTertiaryBrush"
					: name == "SelectedDisabled" ? "AccentFillColorDisabledBrush" : "AccentFillColorDefaultBrush"));
			}
			return State(name, setters.ToArray());
		}

		string hover = grid ? "TextFillColorSecondaryBrush" : "TextFillColorPrimaryBrush";
		string primary = "TextFillColorPrimaryBrush";
		return overlay.Groups(
			Group("CommonStates",
				State("Normal"),
				Common("PointerOver", 1, hover),
				Common("Pressed", 2, primary),
				Common("Selected", 3, primary),
				Common("SelectedPointerOver", 4, primary),
				Common("SelectedPressed", 5, primary),
				Common("Disabled", 0, "TextFillColorDisabledBrush", true),
				Common("SelectedDisabled", 3, "TextFillColorDisabledBrush", true)),
			Group("MultiSelectStates",
				State("MultiSelectDisabled"),
				State("MultiSelectEnabled", ValueSetter("CheckBox.Visibility", Visibility.Visible))),
			Group("SelectionIndicatorStates",
				State("SelectionIndicatorHidden"),
				State("SelectionIndicatorVisible", ValueSetter("SelectionIndicator.Opacity", 1.0))),
			Group("CheckStates",
				State("CheckUnchecked"),
				State("CheckChecked",
					ThemeSetter("CheckBox.Background", "AccentFillColorDefaultBrush"),
					ThemeSetter("CheckBox.BorderBrush", "AccentFillColorDefaultBrush"),
					ValueSetter("CheckGlyph.Opacity", 1.0))),
			Group("FocusStates",
				State("Unfocused"),
				State("Focused", ValueSetter("FocusVisual.Opacity", 1.0))));
	});
}
