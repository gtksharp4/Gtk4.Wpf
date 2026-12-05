using System;
using System.IO;
using Windows.Foundation;
using Windows.Media.Playback;
using Windows.Storage;
using Windows.Storage.Streams;

namespace Windows.Media.Core;

public interface IMediaSource
{
}

public enum MediaSourceState
{
	Initial = 0,
	Opening = 1,
	Opened = 2,
	Failed = 3,
	Closed = 4,
}

public sealed class MediaSourceError
{
	internal MediaSourceError(Exception error)
	{
		ExtendedError = error;
	}

	public Exception ExtendedError { get; }
}

public sealed class MediaSourceOpenOperationCompletedEventArgs
{
	internal MediaSourceOpenOperationCompletedEventArgs(MediaSourceError? error)
	{
		Error = error!;
	}

	public MediaSourceError Error { get; }
}

public sealed class MediaSourceStateChangedEventArgs
{
	internal MediaSourceStateChangedEventArgs(MediaSourceState oldState, MediaSourceState newState)
	{
		OldState = oldState;
		NewState = newState;
	}

	public MediaSourceState NewState { get; }

	public MediaSourceState OldState { get; }
}

/// <summary>
/// A media location a <c>MediaPlayer</c> can play: a URI, a file, or a stream. A stream is copied to a temporary file,
/// which <see cref="Dispose"/> deletes, because GTK's media files open locations rather than streams.
/// <see cref="OpenAsync"/> only checks that a file source exists; whether it can be decoded is up to the GTK media
/// backend and reaches the player as <c>MediaFailed</c>.
/// </summary>
public sealed class MediaSource : IMediaPlaybackSource, IDisposable
{
	readonly Uri _location;
	readonly string? _temporaryFile;
	MediaSourceState _state;

	MediaSource(Uri location, Uri? publicUri, string? temporaryFile)
	{
		_location = location;
		Uri = publicUri!;
		_temporaryFile = temporaryFile;
	}

	/// <summary>The URI the source was made from; null for a file or a stream.</summary>
	public Uri Uri { get; }

	public MediaSourceState State => _state;

	public bool IsOpen => _state == MediaSourceState.Opened;

	/// <summary>Known once a player has opened the source; null before.</summary>
	public TimeSpan? Duration { get; internal set; }

	/// <summary>Where the player opens it from: the URI, the file, or the copy of the stream.</summary>
	internal Uri Location => _location;

	public event TypedEventHandler<MediaSource, MediaSourceOpenOperationCompletedEventArgs>? OpenOperationCompleted;

	public event TypedEventHandler<MediaSource, MediaSourceStateChangedEventArgs>? StateChanged;

	public static MediaSource CreateFromUri(Uri uri)
	{
		if (uri == null)
			throw new ArgumentNullException(nameof(uri));
		if (!uri.IsAbsoluteUri)
			throw new ArgumentException("The URI must be absolute.", nameof(uri));
		// GIO knows no ms-appx or ms-appdata scheme: the player opens the file they name.
		bool appUri = uri.Scheme.Equals("ms-appx", StringComparison.OrdinalIgnoreCase)
			|| uri.Scheme.Equals("ms-appdata", StringComparison.OrdinalIgnoreCase);
		return new MediaSource(appUri ? new Uri(StoragePaths.ResolveUri(uri)) : uri, uri, null);
	}

	public static MediaSource CreateFromStorageFile(IStorageFile file)
	{
		if (file == null)
			throw new ArgumentNullException(nameof(file));
		return new MediaSource(new Uri(file.Path), null, null);
	}

	public static MediaSource CreateFromStream(IRandomAccessStream stream, string contentType)
	{
		if (stream == null)
			throw new ArgumentNullException(nameof(stream));
		string path = Path.Combine(Path.GetTempPath(), "gtk4winui-media-" + Guid.NewGuid().ToString("N") + Extension(contentType));
		using (var file = File.Create(path))
		{
			var clone = stream.CloneStream();
			clone.Seek(0);
			var input = clone.AsStreamForRead();
			input.CopyTo(file);
		}
		return new MediaSource(new Uri(path), null, path);
	}

	public IAsyncAction OpenAsync() => Async.Run(() =>
	{
		Change(MediaSourceState.Opening);
		Exception? failure = null;
		if (_location.IsFile && !File.Exists(_location.LocalPath))
			failure = new FileNotFoundException("The media file was not found.", _location.LocalPath);
		Change(failure == null ? MediaSourceState.Opened : MediaSourceState.Failed);
		OpenOperationCompleted?.Invoke(this, new MediaSourceOpenOperationCompletedEventArgs(
			failure == null ? null : new MediaSourceError(failure)));
		if (failure != null)
			throw failure;
	});

	/// <summary>Closes the source and deletes the copy of a stream.</summary>
	public void Dispose()
	{
		if (_state == MediaSourceState.Closed)
			return;
		Change(MediaSourceState.Closed);
		if (_temporaryFile != null && File.Exists(_temporaryFile))
		{
			try
			{
				File.Delete(_temporaryFile);
			}
			catch (IOException)
			{
				// Still open in a player: the system temp folder cleans it up.
			}
		}
	}

	void Change(MediaSourceState next)
	{
		var old = _state;
		_state = next;
		if (old != next)
			StateChanged?.Invoke(this, new MediaSourceStateChangedEventArgs(old, next));
	}

	static string Extension(string? contentType)
	{
		switch ((contentType ?? string.Empty).ToLowerInvariant())
		{
			case "audio/wav":
			case "audio/x-wav":
			case "audio/wave":
				return ".wav";
			case "audio/mpeg":
			case "audio/mp3":
				return ".mp3";
			case "audio/ogg":
				return ".ogg";
			case "audio/flac":
				return ".flac";
			case "audio/mp4":
			case "audio/aac":
				return ".m4a";
			case "video/mp4":
				return ".mp4";
			case "video/webm":
				return ".webm";
			case "video/ogg":
				return ".ogv";
			case "video/x-matroska":
				return ".mkv";
			default:
				return ".bin";
		}
	}
}
