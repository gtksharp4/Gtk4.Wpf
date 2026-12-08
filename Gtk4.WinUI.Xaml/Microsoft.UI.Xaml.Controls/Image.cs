using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public sealed partial class Image : FrameworkElement
{
	ImageSource? _hooked;
	RoutedEventHandler? _opened;
	ExceptionRoutedEventHandler? _failed;

	public Image()
	{
	}

	public static DependencyProperty NineGridProperty { get; } = DependencyProperty.Register(
		nameof(NineGrid), typeof(Thickness), typeof(Image), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty SourceProperty { get; } = DependencyProperty.Register(
		nameof(Source), typeof(ImageSource), typeof(Image), new PropertyMetadata(null!));

	public static DependencyProperty StretchProperty { get; } = DependencyProperty.Register(
		nameof(Stretch), typeof(Stretch), typeof(Image), new PropertyMetadata(Stretch.Uniform));

	/// <summary>Stored only: GTK has no nine-grid image scaling.</summary>
	public Thickness NineGrid
	{
		get => (Thickness)GetValue(NineGridProperty);
		set => SetValue(NineGridProperty, value);
	}

	public ImageSource Source
	{
		get => (ImageSource)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	public Stretch Stretch
	{
		get => (Stretch)GetValue(StretchProperty);
		set => SetValue(StretchProperty, value);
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

	/// <summary>
	/// The image as content for a cast receiver. GTK has no casting stack (no receiver can be discovered or reached),
	/// so there is no source to hand out: the result is <see langword="null"/>, the answer of a system that has no
	/// casting support.
	/// </summary>
	public global::Windows.Media.Casting.CastingSource GetAsCastingSource() => null!;

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Image();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (WpfC.Image)Peer;
		if (dp == StretchProperty)
			peer.Stretch = (global::System.Windows.Media.Stretch)(int)(Stretch)value!;
		else if (dp == SourceProperty)
		{
			if (_hooked != null) _hooked.PeerSourceChanged -= OnSourceChanged;
			if (_hooked is Media.Imaging.BitmapImage old)
			{
				old.ImageOpened -= OnBitmapOpened;
				old.ImageFailed -= OnBitmapFailed;
			}
			_hooked = (ImageSource?)value;
			if (_hooked != null) _hooked.PeerSourceChanged += OnSourceChanged;
			if (_hooked is Media.Imaging.BitmapImage now)
			{
				now.ImageOpened += OnBitmapOpened;
				now.ImageFailed += OnBitmapFailed;
			}
			OnSourceChanged();
		}
	}

	void OnBitmapOpened(object sender, RoutedEventArgs e) =>
		_opened?.Invoke(this, new RoutedEventArgs { OriginalSource = this });

	void OnBitmapFailed(object sender, ExceptionRoutedEventArgs e) =>
		_failed?.Invoke(this, new ExceptionRoutedEventArgs(e.ErrorMessage) { OriginalSource = this });

	void OnSourceChanged() => ((WpfC.Image)Peer).Source = _hooked?.PeerSource!;
}
