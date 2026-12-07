using System;
using System.Collections.Generic;
using Player = global::Windows.Media.Playback.MediaPlayer;
using MediaPlayerState = global::Windows.Media.Playback.MediaPlayerState;
using Windows.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfThreading = System.Windows.Threading;

namespace Windows.UI.Xaml.Controls;

/// <summary>
/// The UWP media element, over the same player as <c>MediaPlayerElement</c>: GTK's media files, whatever media backend
/// the GTK runtime ships. The Windows build of the runtime has none that decodes a file, so there a source ends in
/// <c>MediaFailed</c>; Linux and macOS runtimes bring GStreamer or FFmpeg. <c>Volume</c> starts at 0.5 as in UWP.
/// <c>Markers</c> raise <c>MarkerReached</c> while playing (polled every 100 ms, so a marker fires up to one tick
/// late). <c>PosterSource</c>, <c>IsFullWindow</c>, <c>PlaybackRate</c>, <c>DefaultPlaybackRate</c>, <c>Balance</c>,
/// <c>AutoPlay</c> after the source opened, and the audio-stream, stereo 3D, effects, PlayTo, casting and protection
/// members do not exist or are stored only. The player is created when a source is set or playback is requested; leaving the tree stops it.
/// </summary>
public sealed partial class MediaElement : FrameworkElement
{
	const double DefaultVolume = 0.5;

	Player? _player;
	readonly TimelineMarkerCollection _markers = new TimelineMarkerCollection();
	readonly WpfThreading.DispatcherTimer _markerTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
	TimeSpan _lastPosition;
	RoutedEventHandler? _currentStateChanged;
	RoutedEventHandler? _mediaEnded;
	RoutedEventHandler? _mediaOpened;
	RoutedEventHandler? _volumeChanged;
	ExceptionRoutedEventHandler? _mediaFailed;
	TimelineMarkerRoutedEventHandler? _markerReached;

	public MediaElement()
	{
		_markerTimer.Tick += (s, e) => PollMarkers();
		Unloaded += (s, e) => Release();
	}

	public static DependencyProperty AreTransportControlsEnabledProperty { get; } = DependencyProperty.Register(
		nameof(AreTransportControlsEnabled), typeof(bool), typeof(MediaElement), new PropertyMetadata(false));

	public static DependencyProperty AutoPlayProperty { get; } = DependencyProperty.Register(
		nameof(AutoPlay), typeof(bool), typeof(MediaElement), new PropertyMetadata(true));

	public static DependencyProperty IsFullWindowProperty { get; } = DependencyProperty.Register(
		nameof(IsFullWindow), typeof(bool), typeof(MediaElement), new PropertyMetadata(false));

	public static DependencyProperty IsLoopingProperty { get; } = DependencyProperty.Register(
		nameof(IsLooping), typeof(bool), typeof(MediaElement), new PropertyMetadata(false));

	public static DependencyProperty IsMutedProperty { get; } = DependencyProperty.Register(
		nameof(IsMuted), typeof(bool), typeof(MediaElement), new PropertyMetadata(false));

	public static DependencyProperty PosterSourceProperty { get; } = DependencyProperty.Register(
		nameof(PosterSource), typeof(ImageSource), typeof(MediaElement), new PropertyMetadata(null!));

	public static DependencyProperty SourceProperty { get; } = DependencyProperty.Register(
		nameof(Source), typeof(Uri), typeof(MediaElement), new PropertyMetadata(null!));

	public static DependencyProperty StretchProperty { get; } = DependencyProperty.Register(
		nameof(Stretch), typeof(Stretch), typeof(MediaElement), new PropertyMetadata(Stretch.Uniform));

	public static DependencyProperty VolumeProperty { get; } = DependencyProperty.Register(
		nameof(Volume), typeof(double), typeof(MediaElement), new PropertyMetadata(DefaultVolume));

