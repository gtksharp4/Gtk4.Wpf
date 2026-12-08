using System;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace Windows.Web;

/// <summary>Supplies the stream of an <c>ms-local-stream</c> resource for <c>WebView.NavigateToLocalStreamUri</c>.</summary>
public interface IUriToStreamResolver
{
	/// <summary>The stream for <paramref name="uri"/> (read from its current position), or null when there is none.</summary>
	IAsyncOperation<IInputStream> UriToStreamAsync(Uri uri);
}
