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
	// A tuple, not Wpf.Point: a WindowsBase struct in a field would break loading the type where WindowsBase is absent
	// (the markup compiler reads the assembly).
	(double X, double Y) _anchorPosition;
	bool _anchorCorrecting;
	bool _anchorCorrectionPending;
	bool _anchorRecordPending;
	int _anchorAttempts;

	enum AnchorMode
	{
		/// <summary>Follow the anchor element.</summary>
		Element,
		/// <summary>Do not anchor on the axis (anchoring off, or the view is at the start with ratio 0).</summary>
		Off,
		/// <summary>Stay at the far end (ratio 1 and the view is at the end).</summary>
		FarEdge,
	}

	// WinUI's edge tolerance: within this of an edge, the view counts as being at it.
	const double AnchorEdgeTolerance = 1;

	AnchorMode _anchorModeH, _anchorModeV;
	double _knownExtentH, _knownExtentV;

	void HookAnchoring()
	{
		((ScrollViewPeer)Peer).ExtentChanged += OnAnchorExtentChanged;
		Scroller.ScrollChanged += (s, e) =>
		{
			if (!_anchorCorrecting && !_anchorCorrectionPending && ReferenceEquals(e.OriginalSource, Scroller))
				ScheduleAnchorRecord();
		};
	}

	// The widgets move to the new offset in the frame's layout phase, after the tick callbacks of that frame: record
	// from the second frame on.
	void ScheduleAnchorRecord()
	{
		if (_anchorRecordPending)
			return;
		_anchorRecordPending = true;
		int frames = 0;
		Scroller.Widget.AddTickCallback((w, clock) =>
		{
			if (++frames < 2)
				return true;
			_anchorRecordPending = false;
			if (!_anchorCorrecting && !_anchorCorrectionPending)
				RecordAnchor();
			return false;
		});
	}

	bool AnchoringOn => !double.IsNaN(HorizontalAnchorRatio) || !double.IsNaN(VerticalAnchorRatio);

	void OnAnchorExtentChanged()
	{
		if (_anchorCorrecting || _anchorCorrectionPending || !AnchoringOn)
			return;
		// The extent has changed already: judge the edges against the one the last settled layout had.
		if (_anchor == null)
			RecordAnchor(useKnownExtent: true);
		_anchorAttempts = 0;
		_anchorCorrectionPending = true;
		Peer.Dispatcher.BeginInvoke(new Action(CorrectAnchor), Wpf.Threading.DispatcherPriority.ApplicationIdle);
	}

	void RecordAnchor(bool useKnownExtent = false)
	{
		if (!AnchoringOn)
		{
			_anchor = null;
			return;
		}
		if (!useKnownExtent)
		{
			_knownExtentH = Scroller.ExtentWidth;
			_knownExtentV = Scroller.ExtentHeight;
		}
		_anchorModeH = ModeOf(HorizontalAnchorRatio, Scroller.HorizontalOffset, Scroller.ViewportWidth, _knownExtentH);
		_anchorModeV = ModeOf(VerticalAnchorRatio, Scroller.VerticalOffset, Scroller.ViewportHeight, _knownExtentV);
		_anchor = FindAnchor(out var position);
		_anchorPosition = (position.X, position.Y);
	}

	// As in WinUI, ratio 0 at the start does not anchor (content added before the view's start is shown), and ratio 1
	// at the end stays at the end instead of following an element.
	static AnchorMode ModeOf(double ratio, double offset, double viewport, double extent)
	{
		if (double.IsNaN(ratio) || (ratio == 0 && offset <= AnchorEdgeTolerance))
			return AnchorMode.Off;
		if (ratio == 1 && extent > 0 && offset + viewport >= extent - AnchorEdgeTolerance)
			return AnchorMode.FarEdge;
		return AnchorMode.Element;
	}

	void CorrectAnchor()
	{
		_anchorCorrectionPending = false;
		var now = default(Wpf.Point);
		bool placed = _anchor != null && AnchorPosition(_anchor, out now);
		double dx = AnchorDelta(_anchorModeH, placed, now.X - _anchorPosition.X,
			Scroller.ScrollableWidth - Scroller.HorizontalOffset);
		double dy = AnchorDelta(_anchorModeV, placed, now.Y - _anchorPosition.Y,
			Scroller.ScrollableHeight - Scroller.VerticalOffset);
		if (dx == 0 && dy == 0)
		{
			// The elements may not have been laid out yet: look again a few times.
			if (++_anchorAttempts < 5)
			{
				_anchorCorrectionPending = true;
				Peer.Dispatcher.BeginInvoke(new Action(CorrectAnchor), Wpf.Threading.DispatcherPriority.ApplicationIdle);
			}
			else
				RecordAnchor();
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
		ScheduleAnchorRecord();
	}

	static double AnchorDelta(AnchorMode mode, bool placed, double elementDelta, double toFarEdge) =>
		mode switch
		{
			AnchorMode.FarEdge => toFarEdge,
			AnchorMode.Element when placed => elementDelta,
			_ => 0,
		};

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
				candidates.AddRange(repeater.RealizedElements);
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
