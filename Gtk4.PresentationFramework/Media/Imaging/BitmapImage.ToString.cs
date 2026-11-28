namespace System.Windows.Media.Imaging;

public sealed partial class BitmapImage
{
	/// <summary>
	/// The <see cref="UriSource"/> as WPF's <c>BitmapImage</c> converts to string (an absolute URI unescaped,
	/// a relative one as written); the base text when the image has no URI.
	/// </summary>
	public override string ToString() =>
		UriSource is { } uri
			? uri.IsAbsoluteUri
				? uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped)
				: uri.OriginalString
			: base.ToString();
}
