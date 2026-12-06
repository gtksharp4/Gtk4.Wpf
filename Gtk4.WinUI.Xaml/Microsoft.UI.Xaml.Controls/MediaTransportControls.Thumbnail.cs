using System;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using global::Windows.Foundation;
using WpfImaging = System.Windows.Media.Imaging;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The thumbnail above the seek bar. When the pointer enters the seek slider <see cref="ThumbnailRequested"/> is
/// raised; the image the handler supplies is shown in a popup above the slider until the pointer leaves. Deviation:
/// the event is raised once per entry, not per hover position, and carries no position (as in WinUI, where the app
/// supplies one image per request).
/// </summary>
public partial class MediaTransportControls
{
	readonly Image _thumbImage = new Image { Stretch = Stretch.Uniform, MaxWidth = 240, MaxHeight = 135 };
	Popup? _thumbPopup;
	bool _pointerOverSeek;
	TypedEventHandler<MediaTransportControls, MediaTransportControlsThumbnailRequestedEventArgs>? _thumbnailRequested;

	public event TypedEventHandler<MediaTransportControls, MediaTransportControlsThumbnailRequestedEventArgs> ThumbnailRequested
	{
		add => _thumbnailRequested += value;
		remove => _thumbnailRequested -= value;
	}

	/// <summary>The popup that shows the thumbnail (created on first use).</summary>
	internal Popup? ThumbnailPopup => _thumbPopup;

	void HookThumbnail()
	{
		_seek.PointerEntered += (s, e) => OnSeekPointerEntered();
		_seek.PointerExited += (s, e) => OnSeekPointerExited();
	}

	internal void OnSeekPointerEntered()
	{
		_pointerOverSeek = true;
		RequestThumbnail();
	}

	internal void OnSeekPointerExited()
	{
		_pointerOverSeek = false;
		if (_thumbPopup != null)
			_thumbPopup.IsOpen = false;
	}

	void RequestThumbnail()
	{
		var handler = _thumbnailRequested;
		if (handler == null)
			return;
		var args = new MediaTransportControlsThumbnailRequestedEventArgs(ShowThumbnail);
		handler(this, args);
		if (args.PendingDeferrals == 0)
			ShowThumbnail(args.Image);
	}

	void ShowThumbnail(byte[]? image)
	{
		if (image == null || !_pointerOverSeek || XamlRoot == null)
			return;
		var decoded = new WpfImaging.BitmapImage();
		try
		{
			decoded.BeginInit();
			decoded.StreamSource = new global::System.IO.MemoryStream(image);
			decoded.CacheOption = WpfImaging.BitmapCacheOption.OnLoad;
			decoded.EndInit();
		}
		catch (Exception e) when (e is global::System.IO.IOException or NotSupportedException or ArgumentException
			or InvalidOperationException or FormatException)
		{
			return;
		}
		var source = new BitmapImage();
		source.OnStreamDecoded(decoded);
		_thumbImage.Source = source;
		if (_thumbPopup == null)
		{
			_thumbPopup = new Popup { DesiredPlacement = PopupPlacementMode.Top, Child = _thumbImage };
			_seekRow.Children.Add(_thumbPopup);
		}
		_thumbPopup.PlacementTarget = _seek;
		_thumbPopup.IsOpen = true;
	}
}
