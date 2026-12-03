using System;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

public partial class ImageSource
{
	/// <summary>The WPF image the image controls draw, or null while there is nothing (yet) to draw.</summary>
	internal virtual WpfMedia.ImageSource? PeerSource => null;

	/// <summary>Raised when <see cref="PeerSource"/> changed.</summary>
	internal event Action? PeerSourceChanged;

	internal void RaisePeerSourceChanged() => PeerSourceChanged?.Invoke();
}
