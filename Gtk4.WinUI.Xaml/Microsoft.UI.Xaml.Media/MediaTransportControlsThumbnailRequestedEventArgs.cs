using System;
using System.IO;
using global::Windows.ApplicationModel;
using global::Windows.Foundation;
using global::Windows.Storage.Streams;

namespace Microsoft.UI.Xaml.Media;

/// <summary>
/// The arguments of <c>MediaTransportControls.ThumbnailRequested</c>: the handler passes the image to show above the
/// seek bar with <see cref="SetThumbnailImage"/> (read when it is called), and may defer the answer with
/// <see cref="GetDeferral"/> until its async work is done.
/// </summary>
public sealed class MediaTransportControlsThumbnailRequestedEventArgs
{
	readonly DeferralGroup _group;

	internal MediaTransportControlsThumbnailRequestedEventArgs(Action<byte[]?> completed)
	{
		_group = new DeferralGroup(() => completed(Image));
	}

	/// <summary>The bytes of the image the handler supplied, or null.</summary>
	internal byte[]? Image { get; private set; }

	internal int PendingDeferrals => _group.Pending;

	public void SetThumbnailImage(IInputStream source)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		using var memory = new MemoryStream();
		source.AsStreamForRead().CopyTo(memory);
		Image = memory.ToArray();
	}

	public Deferral GetDeferral() => _group.Take();
}
