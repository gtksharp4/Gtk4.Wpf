using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.Web;

namespace Windows.UI.Xaml.Controls;

// NavigateToLocalStreamUri. The engines serve a mapped folder under a virtual host and nothing else, so the
// resolver is asked up front: the page and the relative resources it names (links, scripts, images, style sheets
// and their url() references, to a bounded count) are written to a temporary folder that is mapped to a host of
// the .invalid domain. Source and the navigation events report the ms-local-stream URI again.
public sealed partial class WebView
{
	internal const string LocalStreamScheme = "ms-local-stream";
	internal const int MaxLocalResources = 200;
	const string LocalHostSuffix = ".ms-local-stream.invalid";

	static readonly Regex AttributeReference = new Regex(
		"""(?:src|href|poster)\s*=\s*["']([^"'#?][^"']*)["']""", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	static readonly Regex CssReference = new Regex(
		"""url\(\s*["']?([^"')#?][^"')]*)["']?\s*\)|@import\s+["']([^"']+)["']""",
		RegexOptions.IgnoreCase | RegexOptions.Compiled);

	readonly Dictionary<string, string> _localHosts = new Dictionary<string, string>(StringComparer.Ordinal);
	readonly Dictionary<string, string> _localFolders = new Dictionary<string, string>(StringComparer.Ordinal);
	int _localSequence;

	/// <summary>
	/// The <c>ms-local-stream</c> URI of the resource <paramref name="relativePath"/> of the content named
	/// <paramref name="contentIdentifier"/> (the host is the package name and the hex form of the identifier).
	/// </summary>
	public Uri BuildLocalStreamUri(string contentIdentifier, string relativePath)
	{
		if (contentIdentifier == null)
			throw new ArgumentNullException(nameof(contentIdentifier));
		if (relativePath == null)
			throw new ArgumentNullException(nameof(relativePath));
		if (contentIdentifier.Length == 0)
			throw new ArgumentException("The content identifier is empty.", nameof(contentIdentifier));
		string hex = Convert.ToHexString(Encoding.UTF8.GetBytes(contentIdentifier)).ToLowerInvariant();
		return new Uri(LocalStreamScheme + "://" + AppIdentity.Current.Name + "_" + hex + "/" + relativePath.TrimStart('/'));
	}

	/// <summary>
	/// Navigates to an <c>ms-local-stream</c> URI whose resources <paramref name="streamResolver"/> supplies. The
	/// resolver is called for the page and for the relative resources found in HTML and CSS, before the page loads
	/// (not on demand): a resource the page only builds in script is not found. A page whose resolver gives no stream
	/// fails with <see cref="WebErrorStatus.NotFound"/>.
	/// </summary>
	public void NavigateToLocalStreamUri(Uri source, IUriToStreamResolver streamResolver)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		if (streamResolver == null)
			throw new ArgumentNullException(nameof(streamResolver));
		if (!source.IsAbsoluteUri || !string.Equals(source.Scheme, LocalStreamScheme, StringComparison.OrdinalIgnoreCase))
			throw new ArgumentException("The URI must use the ms-local-stream scheme.", nameof(source));
		_ = NavigateLocalAsync(source, streamResolver);
	}

	async Task NavigateLocalAsync(Uri source, IUriToStreamResolver resolver)
	{
		int sequence = ++_localSequence;
		string folder = Path.Combine(Path.GetTempPath(), "gtk4-uwp-localstream", Guid.NewGuid().ToString("N"));
		try
		{
			await MaterializeAsync(source, resolver, folder).ConfigureAwait(true);
		}
		catch (Exception)
		{
			TryDelete(folder);
			_navigationFailed?.Invoke(this, new WebViewNavigationFailedEventArgs(source, WebErrorStatus.NotFound));
			_navigationCompleted?.Invoke(this, new WebViewNavigationCompletedEventArgs(source, false, WebErrorStatus.NotFound));
			return;
		}
		// A newer navigation superseded this one while it was materializing.
		if (sequence != _localSequence)
		{
			TryDelete(folder);
			return;
		}
		string host = LocalVirtualHost(source.Host);
		_localHosts[host] = source.Host;
		if (_localFolders.TryGetValue(host, out var previous))
			TryDelete(previous);
		_localFolders[host] = folder;
		string target = "https://" + host + source.AbsolutePath + source.Query;
		WhenReady(engine =>
		{
			engine.SetVirtualHostNameToFolderMapping(host, folder, 1);
			engine.Navigate(target);
		}, source);
	}

