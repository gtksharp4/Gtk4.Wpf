using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// An element that shows a <see cref="Media.SystemBackdrop"/> behind itself. GTK has no system backdrop material, so
/// the element draws a flat fill of the theme's base layer colour with <see cref="CornerRadius"/>, whatever the
/// backdrop is; <see cref="SystemBackdrop"/> is kept.
/// </summary>
public class SystemBackdropElement : FrameworkElement
{
	public SystemBackdropElement()
	{
		ApplyFill();
	}

	public static DependencyProperty CornerRadiusProperty { get; } = DependencyProperty.Register(
		nameof(CornerRadius), typeof(CornerRadius), typeof(SystemBackdropElement),
		new PropertyMetadata(default(CornerRadius)));

	public static DependencyProperty SystemBackdropProperty { get; } = DependencyProperty.Register(
		nameof(SystemBackdrop), typeof(SystemBackdrop), typeof(SystemBackdropElement), new PropertyMetadata(null!));

	public CornerRadius CornerRadius
	{
		get => (CornerRadius)GetValue(CornerRadiusProperty);
		set => SetValue(CornerRadiusProperty, value);
	}

	public SystemBackdrop SystemBackdrop
	{
		get => (SystemBackdrop)GetValue(SystemBackdropProperty);
		set => SetValue(SystemBackdropProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Border();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == CornerRadiusProperty)
		{
			((WpfC.Border)Peer).CornerRadius = ((CornerRadius)value!).ToWpf();
		}
	}

	void ApplyFill() =>
		((WpfC.Border)Peer).Background = FluentBrush.Get(this, "SolidBackgroundFillColorBaseBrush").ToWpf();

	internal override void OnActualThemeChangedCore(ElementTheme theme) => ApplyFill();
}
