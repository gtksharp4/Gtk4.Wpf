using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The key of an item, for the persisted scroll position of a list.</summary>
public delegate string ListViewItemToKeyHandler(object item);

/// <summary>Finds the item of a key, for restoring the scroll position of a list.</summary>
public delegate IAsyncOperation<object> ListViewKeyToItemHandler(string key);

/// <summary>
/// Saves and restores where a ListView or GridView is scrolled to, as the key of the first item that is at least partly
/// in view and how far the view is scrolled into it. The position is an opaque string.
/// </summary>
public sealed class ListViewPersistenceHelper
{
	ListViewPersistenceHelper()
	{
	}

	/// <summary>The position of the view, or null when the view shows no items (or is not laid out yet).</summary>
	public static string GetRelativeScrollPosition(ListViewBase listViewBase, ListViewItemToKeyHandler itemToKeyHandler)
	{
		if (listViewBase == null)
			throw new ArgumentNullException(nameof(listViewBase));
		if (itemToKeyHandler == null)
			throw new ArgumentNullException(nameof(itemToKeyHandler));
		var scroll = (WpfC.ScrollViewer)listViewBase.Peer;
		for (int i = 0; i < listViewBase.Containers.Count; i++)
		{
			if (listViewBase.Containers[i] == null)
				continue;
			if (!listViewBase.TryGetContainerBounds(i, out var bounds))
				return null!;
			if (bounds.Y + bounds.Height <= scroll.VerticalOffset || bounds.X + bounds.Width <= scroll.HorizontalOffset)
				continue;
			string key = itemToKeyHandler(listViewBase.Items[i]);
			if (key == null)
				return null!;
			return string.Format(CultureInfo.InvariantCulture, "{0:R};{1:R};{2}",
				scroll.VerticalOffset - bounds.Y, scroll.HorizontalOffset - bounds.X, key);
		}
		return null!;
	}

	/// <summary>
	/// Scrolls the view to the position <see cref="GetRelativeScrollPosition"/> returned: the item of the saved key
	/// (from <paramref name="keyToItemHandler"/>) is scrolled to the start and the view moves on by the saved distance.
	/// An item the view does not hold, or an unreadable position, leaves the view where it is. The action completes
	/// once the scroll has been applied (a view that is not loaded yet applies it when it loads).
	/// </summary>
	public static IAsyncAction SetRelativeScrollPositionAsync(
		ListViewBase listViewBase, string relativeScrollPosition, ListViewKeyToItemHandler keyToItemHandler)
	{
		if (listViewBase == null)
			throw new ArgumentNullException(nameof(listViewBase));
		if (keyToItemHandler == null)
			throw new ArgumentNullException(nameof(keyToItemHandler));
		var done = new TaskCompletionSource<bool>();
		var parts = relativeScrollPosition?.Split(new[] { ';' }, 3);
		if (parts == null || parts.Length != 3
			|| !double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double dv)
			|| !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double dh))
		{
			done.SetResult(true);
			return done.Task.AsAsyncAction();
		}
		var operation = keyToItemHandler(parts[2]);
		void OnItem()
		{
			try
			{
				object? item = operation.GetResults();
				if (item == null || listViewBase.Items.IndexOf(item) < 0)
					done.TrySetResult(true);
				else
					listViewBase.ScrollToItemOffset(item, dv, dh, () => done.TrySetResult(true));
			}
			catch (Exception e)
			{
				done.TrySetException(e);
			}
		}
		operation.Completed = (info, status) =>
		{
			if (listViewBase.Peer.Dispatcher.CheckAccess())
				OnItem();
			else
				listViewBase.Peer.Dispatcher.BeginInvoke(new Action(OnItem));
		};
		return done.Task.AsAsyncAction();
	}
}

public partial class ListViewBase
{
	/// <summary>The bounds of container <paramref name="index"/> in the items content, scroll offsets excluded.</summary>
	internal bool TryGetContainerBounds(int index, out Wpf.Rect bounds)
	{
		bounds = default;
		if (Containers[index] is not UIElement container || !container.Peer.IsLoaded || !Presenter.Peer.IsLoaded)
			return false;
		if (!container.Peer.Widget.ComputeBounds(Presenter.Peer.Widget, out var rect))
			return false;
		bounds = new Wpf.Rect(rect.X, rect.Y, rect.Width, rect.Height);
		return true;
	}

	/// <summary>Scrolls so that the item's container starts at the view start plus the given distances.</summary>
	internal void ScrollToItemOffset(object item, double verticalInto, double horizontalInto, Action done)
	{
		var scroll = (WpfC.ScrollViewer)Peer;
		int index = Items.IndexOf(item);
		bool Apply()
		{
			if (!TryGetContainerBounds(index, out var bounds))
				return false;
			scroll.ScrollToVerticalOffset(bounds.Y + verticalInto);
			scroll.ScrollToHorizontalOffset(bounds.X + horizontalInto);
			return true;
		}
		if (Apply())
		{
			done();
			return;
		}
		if (Peer.IsLoaded)
		{
			if (!IsRealized(index) && ItemsPanelRoot is OrientedVirtualizingPanel { Owner: not null } virtualPanel)
			{
				// A virtualized item has no container yet: scroll it into the window, then wait for its realization.
				virtualPanel.ScrollItemIntoView(index, true);
				var retry = new Wpf.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
				var giveUp = DateTime.UtcNow.AddSeconds(2);
				retry.Tick += (s, e) =>
				{
					// The container is arranged where the new window puts it only once it overlaps the view.
					bool inView = TryGetContainerBounds(index, out var at)
						&& at.Y < scroll.VerticalOffset + scroll.ViewportHeight
						&& at.Y + at.Height > scroll.VerticalOffset
						&& at.X < scroll.HorizontalOffset + scroll.ViewportWidth
						&& at.X + at.Width > scroll.HorizontalOffset;
					if (!(inView && Apply()) && DateTime.UtcNow < giveUp)
						return;
					retry.Stop();
					done();
				};
				retry.Start();
				return;
			}
			done();
			return;
		}
		void OnLoaded(object? s, Wpf.RoutedEventArgs e)
		{
			Peer.Loaded -= OnLoaded;
			Peer.Dispatcher.BeginInvoke(new Action(() =>
			{
				Apply();
				done();
			}), Wpf.Threading.DispatcherPriority.ApplicationIdle);
		}
		Peer.Loaded += OnLoaded;
	}
}
