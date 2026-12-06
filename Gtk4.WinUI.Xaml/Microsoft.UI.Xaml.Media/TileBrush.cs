using System;
using Microsoft.UI.Xaml.Media.Imaging;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

/// <summary>Where a tile sits horizontally when it does not fill the area.</summary>
public enum AlignmentX
{
	Left = 0,
	Center = 1,
	Right = 2,
}

/// <summary>Where a tile sits vertically when it does not fill the area.</summary>
public enum AlignmentY
{
	Top = 0,
	Center = 1,
	Bottom = 2,
}

/// <summary>The base of the brushes that paint with a tile: <see cref="Stretch"/> and the alignment place it.</summary>
public class TileBrush : Brush
{
	protected TileBrush()
	{
	}

	public static DependencyProperty AlignmentXProperty { get; } = DependencyProperty.Register(
		nameof(AlignmentX), typeof(AlignmentX), typeof(TileBrush), new PropertyMetadata(AlignmentX.Center));

	public static DependencyProperty AlignmentYProperty { get; } = DependencyProperty.Register(
		nameof(AlignmentY), typeof(AlignmentY), typeof(TileBrush), new PropertyMetadata(AlignmentY.Center));

	public static DependencyProperty StretchProperty { get; } = DependencyProperty.Register(
		nameof(Stretch), typeof(Stretch), typeof(TileBrush), new PropertyMetadata(Stretch.Fill));

	public AlignmentX AlignmentX
	{
		get => (AlignmentX)GetValue(AlignmentXProperty);
		set => SetValue(AlignmentXProperty, value);
	}

	public AlignmentY AlignmentY
	{
		get => (AlignmentY)GetValue(AlignmentYProperty);
		set => SetValue(AlignmentYProperty, value);
	}

	public Stretch Stretch
	{
		get => (Stretch)GetValue(StretchProperty);
		set => SetValue(StretchProperty, value);
	}

	internal override void UpdatePeerBrush(WpfMedia.Brush peer)
	{
		var tile = (WpfMedia.TileBrush)peer;
		tile.Stretch = (WpfMedia.Stretch)(int)Stretch;
		tile.AlignmentX = (WpfMedia.AlignmentX)(int)AlignmentX;
		tile.AlignmentY = (WpfMedia.AlignmentY)(int)AlignmentY;
	}
}

/// <summary>
/// A brush that paints with an image. It follows its source: a source that finishes loading, is replaced or gets new
/// pixels repaints the elements that use the brush.
/// </summary>
public sealed class ImageBrush : TileBrush
{
	ImageSource? _hooked;
	RoutedEventHandler? _opened;
	ExceptionRoutedEventHandler? _failed;

	public ImageBrush()
	{
	}

	public static DependencyProperty ImageSourceProperty { get; } = DependencyProperty.Register(
		nameof(ImageSource), typeof(ImageSource), typeof(ImageBrush), new PropertyMetadata(null!));

	public ImageSource ImageSource
	{
		get => (ImageSource)GetValue(ImageSourceProperty);
		set => SetValue(ImageSourceProperty, value);
	}

	public event RoutedEventHandler ImageOpened
	{
		add => _opened += value;
		remove => _opened -= value;
	}

	public event ExceptionRoutedEventHandler ImageFailed
	{
		add => _failed += value;
		remove => _failed -= value;
	}

	internal override WpfMedia.Brush? CreatePeerBrush() => new WpfMedia.ImageBrush();

	internal override void UpdatePeerBrush(WpfMedia.Brush peer)
	{
		base.UpdatePeerBrush(peer);
		((WpfMedia.ImageBrush)peer).ImageSource = _hooked?.PeerSource;
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == ImageSourceProperty)
			Follow((ImageSource?)newValue);
		base.OnPropertyChangedCore(dp, oldValue, newValue);
	}

	void Follow(ImageSource? source)
	{
		if (_hooked != null)
		{
			_hooked.PeerSourceChanged -= RefreshPeerBrush;
			if (_hooked is BitmapImage oldBitmap)
			{
				oldBitmap.ImageOpened -= OnBitmapOpened;
				oldBitmap.ImageFailed -= OnBitmapFailed;
			}
			else if (_hooked is SvgImageSource oldSvg)
			{
				oldSvg.Opened -= OnSvgOpened;
				oldSvg.OpenFailed -= OnSvgFailed;
			}
		}
		_hooked = source;
		if (source == null)
			return;
		source.PeerSourceChanged += RefreshPeerBrush;
		if (source is BitmapImage bitmap)
		{
			bitmap.ImageOpened += OnBitmapOpened;
			bitmap.ImageFailed += OnBitmapFailed;
		}
		else if (source is SvgImageSource svg)
		{
			svg.Opened += OnSvgOpened;
			svg.OpenFailed += OnSvgFailed;
		}
	}

	void OnBitmapOpened(object sender, RoutedEventArgs e) => _opened?.Invoke(this, new RoutedEventArgs());

	void OnBitmapFailed(object sender, ExceptionRoutedEventArgs e) =>
		_failed?.Invoke(this, new ExceptionRoutedEventArgs(e.ErrorMessage));

	void OnSvgOpened(SvgImageSource sender, SvgImageSourceOpenedEventArgs e) => _opened?.Invoke(this, new RoutedEventArgs());

	void OnSvgFailed(SvgImageSource sender, SvgImageSourceFailedEventArgs e) =>
		_failed?.Invoke(this, new ExceptionRoutedEventArgs("The SVG image failed to load: " + e.Status));
}
