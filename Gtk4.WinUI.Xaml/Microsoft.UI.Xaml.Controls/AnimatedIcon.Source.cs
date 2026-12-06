using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// <see cref="Source"/> draws the animated visual of an IAnimatedVisualSource2 in place of the fallback icon. The
/// visual is scaled to fit the icon (uniform); with no Width or Height set the icon takes the natural size of the
/// visual. A solid Foreground colour is passed to the source as <c>SetColorProperty("Foreground", color)</c>. The
/// <see cref="State"/> attached property, set on the icon or on an ancestor, plays the transition from the previous
/// state: the progress runs between the source's markers "{previous}To{new}_Start" and "{previous}To{new}_End"; with
/// no such markers the progress stays where it is. The icon does not mirror for right-to-left. When the source gives
/// no visual the fallback icon is shown.
/// </summary>
public partial class AnimatedIcon
{
	static readonly List<WeakReference<AnimatedIcon>> _playing = new List<WeakReference<AnimatedIcon>>();
	AnimatedVisualHost? _host;
	bool _registered;
	bool _sizedWidth;
	bool _sizedHeight;

	public static DependencyProperty SourceProperty { get; } = DependencyProperty.Register(
		nameof(Source), typeof(IAnimatedVisualSource2), typeof(AnimatedIcon), new PropertyMetadata(null!));

	public IAnimatedVisualSource2 Source
	{
		get => (IAnimatedVisualSource2)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	bool SourceLoaded => _host?.Visual != null;

	void ApplySourcePeer(DependencyProperty dp)
	{
		if (dp == SourceProperty)
			LoadSource();
		else if (dp == ForegroundProperty)
			PassForeground();
	}

	void LoadSource()
	{
		_host ??= new AnimatedVisualHost(this, () => { });
		var source = Source;
		bool loaded = _host.Load(source);
		var peer = TextPeer;
		if (loaded)
		{
			peer.Text = string.Empty;
			var natural = _host.NaturalSize;
			if (double.IsNaN(Width) && natural.X > 0)
			{
				peer.Width = natural.X;
				_sizedWidth = true;
			}
			if (double.IsNaN(Height) && natural.Y > 0)
			{
				peer.Height = natural.Y;
				_sizedHeight = true;
			}
			peer.SizeChanged -= PeerSizeChanged;
			peer.SizeChanged += PeerSizeChanged;
			PassForeground();
			_host.Arrange(new Size(peer.ActualWidth, peer.ActualHeight), Stretch.Uniform);
			_host.SetProgress(0);
			if (!_registered)
			{
				_registered = true;
				lock (_playing)
					_playing.Add(new WeakReference<AnimatedIcon>(this));
			}
		}
		else
		{
			peer.SizeChanged -= PeerSizeChanged;
			if (_sizedWidth)
			{
				_sizedWidth = false;
				peer.ClearValue(global::System.Windows.FrameworkElement.WidthProperty);
			}
			if (_sizedHeight)
			{
				_sizedHeight = false;
				peer.ClearValue(global::System.Windows.FrameworkElement.HeightProperty);
			}
			ApplyToPeer(FallbackIconSourceProperty, FallbackIconSource);
		}
	}

	void PeerSizeChanged(object sender, global::System.Windows.SizeChangedEventArgs e) =>
		_host?.Arrange(new Size(TextPeer.ActualWidth, TextPeer.ActualHeight), Stretch.Uniform);

	void PassForeground()
	{
		if (Source != null && SourceLoaded && Foreground is SolidColorBrush solid)
			Source.SetColorProperty("Foreground", solid.Color);
	}

	static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		string from = (string)e.OldValue ?? string.Empty, to = (string)e.NewValue ?? string.Empty;
		AnimatedIcon[] icons;
		lock (_playing)
		{
			_playing.RemoveAll(r => !r.TryGetTarget(out _));
			icons = _playing.ConvertAll(r => r.TryGetTarget(out var icon) ? icon : null!).ToArray();
		}
		foreach (var icon in icons)
			if (icon.SourceLoaded && IsSelfOrAncestor(d, icon))
				icon.PlayTransition(from, to);
	}

	static bool IsSelfOrAncestor(DependencyObject candidate, AnimatedIcon icon)
	{
		for (DependencyObject? node = icon; node != null; node = (node as FrameworkElement)?.Parent)
			if (ReferenceEquals(node, candidate))
				return true;
		return false;
	}

	void PlayTransition(string from, string to)
	{
		var markers = Source.Markers;
		string transition = from + "To" + to;
		if (markers != null && markers.TryGetValue(transition + "_Start", out double start)
			&& markers.TryGetValue(transition + "_End", out double end))
			_ = _host!.Play(start, end, false, 1);
	}
}
