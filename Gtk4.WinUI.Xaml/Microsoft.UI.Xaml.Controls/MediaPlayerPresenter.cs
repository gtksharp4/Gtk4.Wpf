using Microsoft.UI.Xaml.Media;
using Player = global::Windows.Media.Playback.MediaPlayer;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Shows the video of a <see cref="global::Windows.Media.Playback.MediaPlayer"/> (the part of a MediaPlayerElement without
/// its controls). A player has one video surface: it can be shown by one presenter or element at a time. IsFullWindow is
/// stored; the presenter does not take over the window.
/// </summary>
public class MediaPlayerPresenter : FrameworkElement
{
	Player? _shown;

	public MediaPlayerPresenter()
	{
	}

	public static DependencyProperty IsFullWindowProperty { get; } = DependencyProperty.Register(
		nameof(IsFullWindow), typeof(bool), typeof(MediaPlayerPresenter), new PropertyMetadata(false));

	public static DependencyProperty MediaPlayerProperty { get; } = DependencyProperty.Register(
		nameof(MediaPlayer), typeof(Player), typeof(MediaPlayerPresenter), new PropertyMetadata(null!));

	public static DependencyProperty StretchProperty { get; } = DependencyProperty.Register(
		nameof(Stretch), typeof(Stretch), typeof(MediaPlayerPresenter), new PropertyMetadata(Stretch.Uniform));

	public bool IsFullWindow
	{
		get => (bool)GetValue(IsFullWindowProperty);
		set => SetValue(IsFullWindowProperty, value);
	}

	public Player MediaPlayer
	{
		get => (Player)GetValue(MediaPlayerProperty);
		set => SetValue(MediaPlayerProperty, value);
	}

	public Stretch Stretch
	{
		get => (Stretch)GetValue(StretchProperty);
		set => SetValue(StretchProperty, value);
	}

	internal override global::System.Windows.FrameworkElement CreatePeer() => new WpfC.ContentControl();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (WpfC.ContentControl)Peer;
		if (dp == MediaPlayerProperty)
		{
			if (_shown != null && ReferenceEquals(peer.Content, _shown.Engine))
				peer.Content = null;
			_shown = (Player?)value;
			if (_shown != null)
			{
				_shown.Engine.Stretch = (global::System.Windows.Media.Stretch)(int)Stretch;
				peer.Content = _shown.Engine;
			}
		}
		else if (dp == StretchProperty && _shown != null)
			_shown.Engine.Stretch = (global::System.Windows.Media.Stretch)(int)(Stretch)value!;
	}
}
