using System;
using Microsoft.UI.Composition.SystemBackdrops;
using Windows.UI;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

public partial class Brush : DependencyObject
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

	WpfMedia.Brush? _peerBrush;

	/// <summary>
	/// The persistent WPF brush: shared by every element that uses this brush. Its state follows later edits, but the
	/// WPF peers do not observe brush changes, so an element repaints only when something else refreshes it.
	/// </summary>
	internal WpfMedia.Brush? ToWpfBrush() => _peerBrush ??= Refresh(CreatePeerBrush());

	internal virtual WpfMedia.Brush? CreatePeerBrush() => null;

	/// <summary>Copies the state of this brush onto <paramref name="peer"/>.</summary>
	internal virtual void UpdatePeerBrush(WpfMedia.Brush peer)
	{
	}

	internal void RefreshPeerBrush()
	{
		if (_peerBrush != null)
			Refresh(_peerBrush);
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue) =>
		RefreshPeerBrush();

	WpfMedia.Brush? Refresh(WpfMedia.Brush? peer)
	{
		if (peer != null)
		{
			peer.Opacity = Opacity;
			ApplyTransforms(peer);
			UpdatePeerBrush(peer);
		}
		return peer;
	}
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

	internal override WpfMedia.Brush? CreatePeerBrush() => new WpfMedia.SolidColorBrush();

	internal override void UpdatePeerBrush(WpfMedia.Brush peer) =>
		((WpfMedia.SolidColorBrush)peer).Color = Color.ToWpf();
}

public partial class ImageSource : DependencyObject
{
	internal ImageSource()
	{
	}
}

public partial class SystemBackdrop : DependencyObject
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
