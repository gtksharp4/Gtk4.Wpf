using System;
using Microsoft.UI.Composition.SystemBackdrops;
using Windows.UI;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

public class Brush : DependencyObject
{
	protected Brush()
	{
	}

	public static DependencyProperty OpacityProperty { get; } = DependencyProperty.Register(
		nameof(Opacity), typeof(double), typeof(Brush), new PropertyMetadata(1.0));

	public double Opacity
	{
		get => (double)GetValue(OpacityProperty);
		set => SetValue(OpacityProperty, value);
	}

	internal virtual WpfMedia.Brush? ToWpfBrush() => null;
}

[Markup.ContentProperty(Name = "Color")]
public sealed class SolidColorBrush : Brush
{
	public SolidColorBrush()
	{
	}

	public SolidColorBrush(Color color)
	{
		Color = color;
	}

	public static DependencyProperty ColorProperty { get; } = DependencyProperty.Register(
		nameof(Color), typeof(Color), typeof(SolidColorBrush), new PropertyMetadata(default(Color)));

	public Color Color
	{
		get => (Color)GetValue(ColorProperty);
		set => SetValue(ColorProperty, value);
	}

	internal override WpfMedia.Brush? ToWpfBrush()
	{
		var brush = new WpfMedia.SolidColorBrush(Color.ToWpf());
		if (Opacity != 1.0)
			brush.Opacity = Opacity;
		return brush;
	}
}

public class ImageSource : DependencyObject
{
	internal ImageSource()
	{
	}
}

public class SystemBackdrop : DependencyObject
{
	protected SystemBackdrop()
	{
	}
}

/// <summary>Mica has no GTK counterpart: the backdrop is accepted and ignored.</summary>
public class MicaBackdrop : SystemBackdrop
{
	public MicaBackdrop()
	{
	}

	public static DependencyProperty KindProperty { get; } = DependencyProperty.Register(
		nameof(Kind), typeof(MicaKind), typeof(MicaBackdrop), new PropertyMetadata(MicaKind.Base));

	public MicaKind Kind
	{
		get => (MicaKind)GetValue(KindProperty);
		set => SetValue(KindProperty, value);
	}
}