	/// <summary>Whether the <see cref="TransportControls"/> are shown over the video.</summary>
	public bool AreTransportControlsEnabled
	{
		get => (bool)GetValue(AreTransportControlsEnabledProperty);
		set => SetValue(AreTransportControlsEnabledProperty, value);
	}

	/// <summary>Whether a source starts playing when it opens; true at first, as in UWP.</summary>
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

	public bool IsLooping
	{
		get => (bool)GetValue(IsLoopingProperty);
		set => SetValue(IsLoopingProperty, value);
	}

	public bool IsMuted
	{
		get => (bool)GetValue(IsMutedProperty);
		set => SetValue(IsMutedProperty, value);
	}

	/// <summary>The markers; <see cref="MarkerReached"/> is raised as the position passes them.</summary>
	public TimelineMarkerCollection Markers => _markers;

	/// <summary>Stored only: no poster is drawn.</summary>
	public ImageSource PosterSource
	{
		get => (ImageSource)GetValue(PosterSourceProperty);
		set => SetValue(PosterSourceProperty, value);
	}

	/// <summary>What the element plays; setting it opens the source and, with <see cref="AutoPlay"/>, plays it.</summary>
	public Uri Source
	{
		get => (Uri)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	public Stretch Stretch
	{
		get => (Stretch)GetValue(StretchProperty);
		set => SetValue(StretchProperty, value);
	}

	/// <summary>The volume from 0 to 1; 0.5 at first.</summary>
	public double Volume
	{
		get => (double)GetValue(VolumeProperty);
		set => SetValue(VolumeProperty, value);
	}

	public MediaElementState CurrentState =>
		_player == null ? MediaElementState.Closed : (MediaElementState)(int)_player.CurrentState;

	public bool CanPause => _player?.CanPause == true;

	/// <summary>True once a source opened and has a duration.</summary>
	public bool CanSeek =>
		_player != null && NaturalDuration.HasTimeSpan && _player.CurrentState != MediaPlayerState.Closed;

	public double BufferingProgress => 0;

	public double DownloadProgress => _player != null && _player.CurrentState != MediaPlayerState.Closed
		&& _player.CurrentState != MediaPlayerState.Opening ? 1 : 0;

	public double DownloadProgressOffset => 0;

	public int NaturalVideoWidth => _player?.Engine.NaturalVideoWidth ?? 0;

	public int NaturalVideoHeight => _player?.Engine.NaturalVideoHeight ?? 0;

	public bool IsAudioOnly => _player != null && _player.CurrentState != MediaPlayerState.Closed
		&& _player.CurrentState != MediaPlayerState.Opening && !_player.Engine.HasVideo;

	/// <summary>The length of the open source; <c>Duration.Automatic</c> while none is open.</summary>
	public Duration NaturalDuration => _player != null && _player.NaturalDuration > TimeSpan.Zero
		? new Duration(_player.NaturalDuration) : Duration.Automatic;

	public TimeSpan Position
	{
		get => _player?.Position ?? TimeSpan.Zero;
		set
		{
			if (_player == null)
				return;
			_player.Position = value;
			_lastPosition = value;
		}
	}

	public event RoutedEventHandler CurrentStateChanged
	{
		add => _currentStateChanged += value;
		remove => _currentStateChanged -= value;
	}

	public event TimelineMarkerRoutedEventHandler MarkerReached
	{
		add => _markerReached += value;
		remove => _markerReached -= value;
	}

	public event RoutedEventHandler MediaEnded
	{
		add => _mediaEnded += value;
		remove => _mediaEnded -= value;
	}

	public event ExceptionRoutedEventHandler MediaFailed
	{
		add => _mediaFailed += value;
		remove => _mediaFailed -= value;
	}

	public event RoutedEventHandler MediaOpened
	{
		add => _mediaOpened += value;
		remove => _mediaOpened -= value;
	}

	public event RoutedEventHandler VolumeChanged
	{
		add => _volumeChanged += value;
		remove => _volumeChanged -= value;
	}

	/// <summary>Plays the source; with none set it does nothing.</summary>
	public void Play() => _player?.Play();

	public void Pause() => _player?.Pause();

	/// <summary>Stops and returns to the start.</summary>
	public void Stop()
	{
		_player?.Stop();
		_lastPosition = TimeSpan.Zero;
	}

	/// <summary>Plays <paramref name="stream"/>; <paramref name="mimeType"/> is ignored (GTK sniffs the content).</summary>
	public void SetSource(global::Windows.Storage.Streams.IRandomAccessStream stream, string mimeType) =>
		Playback.SetStreamSource(stream);

	Player Playback
	{
		get
		{
			if (_player != null)
				return _player;
			_player = new Player { AutoPlay = AutoPlay, Volume = Volume, IsMuted = IsMuted,
				IsLoopingEnabled = IsLooping };
			_player.Engine.Stretch = (Wpf.Media.Stretch)(int)Stretch;
			_player.CurrentStateChanged += (s, e) => OnStateChanged();
			_player.MediaOpened += (s, e) =>
			{
				_lastPosition = TimeSpan.Zero;
				_mediaOpened?.Invoke(this, new RoutedEventArgs());
			};
			_player.MediaEnded += (s, e) => _mediaEnded?.Invoke(this, new RoutedEventArgs());
			_player.MediaFailed += (s, e) => _mediaFailed?.Invoke(this, new ExceptionRoutedEventArgs(e.ErrorMessage));
			_player.VolumeChanged += (s, e) => _volumeChanged?.Invoke(this, new RoutedEventArgs());
			Rebuild();
			return _player;
		}
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == SourceProperty)
			Playback.SetUriSource((Uri?)value!);
		else if (dp == VolumeProperty && _player != null)
			_player.Volume = (double)value!;
		else if (dp == IsMutedProperty && _player != null)
			_player.IsMuted = (bool)value!;
		else if (dp == IsLoopingProperty && _player != null)
			_player.IsLoopingEnabled = (bool)value!;
		else if (dp == AutoPlayProperty && _player != null)
			_player.AutoPlay = (bool)value!;
		else if (dp == StretchProperty && _player != null)
			_player.Engine.Stretch = (Wpf.Media.Stretch)(int)(Stretch)value!;
		else if (dp == AreTransportControlsEnabledProperty || dp == TransportControlsProperty)
			UpdateTransport(dp, value);
	}

