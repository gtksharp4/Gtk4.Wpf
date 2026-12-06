using Microsoft.UI.Xaml.Markup;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The control a <see cref="Flyout"/> shows its Content in: a card with the surface fill, the flyout border, rounded
/// corners and padding, sized between 320 and 456 epx. It is a templated control, so a
/// <see cref="Flyout.FlyoutPresenterStyle"/> (setters for Background, Padding, MaxWidth, ... or a Template) changes it.
/// </summary>
public partial class FlyoutPresenter : ContentControl
{
	public FlyoutPresenter()
	{
		HorizontalContentAlignment = HorizontalAlignment.Stretch;
		VerticalContentAlignment = VerticalAlignment.Stretch;
		RefreshStyle();
	}

	public static DependencyProperty IsDefaultShadowEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsDefaultShadowEnabled), typeof(bool), typeof(FlyoutPresenter), new PropertyMetadata(true));

	/// <summary>
	/// Stored only: the flyout card of the GTK overlay is drawn without a drop shadow, whatever the value, because a
	/// blurred shadow per open flyout costs a GTK blur surface.
	/// </summary>
	public bool IsDefaultShadowEnabled
	{
		get => (bool)GetValue(IsDefaultShadowEnabledProperty);
		set => SetValue(IsDefaultShadowEnabledProperty, value);
	}
}

/// <summary>The default style of the presenters of the flyouts (generic.xaml of the presenter types).</summary>
[GenericStyleProvider]
static class FlyoutPresenterStyles
{
	static void Register()
	{
		GenericStyles.Register(typeof(FlyoutPresenter), () =>
		{
			var style = new Style(typeof(FlyoutPresenter));
			style.Setters.Add(new Setter(Control.BackgroundProperty, new ThemeRef("SolidBackgroundFillColorSecondaryBrush")));
			style.Setters.Add(new Setter(Control.BorderBrushProperty, new ThemeRef("SurfaceStrokeColorFlyoutBrush")));
			style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
			style.Setters.Add(new Setter(Control.CornerRadiusProperty, new CornerRadius(8)));
			style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(16)));
			style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 320.0));
			style.Setters.Add(new Setter(FrameworkElement.MaxWidthProperty, 456.0));
			style.Setters.Add(new Setter(FrameworkElement.MaxHeightProperty, 756.0));
			style.Setters.Add(new Setter(Control.TemplateProperty, GtkTemplateRuntime.CreateControlTemplate(
				typeof(FlyoutPresenter), owner =>
				{
					var frame = new Border { Name = "LayoutRoot" }
						.Bind(Border.BackgroundProperty, nameof(Control.Background))
						.Bind(Border.BorderBrushProperty, nameof(Control.BorderBrush))
						.Bind(Border.BorderThicknessProperty, nameof(Control.BorderThickness))
						.Bind(Border.CornerRadiusProperty, nameof(Control.CornerRadius))
						.Bind(Border.PaddingProperty, nameof(Control.Padding));
					frame.Child = new ContentPresenter { Name = "ContentPresenter" }
						.Bind(ContentPresenter.HorizontalContentAlignmentProperty, nameof(Control.HorizontalContentAlignment))
						.Bind(ContentPresenter.VerticalContentAlignmentProperty, nameof(Control.VerticalContentAlignment));
					return frame;
				})));
			return style;
		});
	}
}
