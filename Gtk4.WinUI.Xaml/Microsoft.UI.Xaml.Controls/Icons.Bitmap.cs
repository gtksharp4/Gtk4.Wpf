using System;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// An icon drawn from the image at <see cref="UriSource"/> (a file, <c>ms-appx:</c> or <c>file:</c> URI). The image
/// keeps its own colours: <see cref="ShowAsMonochrome"/> (default true in WinUI, which draws the alpha mask in the
/// Foreground) is stored but the layer does not tint.
/// </summary>
public class BitmapIcon : IconElement
{
	ImageSource? _hooked;
	Action? _handler;

	public BitmapIcon()
	{
	}

	public static DependencyProperty ShowAsMonochromeProperty { get; } = DependencyProperty.Register(
		nameof(ShowAsMonochrome), typeof(bool), typeof(BitmapIcon), new PropertyMetadata(true));

	public static DependencyProperty UriSourceProperty { get; } = DependencyProperty.Register(
		nameof(UriSource), typeof(Uri), typeof(BitmapIcon), new PropertyMetadata(null!));

	public bool ShowAsMonochrome
	{
		get => (bool)GetValue(ShowAsMonochromeProperty);
		set => SetValue(ShowAsMonochromeProperty, value);
	}

	public Uri UriSource
	{
		get => (Uri)GetValue(UriSourceProperty);
		set => SetValue(UriSourceProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => ImageIconPeer.Create();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp != UriSourceProperty)
			return;
		ImageIconPeer.Show((WpfC.Image)Peer, ref _hooked, ref _handler, value is Uri uri ? new BitmapImage(uri) : null);
	}
}

/// <summary>An icon that shows an <see cref="ImageSource"/>.</summary>
public class ImageIcon : IconElement
{
	ImageSource? _hooked;
	Action? _handler;

	public ImageIcon()
	{
	}

	public static DependencyProperty SourceProperty { get; } = DependencyProperty.Register(
		nameof(Source), typeof(ImageSource), typeof(ImageIcon), new PropertyMetadata(null!));

	public ImageSource Source
	{
		get => (ImageSource)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => ImageIconPeer.Create();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == SourceProperty)
			ImageIconPeer.Show((WpfC.Image)Peer, ref _hooked, ref _handler, (ImageSource?)value);
	}
}

/// <summary>The icon source of a <see cref="BitmapIcon"/>; see there for what ShowAsMonochrome does.</summary>
public class BitmapIconSource : IconSource
{
	public BitmapIconSource()
	{
	}

	public static DependencyProperty ShowAsMonochromeProperty { get; } = DependencyProperty.Register(
		nameof(ShowAsMonochrome), typeof(bool), typeof(BitmapIconSource), new PropertyMetadata(true));

	public static DependencyProperty UriSourceProperty { get; } = DependencyProperty.Register(
		nameof(UriSource), typeof(Uri), typeof(BitmapIconSource), new PropertyMetadata(null!));

	public bool ShowAsMonochrome
	{
		get => (bool)GetValue(ShowAsMonochromeProperty);
		set => SetValue(ShowAsMonochromeProperty, value);
	}

	public Uri UriSource
	{
		get => (Uri)GetValue(UriSourceProperty);
		set => SetValue(UriSourceProperty, value);
	}
}

/// <summary>The Image peer the picture icons share, and the wiring of an image source to it.</summary>
static class ImageIconPeer
{
	public static Wpf.FrameworkElement Create() => new WpfC.Image
	{
		Stretch = global::System.Windows.Media.Stretch.Uniform,
		HorizontalAlignment = Wpf.HorizontalAlignment.Center,
		VerticalAlignment = Wpf.VerticalAlignment.Center,
	};

	/// <summary>Shows <paramref name="source"/> in the peer and follows its changes.</summary>
	public static void Show(
		WpfC.Image peer, ref ImageSource? hooked, ref Action? handler, ImageSource? source)
	{
		if (hooked != null && handler != null)
			hooked.PeerSourceChanged -= handler;
		peer.Source = source?.PeerSource!;
		hooked = source;
		handler = null;
		if (source != null)
		{
			handler = () => peer.Source = source.PeerSource!;
			source.PeerSourceChanged += handler;
		}
	}
}