	static string LocalVirtualHost(string host)
	{
		// A host label is at most 63 characters, and the package name plus the hex identifier can be longer.
		var hash = SHA256.HashData(Encoding.UTF8.GetBytes(host.ToLowerInvariant()));
		return "ls-" + Convert.ToHexString(hash, 0, 8).ToLowerInvariant() + LocalHostSuffix;
	}

	/// <summary>Writes the entry page and the resources it names into <paramref name="folder"/>.</summary>
	internal static async Task MaterializeAsync(Uri entry, IUriToStreamResolver resolver, string folder)
	{
		var queue = new Queue<Uri>();
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { entry.AbsolutePath };
		queue.Enqueue(entry);
		Directory.CreateDirectory(folder);
		int written = 0;
		bool first = true;
		while (queue.Count > 0 && written < MaxLocalResources)
		{
			var uri = queue.Dequeue();
			byte[]? data = null;
			try
			{
				data = await ReadAsync(resolver, uri).ConfigureAwait(true);
			}
			catch (Exception) when (!first)
			{
			}
			string relative = Uri.UnescapeDataString(uri.AbsolutePath).TrimStart('/');
			string? path = SafePath(folder, relative);
			if (data == null || path == null)
			{
				if (first)
					throw new FileNotFoundException("The resolver gave no stream for the page.");
				continue;
			}
			first = false;
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, data);
			written++;
			foreach (var next in References(uri, relative, data))
				if (seen.Add(next.AbsolutePath))
					queue.Enqueue(next);
		}
	}

	static async Task<byte[]?> ReadAsync(IUriToStreamResolver resolver, Uri uri)
	{
		var input = await resolver.UriToStreamAsync(uri).AsTask().ConfigureAwait(true);
		if (input == null)
			return null;
		using (input)
		using (var stream = input.AsStreamForRead())
		using (var memory = new MemoryStream())
		{
			await stream.CopyToAsync(memory).ConfigureAwait(true);
			return memory.ToArray();
		}
	}

	// The file for a resource path, or null when it is empty or would leave the folder.
	static string? SafePath(string folder, string relative)
	{
		if (relative.Length == 0 || relative.EndsWith("/", StringComparison.Ordinal))
			return null;
		string root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
		string full = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
		return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full : null;
	}

	static IEnumerable<Uri> References(Uri page, string relative, byte[] data)
	{
		string extension = Path.GetExtension(relative).ToLowerInvariant();
		IEnumerable<Regex> patterns;
		if (extension == ".html" || extension == ".htm" || extension == ".xhtml" || extension == ".svg")
			patterns = new[] { AttributeReference, CssReference };
		else if (extension == ".css")
			patterns = new[] { CssReference };
		else
			yield break;
		string text = Encoding.UTF8.GetString(data);
		foreach (var pattern in patterns)
		{
			foreach (Match match in pattern.Matches(text))
			{
				string reference = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
				if (reference.Length == 0 || reference.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
					|| reference.StartsWith("//", StringComparison.Ordinal))
					continue;
				if (Uri.TryCreate(page, reference, out var resolved)
					&& string.Equals(resolved.Scheme, LocalStreamScheme, StringComparison.OrdinalIgnoreCase)
					&& string.Equals(resolved.Host, page.Host, StringComparison.OrdinalIgnoreCase))
					yield return resolved;
			}
		}
	}

	// The ms-local-stream form of a page the engine reports under a mapped host.
	Uri? ToLocalStreamUri(Uri? uri)
	{
		if (uri != null && uri.Scheme == Uri.UriSchemeHttps && _localHosts.TryGetValue(uri.Host, out var host))
			return new Uri(LocalStreamScheme + "://" + host + uri.PathAndQuery + uri.Fragment);
		return uri;
	}

	void ReleaseLocalStreams()
	{
		foreach (var folder in _localFolders.Values)
			TryDelete(folder);
		_localFolders.Clear();
	}

	static void TryDelete(string folder)
	{
		try
		{
			if (Directory.Exists(folder))
				Directory.Delete(folder, true);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
		}
	}
}
