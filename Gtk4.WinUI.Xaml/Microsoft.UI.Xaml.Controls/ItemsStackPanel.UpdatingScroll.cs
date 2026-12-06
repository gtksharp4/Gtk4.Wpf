using System;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// ItemsUpdatingScrollMode: <see cref="ItemsUpdatingScrollMode.KeepLastItemInView"/> scrolls to the end after items
/// are added or removed while the end of the list was in view. KeepScrollOffset is what the scroll viewer does on its own
/// (the offset stays); KeepItemsInView is not implemented and behaves as KeepScrollOffset.
/// </summary>
public sealed partial class ItemsStackPanel
{
	public ItemsUpdatingScrollMode ItemsUpdatingScrollMode { get; set; } = ItemsUpdatingScrollMode.KeepScrollOffset;

	bool _following;

	internal override void OnChildrenChanged()
	{
		base.OnChildrenChanged();
		if (_following || ItemsUpdatingScrollMode != ItemsUpdatingScrollMode.KeepLastItemInView || !Peer.IsLoaded)
			return;
		WpfC.ScrollViewer? scroll = null;
		for (var node = this as FrameworkElement; node != null && scroll == null; node = node.ParentCore as FrameworkElement)
			scroll = node.Peer as WpfC.ScrollViewer;
		if (scroll == null || scroll.ViewportHeight <= 0
			|| scroll.ExtentHeight - scroll.VerticalOffset - scroll.ViewportHeight > 1)
			return;
		FollowEnd(scroll, scroll.ExtentHeight);
	}

	// The extent changes with the next layout: wait for it (every 16 ms for about half a second), then go to the end.
	void FollowEnd(WpfC.ScrollViewer scroll, double extentBefore)
	{
		_following = true;
		int attempts = 0;
		var timer = new Wpf.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
		timer.Tick += (s, e) =>
		{
			if (scroll.ExtentHeight != extentBefore || ++attempts >= 30)
			{
				timer.Stop();
				_following = false;
				scroll.ScrollToBottom();
			}
		};
		timer.Start();
	}
}