	// An element that leaves the tree stops playing and releases its marker timer, as the media of a UWP element does.
	void Release()
	{
		_markerTimer.Stop();
		_player?.Stop();
		_lastPosition = TimeSpan.Zero;
	}

	void OnStateChanged()
	{
		if (_player!.CurrentState == MediaPlayerState.Playing)
			_markerTimer.Start();
		else
			_markerTimer.Stop();
		if (_player.CurrentState == MediaPlayerState.Stopped || _player.CurrentState == MediaPlayerState.Closed)
			_lastPosition = TimeSpan.Zero;
		_currentStateChanged?.Invoke(this, new RoutedEventArgs());
	}

	// A marker fires when the position moves past it; seeking back re-arms the markers behind the new position.
	void PollMarkers()
	{
		if (_player == null || _markers.Count == 0)
			return;
		var now = _player.Position;
		if (now < _lastPosition)
			_lastPosition = now;
		var reached = new List<TimelineMarker>();
		foreach (var marker in _markers)
		{
			if (marker.Time > _lastPosition && marker.Time <= now)
				reached.Add(marker);
		}
		_lastPosition = now;
		reached.Sort((a, b) => a.Time.CompareTo(b.Time));
		foreach (var marker in reached)
			_markerReached?.Invoke(this, new TimelineMarkerRoutedEventArgs { Marker = marker });
	}
}
