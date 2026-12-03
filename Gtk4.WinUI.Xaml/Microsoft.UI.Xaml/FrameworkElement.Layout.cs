using System;

namespace Microsoft.UI.Xaml;

public sealed class SizeChangedEventArgs : RoutedEventArgs
{
	internal SizeChangedEventArgs(global::Windows.Foundation.Size previousSize, global::Windows.Foundation.Size newSize)
	{
		PreviousSize = previousSize;
		NewSize = newSize;
	}

	public global::Windows.Foundation.Size PreviousSize { get; }

	public global::Windows.Foundation.Size NewSize { get; }
}

public delegate void SizeChangedEventHandler(object sender, SizeChangedEventArgs e);

public partial class FrameworkElement
{
	SizeChangedEventHandler? _sizeChanged;
	EventHandler<object>? _layoutUpdated;
	bool _sizeChangedHooked;
	bool _layoutUpdatedHooked;

	public bool IsLoaded => Peer.IsLoaded;

	public event SizeChangedEventHandler SizeChanged
	{
		add
		{
			_sizeChanged += value;
			if (_sizeChangedHooked) return;
			_sizeChangedHooked = true;
			Peer.SizeChanged += (s, e) => _sizeChanged?.Invoke(this, new SizeChangedEventArgs(
				e.PreviousSize.ToWinUI(), e.NewSize.ToWinUI()) { OriginalSource = this });
		}
		remove => _sizeChanged -= value;
	}

	public event EventHandler<object> LayoutUpdated
	{
		add
		{
			_layoutUpdated += value;
			if (_layoutUpdatedHooked) return;
			_layoutUpdatedHooked = true;
			Peer.LayoutUpdated += (s, e) => _layoutUpdated?.Invoke(null!, null!);
		}
		remove => _layoutUpdated -= value;
	}
}
