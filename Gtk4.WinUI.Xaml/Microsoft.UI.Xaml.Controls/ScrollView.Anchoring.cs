using System;
using System.Collections.Generic;
using System.Linq;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Anchoring: while the content changes size, the view keeps the anchor element where it was in the viewport. The
/// anchor is the candidate (an element registered with <see cref="RegisterAnchorCandidate"/>, or a realized element of
/// an <see cref="ItemsRepeater"/> in the content) nearest to the point <see cref="VerticalAnchorRatio"/> /
/// <see cref="HorizontalAnchorRatio"/> of the way down / across the viewport (0 is the start, 1 the end; NaN turns
/// anchoring off for the axis). <see cref="AnchorRequested"/> lets a handler pick another one. After the extent
/// changed, the view scrolls by as much as the anchor moved, once layout is done.
/// </summary>
public partial class ScrollView
{
	UIElement? _anchor;
	Wpf.Point _anchorPosition;
	bool _anchorCorrecting;
	bool _anchorCorrectionPending;
	bool _anchorRecordPending;
	int _anchorAttempts;

	void HookAnchoring()
	{
		((ScrollViewPeer)Peer).ExtentChanged += OnAnchorExtentChanged;
		Scroller.ScrollChanged += (s, e) =>
		{
			if (_anchorCorrecting || _anchorCorrectionPending || !ReferenceEquals(e.OriginalSource, Scroller)
				|| _anchorRecordPending)
				return;
			// The widgets move to the new offset with the next allocation: record then.
			_anchorRecordPending = true;
			Peer.Dispatcher.BeginInvoke(new Action(() =>
			{
				_anchorRecordPending = false;
				if (!_anchorCorrecting && !_anchorCorrectionPending)
					RecordAnchor();
			}), Wpf.Threading.DispatcherPriority.ApplicationIdle);
		};
	}

	bool AnchoringOn => !double.IsNaN(HorizontalAnchorRatio) || !double.IsNaN(VerticalAnchorRatio);

	void OnAnchorExtentChanged()
	{
		if (_anchorCorrecting || _anchorCorrectionPending || !AnchoringOn)
			return;
		if (_anchor == null)
			RecordAnchor();
		_anchorAttempts = 0;
		_anchorCorrectionPending = true;
		Peer.Dispatcher.BeginInvoke(new Action(CorrectAnchor), Wpf.Threading.DispatcherPriority.ApplicationIdle);
	}

	void RecordAnchor() => _anchor = AnchoringOn ? FindAnchor(out _anchorPosition) : null;

	void CorrectAnchor()
	{
		_anchorCorrectionPending = false;
		if (_anchor == null || !AnchorPosition(_anchor, out var now))
			return;
		double dx = double.IsNaN(HorizontalAnchorRatio) ? 0 : now.X - _anchorPosition.X;
		double dy = double.IsNaN(VerticalAnchorRatio) ? 0 : now.Y - _anchorPosition.Y;
		if (dx == 0 && dy == 0)
		{
			// The elements may not have been laid out yet: look again a few times.
			if (++_anchorAttempts < 5)
			{
				_anchorCorrectionPending = true;
				Peer.Dispatcher.BeginInvoke(new Action(CorrectAnchor), Wpf.Threading.DispatcherPriority.ApplicationIdle);
			}
			return;
		}
		_anchorCorrecting = true;
		try
		{
			if (dy != 0)
				Scroller.ScrollToVerticalOffset(Scroller.VerticalOffset + dy);
			if (dx != 0)
				Scroller.ScrollToHorizontalOffset(Scroller.HorizontalOffset + dx);
		}
		finally
		{
			_anchorCorrecting = false;
		}
		RecordAnchor();
	}

	// The element's top-left in the viewport.
	bool AnchorPosition(UIElement element, out Wpf.Point position)
	{
		position = default;
		if (!Scroller.IsLoaded || !element.Peer.IsLoaded
			|| !element.Peer.Widget.ComputeBounds(Scroller.Widget, out var bounds))
			return false;
		position = new Wpf.Point(bounds.X, bounds.Y);
		return true;
	}

	IList<UIElement> AnchorCandidates()
	{
		var candidates = new List<UIElement>(_anchorCandidates);
		if (_content != null)
			foreach (var repeater in ItemsRepeaterScrollHost.Repeaters(_content))
				for (int i = 0; i < (repeater.ItemsSourceView?.Count ?? 0); i++)
					if (repeater.TryGetElement(i) is { } element)
						candidates.Add(element);
		return candidates;
	}

	UIElement? FindAnchor(out Wpf.Point position)
	{
		position = default;
		if (!Scroller.IsLoaded)
			return null;
		var candidates = AnchorCandidates();
		var args = new ScrollingAnchorRequestedEventArgs(candidates);
		_anchorRequested?.Invoke(this, args);
		if (args.AnchorElement != null && AnchorPosition(args.AnchorElement, out position))
			return args.AnchorElement;
		double ax = (double.IsNaN(HorizontalAnchorRatio) ? 0 : HorizontalAnchorRatio) * Scroller.ViewportWidth;
		double ay = (double.IsNaN(VerticalAnchorRatio) ? 0 : VerticalAnchorRatio) * Scroller.ViewportHeight;
		UIElement? best = null;
		double bestDistance = double.PositiveInfinity;
		foreach (var element in candidates.Distinct())
		{
			if (!element.Peer.IsLoaded || !element.Peer.Widget.ComputeBounds(Scroller.Widget, out var b))
				continue;
			double dx = ax < b.X ? b.X - ax : ax > b.X + b.Width ? ax - b.X - b.Width : 0;
			double dy = ay < b.Y ? b.Y - ay : ay > b.Y + b.Height ? ay - b.Y - b.Height : 0;
			double distance = dx * dx + dy * dy;
			if (distance < bestDistance)
			{
				bestDistance = distance;
				best = element;
				position = new Wpf.Point(b.X, b.Y);
			}
		}
		return best;
	}
}
