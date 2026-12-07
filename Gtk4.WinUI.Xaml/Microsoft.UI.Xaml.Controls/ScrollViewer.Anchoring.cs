using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Anchoring: while the content changes size, the viewer keeps the anchor element where it was in the viewport. The
/// anchor is the candidate (an element registered with <see cref="RegisterAnchorCandidate"/>, or a realized element of an
/// <see cref="ItemsRepeater"/> in the content) nearest to the point <see cref="VerticalAnchorRatio"/> /
/// <see cref="HorizontalAnchorRatio"/> of the way down / across the viewport (0 is the start, 1 the end; NaN turns anchoring
/// off for the axis). <see cref="AnchorRequested"/> lets a handler pick another one. After the extent changed, the viewer
/// scrolls by as much as the anchor moved, once layout is done. It follows the rules of <see cref="ScrollView"/>.
/// </summary>
public sealed partial class ScrollViewer : IScrollAnchorProvider
{
	readonly List<UIElement> _anchorCandidates = new List<UIElement>();
	TypedEventHandler<ScrollViewer, AnchorRequestedEventArgs>? _anchorRequested;
	UIElement? _anchor;
	// A tuple, not Wpf.Point: a WindowsBase struct in a field would break loading the type where WindowsBase is absent.
	(double X, double Y) _anchorPosition;
	bool _anchorCorrecting, _anchorCorrectionPending, _anchorRecordPending;
	int _anchorAttempts;
	double _knownExtentH, _knownExtentV;
	AnchorMode _anchorModeH, _anchorModeV;
	// Whether the content holds an ItemsRepeater; refreshed when the extent changes, so a scroll does not walk the tree.
	bool? _hasRepeaters;

	enum AnchorMode
	{
		Element,
		Off,
		FarEdge,
	}

	const double AnchorEdgeTolerance = 1;

	public static DependencyProperty HorizontalAnchorRatioProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalAnchorRatio), typeof(double), typeof(ScrollViewer), new PropertyMetadata(0.0));

	public static DependencyProperty VerticalAnchorRatioProperty { get; } = DependencyProperty.Register(
		nameof(VerticalAnchorRatio), typeof(double), typeof(ScrollViewer), new PropertyMetadata(0.0));

	/// <summary>Where across the viewport the anchor is looked for: 0 to 1, or NaN for no anchoring on the axis.</summary>
	public double HorizontalAnchorRatio
	{
		get => (double)GetValue(HorizontalAnchorRatioProperty);
		set => SetValue(HorizontalAnchorRatioProperty, value);
	}

	public double VerticalAnchorRatio
	{
		get => (double)GetValue(VerticalAnchorRatioProperty);
		set => SetValue(VerticalAnchorRatioProperty, value);
	}

	/// <summary>The element the viewer anchors to now, or null when it follows none.</summary>
	public UIElement CurrentAnchor => _anchor!;

	/// <summary>Raised when the viewer chooses its anchor; a handler may set Anchor to one of the candidates.</summary>
	public event TypedEventHandler<ScrollViewer, AnchorRequestedEventArgs> AnchorRequested
	{
		add => _anchorRequested += value;
		remove => _anchorRequested -= value;
	}

	public void RegisterAnchorCandidate(UIElement element)
	{
		if (element == null)
			throw new ArgumentNullException(nameof(element));
		if (!_anchorCandidates.Contains(element))
			_anchorCandidates.Add(element);
	}

	public void UnregisterAnchorCandidate(UIElement element)
	{
		if (element == null)
			throw new ArgumentNullException(nameof(element));
		_anchorCandidates.Remove(element);
	}

	void HookAnchoring()
	{
		((ScrollViewPeer)Peer).ExtentChanged += OnAnchorExtentChanged;
		Scroller.ScrollChanged += (s, e) =>
		{
			if (!_anchorCorrecting && !_anchorCorrectionPending && ReferenceEquals(e.OriginalSource, Scroller))
				ScheduleAnchorRecord();
		};
	}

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

	/// <summary>Set while an <see cref="ItemsRepeaterScrollHost"/> keeps the anchor for this viewer.</summary>
	internal bool AnchoredByHost { get; set; }

	bool AnchoringOn => !AnchoredByHost && (!double.IsNaN(HorizontalAnchorRatio) || !double.IsNaN(VerticalAnchorRatio));

	void OnAnchorExtentChanged()
	{
		_hasRepeaters = null;
		if (_anchorCorrecting || _anchorCorrectionPending || !AnchoringOn)
			return;
		if (!HasAnchorSource())
			return;
		if (_anchor == null)
			RecordAnchor(useKnownExtent: true);
		_anchorAttempts = 0;
		_anchorCorrectionPending = true;
		Peer.Dispatcher.BeginInvoke(new Action(CorrectAnchor), Wpf.Threading.DispatcherPriority.ApplicationIdle);
	}

	void RecordAnchor(bool useKnownExtent = false)
	{
		if (!AnchoringOn || !HasAnchorSource())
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

	// A plain viewer has nothing to anchor to: no candidate, no handler and no ItemsRepeater in the content.
	bool HasAnchorSource()
	{
		if (_anchorCandidates.Count > 0 || _anchorRequested != null)
			return true;
#if GTK4_UWP
		_hasRepeaters ??= false;
#else
		_hasRepeaters ??= Content is UIElement content && ItemsRepeaterScrollHost.Repeaters(content).Any();
#endif
		return _hasRepeaters.Value;
	}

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
			if (dy != 0 && !VerticalDisabled)
				Scroller.ScrollToVerticalOffset(Scroller.VerticalOffset + dy);
			if (dx != 0 && !HorizontalDisabled)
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
#if !GTK4_UWP
		if (Content is UIElement content)
			foreach (var repeater in ItemsRepeaterScrollHost.Repeaters(content))
				candidates.AddRange(repeater.RealizedElements);
#endif
		return candidates;
	}

	UIElement? FindAnchor(out Wpf.Point position)
	{
		position = default;
		if (!Scroller.IsLoaded)
			return null;
		var candidates = AnchorCandidates();
		var args = new AnchorRequestedEventArgs(candidates);
		_anchorRequested?.Invoke(this, args);
		if (args.Anchor != null && AnchorPosition(args.Anchor, out position))
			return args.Anchor;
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
