using System;
using global::Windows.Foundation;
using global::Windows.Media.Core;
using WpfC = System.Windows.Controls;

namespace Windows.Media.Playback;

public enum MediaPlayerError
{
	Unknown = 0,
	Aborted = 1,
	NetworkError = 2,
	DecodingError = 3,
	SourceNotSupported = 4,
}

public enum MediaPlayerState
{
	Closed = 0,
	Opening = 1,
	Buffering = 2,
	Playing = 3,
	Paused = 4,
	Stopped = 5,
}

public sealed class MediaPlayerFailedEventArgs
{
	internal MediaPlayerFailedEventArgs(MediaPlayerError error, string message, Exception? exception)
	{
		Error = error;
		ErrorMessage = message;
		ExtendedErrorCode = exception!;
	}

	public MediaPlayerError Error { get; }

	public string ErrorMessage { get; }

	public Exception ExtendedErrorCode { get; }
}

/// <summary>
/// Plays a <see cref="MediaSource"/> through GTK's media files, whatever media backend the GTK runtime ships. The
/// Windows build of the runtime has none that decodes a file, so there <c>Play</c> ends in <c>MediaFailed</c> with
/// <see cref="MediaPlayerError.SourceNotSupported"/> instead of sound; Linux and macOS runtimes bring GStreamer or
/// FFmpeg. <c>Source</c> accepts only a <see cref="MediaSource"/> (no playback items or lists); the audio, video and
/// timeline members the layer does not implement do not exist. Events arrive on the thread that created the player.
/// </summary>
public sealed class MediaPlayer : IDisposable
{
	readonly WpfC.MediaElement _engine = new WpfC.MediaElement
	{
		LoadedBehavior = WpfC.MediaState.Manual,
		UnloadedBehavior = WpfC.MediaState.Manual,
		Volume = 1.0,
	};

	IMediaPlaybackSource? _source;
	MediaPlayerState _state = MediaPlayerState.Closed;
	bool _autoPlay;
	bool _looping;
	bool _opened;
	bool _playRequested;
	bool _disposed;
	double _volume = 1.0;
	bool _muted;

	public MediaPlayer()
	{
		_engine.MediaOpened += (s, e) => Opened();
		_engine.MediaEnded += (s, e) => Ended();
		_engine.MediaFailed += (s, e) => Failed(e.ErrorException);
		// The stream is created with the GTK widget.
		_ = _engine.Widget;
	}

	/// <summary>The engine element, shown by a <c>MediaPlayerElement</c>.</summary>
	internal WpfC.MediaElement Engine => _engine;

	public IMediaPlaybackSource? Source
	{
		get => _source;
		set
		{
			ThrowIfDisposed();
			if (value != null && !(value is MediaSource))
				throw new ArgumentException("Only a MediaSource can be played.", nameof(value));
			_source = value;
			_opened = false;
			if (value is MediaSource media)
			{
				_playRequested = _autoPlay;
				SetState(MediaPlayerState.Opening);
				_engine.Source = media.Location;
				if (_playRequested)
					_engine.Play();
			}
			else
			{
				_playRequested = false;
				_engine.Close();
				_engine.Source = null;
				SetState(MediaPlayerState.Closed);
			}
			SourceChanged?.Invoke(this, new object());
		}
	}

	public bool AutoPlay
	{
		get => _autoPlay;
		set
		{
			_autoPlay = value;
			// AutoPlay set after the source (XAML attribute order) still applies to a source that is opening.
			if (value && _source != null && !_opened)
				_playRequested = true;
		}
	}

	public bool IsLoopingEnabled
	{
		get => _looping;
		set => _looping = value;
	}

	public bool IsMuted
	{
		get => _muted;
		set
		{
			_muted = value;
			_engine.IsMuted = value;
			IsMutedChanged?.Invoke(this, new object());
		}
	}

	/// <summary>The volume from 0 to 1; 1 at first.</summary>
	public double Volume
	{
		get => _volume;
		set
		{
			_volume = Math.Max(0, Math.Min(1, value));
			_engine.Volume = _volume;
			VolumeChanged?.Invoke(this, new object());
		}
	}

	public TimeSpan Position
	{
		get => _engine.Position;
		set => _engine.Position = value;
	}

	public TimeSpan NaturalDuration =>
		_engine.NaturalDuration.HasTimeSpan ? _engine.NaturalDuration.TimeSpan : TimeSpan.Zero;

	public MediaPlayerState CurrentState => _state;

	public bool CanPause => _opened && _engine.CanPause;

	public event TypedEventHandler<MediaPlayer, object>? CurrentStateChanged;

	public event TypedEventHandler<MediaPlayer, object>? IsMutedChanged;

	public event TypedEventHandler<MediaPlayer, object>? MediaEnded;

	public event TypedEventHandler<MediaPlayer, MediaPlayerFailedEventArgs>? MediaFailed;

	public event TypedEventHandler<MediaPlayer, object>? MediaOpened;

	public event TypedEventHandler<MediaPlayer, object>? SourceChanged;

	public event TypedEventHandler<MediaPlayer, object>? VolumeChanged;

	public void Play()
	{
		ThrowIfDisposed();
		if (_source == null)
			return;
		_playRequested = true;
		_engine.Play();
		if (_opened)
			SetState(MediaPlayerState.Playing);
	}

	public void Pause()
	{
		ThrowIfDisposed();
		_playRequested = false;
		_engine.Pause();
		if (_opened)
			SetState(MediaPlayerState.Paused);
	}

	/// <summary>Stops playback and returns to the start (used by the UWP MediaElement).</summary>
	internal void Stop()
	{
		ThrowIfDisposed();
		_playRequested = false;
		_engine.Stop();
		if (_opened)
			SetState(MediaPlayerState.Stopped);
	}

	public void SetUriSource(Uri value) => Source = value == null ? null : MediaSource.CreateFromUri(value);

	public void SetFileSource(global::Windows.Storage.IStorageFile file) =>
		Source = file == null ? null : MediaSource.CreateFromStorageFile(file);

	public void SetStreamSource(global::Windows.Storage.Streams.IRandomAccessStream stream) =>
		Source = stream == null ? null : MediaSource.CreateFromStream(stream, string.Empty);

	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		_engine.Close();
		SetState(MediaPlayerState.Closed);
	}

	internal void Opened()
	{
		_opened = true;
		if (_source is MediaSource media && _engine.NaturalDuration.HasTimeSpan)
			media.Duration = _engine.NaturalDuration.TimeSpan;
		if (_playRequested)
		{
			_engine.Play();
			SetState(MediaPlayerState.Playing);
		}
		else
		{
			SetState(MediaPlayerState.Paused);
		}
		MediaOpened?.Invoke(this, new object());
	}

	void Ended()
	{
		MediaEnded?.Invoke(this, new object());
		if (_looping)
		{
			_engine.Position = TimeSpan.Zero;
			_engine.Play();
		}
		else
		{
			SetState(MediaPlayerState.Stopped);
		}
	}

	void Failed(Exception error)
	{
		_opened = false;
		SetState(MediaPlayerState.Closed);
		// A missing file and a file no backend decodes both mean this source cannot be played.
		MediaFailed?.Invoke(this, new MediaPlayerFailedEventArgs(MediaPlayerError.SourceNotSupported, error.Message, error));
	}

	void SetState(MediaPlayerState state)
	{
		if (_state == state)
			return;
		_state = state;
		CurrentStateChanged?.Invoke(this, new object());
	}

	void ThrowIfDisposed()
	{
		if (_disposed)
			throw new ObjectDisposedException(nameof(MediaPlayer));
	}
}
