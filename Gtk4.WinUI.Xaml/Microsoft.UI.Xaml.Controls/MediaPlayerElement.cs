using global::Windows.Media.Playback;
using Player = global::Windows.Media.Playback.MediaPlayer;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Shows the video of a <see cref="global::Windows.Media.Playback.MediaPlayer"/> and plays <see cref="Source"/> through it. The
/// player is created on first use of <see cref="MediaPlayer"/> or <see cref="Source"/>. With <c>AreTransportControlsEnabled</c>
/// the <see cref="TransportControls"/> show over the bottom of the video and follow the player; <c>IsFullWindow</c> and
/// <c>PosterSource</c> are stored only. See <see cref="global::Windows.Media.Playback.MediaPlayer"/> for what plays on which OS.
/// </summary>
public partial class MediaPlayerElement : Control
{
	Player? _player;
	bool _ownsPlayer;

	public MediaPlayerElement()
	{
	}

	public static DependencyProperty AreTransportControlsEnabledProperty { get; } = DependencyProperty.Register(
		nameof(AreTransportControlsEnabled), typeof(bool), typeof(MediaPlayerElement), new PropertyMetadata(false));

	public static DependencyProperty AutoPlayProperty { get; } = DependencyProperty.Register(
		nameof(AutoPlay), typeof(bool), typeof(MediaPlayerElement), new PropertyMetadata(false));

	public static DependencyProperty IsFullWindowProperty { get; } = DependencyProperty.Register(
		nameof(IsFullWindow), typeof(bool), typeof(MediaPlayerElement), new PropertyMetadata(false));

	public static DependencyProperty MediaPlayerProperty { get; } = DependencyProperty.Register(
		nameof(MediaPlayer), typeof(Player), typeof(MediaPlayerElement), new PropertyMetadata(null!));

	public static DependencyProperty PosterSourceProperty { get; } = DependencyProperty.Register(
		nameof(PosterSource), typeof(ImageSource), typeof(MediaPlayerElement), new PropertyMetadata(null!));

	public static DependencyProperty SourceProperty { get; } = DependencyProperty.Register(
		nameof(Source), typeof(IMediaPlaybackSource), typeof(MediaPlayerElement), new PropertyMetadata(null!));

	public static DependencyProperty StretchProperty { get; } = DependencyProperty.Register(
		nameof(Stretch), typeof(Stretch), typeof(MediaPlayerElement), new PropertyMetadata(Stretch.Uniform));

	/// <summary>Whether the <see cref="TransportControls"/> are shown over the video.</summary>
	public bool AreTransportControlsEnabled
	{
		get => (bool)GetValue(AreTransportControlsEnabledProperty);
		set => SetValue(AreTransportControlsEnabledProperty, value);
	}

	/// <summary>Whether the element's own player starts playing when <see cref="Source"/> is set.</summary>
	public bool AutoPlay
	{
		get => (bool)GetValue(AutoPlayProperty);
		set => SetValue(AutoPlayProperty, value);
	}

	/// <summary>Stored only: there is no full-window mode.</summary>
	public bool IsFullWindow
	{
		get => (bool)GetValue(IsFullWindowProperty);
		set => SetValue(IsFullWindowProperty, value);
	}

	/// <summary>The player; the element creates one when none was set with <see cref="SetMediaPlayer"/>.</summary>
	public Player MediaPlayer
	{
		get
		{
			if (_player == null)
				Attach(new Player { AutoPlay = AutoPlay }, true);
			return _player!;
		}
	}

	/// <summary>Stored only: no poster is drawn.</summary>
	public ImageSource PosterSource
	{
		get => (ImageSource)GetValue(PosterSourceProperty);
		set => SetValue(PosterSourceProperty, value);
	}

	/// <summary>What the element plays; setting it plays through the element's player.</summary>
	public IMediaPlaybackSource Source
	{
		get => (IMediaPlaybackSource)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	public Stretch Stretch
	{
		get => (Stretch)GetValue(StretchProperty);
		set => SetValue(StretchProperty, value);
	}

	/// <summary>Shows <paramref name="mediaPlayer"/> in the element; the element no longer owns its previous player.</summary>
	public void SetMediaPlayer(Player mediaPlayer)
	{
		if (ReferenceEquals(mediaPlayer, _player))
			return;
		if (_ownsPlayer)
			_player?.Dispose();
		if (mediaPlayer == null)
		{
			_player = null;
			_ownsPlayer = false;
			Rebuild();
			SetValue(MediaPlayerProperty, null!);
			return;
		}
		Attach(mediaPlayer, false);
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == SourceProperty)
			MediaPlayer.Source = (IMediaPlaybackSource?)value;
		else if (dp == StretchProperty && _player != null)
			_player.Engine.Stretch = (global::System.Windows.Media.Stretch)(int)(Stretch)value!;
		else if (dp == AreTransportControlsEnabledProperty || dp == TransportControlsProperty)
			UpdateTransport(dp, value);
		else if (dp == AutoPlayProperty && _ownsPlayer)
			_player!.AutoPlay = (bool)value!;
	}

	void Attach(Player player, bool owned)
	{
		_player = player;
		_ownsPlayer = owned;
		player.Engine.Stretch = (global::System.Windows.Media.Stretch)(int)Stretch;
		Rebuild();
		SetValue(MediaPlayerProperty, player);
	}
}
