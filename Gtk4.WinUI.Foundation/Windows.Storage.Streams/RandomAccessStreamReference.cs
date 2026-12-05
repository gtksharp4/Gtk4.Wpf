using System;
using System.IO;
using System.Net.Http;
using Windows.Foundation;
using Windows.Storage;

namespace Windows.Storage.Streams;

/// <summary>
/// A deferred stream: a file, a stream or a URI that is opened when <see cref="OpenReadAsync"/> is called. A URI
/// can use <c>file:</c>, <c>ms-appx:</c>, <c>ms-appdata:</c>, <c>http:</c> or <c>https:</c>; the web is read into
/// memory on each open.
/// </summary>
public sealed class RandomAccessStreamReference : IRandomAccessStreamReference
{
	readonly Func<IAsyncOperation<IRandomAccessStreamWithContentType>> _open;

	RandomAccessStreamReference(Func<IAsyncOperation<IRandomAccessStreamWithContentType>> open)
	{
		_open = open;
	}

	public static RandomAccessStreamReference CreateFromFile(IStorageFile file)
	{
		if (file == null)
			throw new ArgumentNullException(nameof(file));
		return new RandomAccessStreamReference(() => file.OpenReadAsync());
	}

	public static RandomAccessStreamReference CreateFromStream(IRandomAccessStream stream)
	{
		if (stream == null)
			throw new ArgumentNullException(nameof(stream));
		return new RandomAccessStreamReference(() => Async.Run(() => Reopen(stream)));
	}

	public static RandomAccessStreamReference CreateFromUri(Uri uri)
	{
		if (uri == null)
			throw new ArgumentNullException(nameof(uri));
		if (!uri.IsAbsoluteUri)
			throw new ArgumentException("The URI must be absolute.", nameof(uri));
		return new RandomAccessStreamReference(() => OpenUri(uri));
	}

	public IAsyncOperation<IRandomAccessStreamWithContentType> OpenReadAsync() => _open();

	static IRandomAccessStreamWithContentType Reopen(IRandomAccessStream stream)
	{
		string contentType = (stream as IContentTypeProvider)?.ContentType ?? string.Empty;
		IRandomAccessStream view;
		try
		{
			view = stream.CloneStream();
		}
		catch (NotSupportedException)
		{
			view = stream;
		}
		view.Seek(0);
		return view as IRandomAccessStreamWithContentType
			?? new StreamRandomAccessStream(view.AsStream(), contentType);
	}

	static IAsyncOperation<IRandomAccessStreamWithContentType> OpenUri(Uri uri)
	{
		switch (uri.Scheme)
		{
			case "ms-appx":
			case "ms-appdata":
				return Async.Run(() => StorageFile.GetFileFromApplicationUriAsync(uri).AsTask().GetAwaiter().GetResult()
					.OpenReadAsync().AsTask().GetAwaiter().GetResult());
			case "file":
				return Async.Run(() => StorageFile.GetFileFromPathAsync(uri.LocalPath).AsTask().GetAwaiter().GetResult()
					.OpenReadAsync().AsTask().GetAwaiter().GetResult());
			case "http":
			case "https":
				return Async.Run(() =>
				{
					using var client = new HttpClient();
					using var response = client.GetAsync(uri).GetAwaiter().GetResult();
					response.EnsureSuccessStatusCode();
					var bytes = response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
					string type = response.Content.Headers.ContentType?.MediaType ?? string.Empty;
					return (IRandomAccessStreamWithContentType)new StreamRandomAccessStream(new MemoryStream(bytes), type);
				});
			default:
				throw new NotSupportedException("The URI scheme " + uri.Scheme + " is not supported.");
		}
	}
}
