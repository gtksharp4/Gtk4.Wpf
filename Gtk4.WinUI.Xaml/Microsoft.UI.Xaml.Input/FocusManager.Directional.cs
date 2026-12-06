using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Input;

public static partial class FocusManager
{
	/// <summary>
	/// The element a directional move would go to. The XYFocus* element of the focused element wins when it names a
	/// usable one (and no hint rectangle is given). Otherwise the candidates under the search root are ranked by their
	/// bounds in window content coordinates against the bounds of the focused element, or the hint rectangle, with the
	/// strategy of the move: Projection takes the nearest candidate whose span overlaps the start along the other axis,
	/// NavigationDirectionDistance the nearest in the direction whatever the offset, RectilinearDistance the least
	/// sum of the two axis gaps, and Auto prefers a candidate in the projection and falls back to the nearest one in
	/// the direction (WinUI picks by input device; the layer has only the keyboard). A tree with no layout falls back
	/// to the engine's own directional search.
	/// </summary>
	static UIElement? FindDirectional(
		UIElement? current, FocusNavigationDirection direction, FindNextElementOptions? options)
	{
		var hint = HintOf(options);
		if (hint == null && current != null && ExplicitTarget(current, direction) is { } named
			&& InSearchRoot(named, options?.SearchRoot))
			return named;
		var scope = options?.SearchRoot ?? (current == null ? null : RootOf(current));
		if (scope == null)
			return null;
		if ((current ?? scope as UIElement) is not { } anchor || RootOf(anchor) is not UIElement root)
			return null;
		var source = hint ?? (current == null ? (Rect?)null : BoundsOf(current, root));
		if (source is not { } start || start.Width <= 0 || start.Height <= 0)
			return current == null || hint != null ? null : FindByEngine(current, direction, options);
		var exclusion = ExclusionOf(options);
		var strategy = StrategyOf(current, direction, options);
		var ranked = new List<(UIElement Element, Rect Bounds)>();
		foreach (var candidate in UIElement.FocusCandidates(scope))
		{
			if (ReferenceEquals(candidate, current) || BoundsOf(candidate, root) is not { } bounds
				|| bounds.Width <= 0 || bounds.Height <= 0)
				continue;
			if (exclusion is { } excluded && Intersects(excluded, bounds))
				continue;
			if (IsAhead(direction, start, bounds))
				ranked.Add((candidate, bounds));
		}
		return Pick(ranked, direction, start, strategy);
	}

	static UIElement? ExplicitTarget(UIElement current, FocusNavigationDirection direction) => (direction switch
	{
		FocusNavigationDirection.Up => current.XYFocusUp,
		FocusNavigationDirection.Down => current.XYFocusDown,
		FocusNavigationDirection.Left => current.XYFocusLeft,
		_ => current.XYFocusRight,
	}) is UIElement { IsFocusCandidate: true } named ? named : null;

	static Rect? HintOf(FindNextElementOptions? options) =>
		options != null && !IsUnset(options.HintRect) ? options.HintRect : (Rect?)null;

	static Rect? ExclusionOf(FindNextElementOptions? options) =>
		options != null && !IsUnset(options.ExclusionRect) ? options.ExclusionRect : (Rect?)null;

	static bool IsUnset(Rect rect) => rect.IsEmpty || (rect.X == 0 && rect.Y == 0 && rect.Width == 0 && rect.Height == 0);

	static XYFocusNavigationStrategy StrategyOf(
		UIElement? current, FocusNavigationDirection direction, FindNextElementOptions? options)
	{
		switch (options?.XYFocusNavigationStrategyOverride ?? XYFocusNavigationStrategyOverride.None)
		{
			case XYFocusNavigationStrategyOverride.Auto: return XYFocusNavigationStrategy.Auto;
			case XYFocusNavigationStrategyOverride.Projection: return XYFocusNavigationStrategy.Projection;
			case XYFocusNavigationStrategyOverride.NavigationDirectionDistance:
				return XYFocusNavigationStrategy.NavigationDirectionDistance;
			case XYFocusNavigationStrategyOverride.RectilinearDistance:
				return XYFocusNavigationStrategy.RectilinearDistance;
		}
		if (current == null)
			return XYFocusNavigationStrategy.Auto;
		return direction switch
		{
			FocusNavigationDirection.Up => current.XYFocusUpNavigationStrategy,
			FocusNavigationDirection.Down => current.XYFocusDownNavigationStrategy,
			FocusNavigationDirection.Left => current.XYFocusLeftNavigationStrategy,
			_ => current.XYFocusRightNavigationStrategy,
		};
	}

	/// <summary>
	/// The GTK bounds of an element relative to the root element of its tree (the window content); null while it has
	/// no widget or no layout.
	/// </summary>
	static Rect? BoundsOf(UIElement element, UIElement root)
	{
		var peer = element.Peer;
		var rootPeer = root.Peer;
		if (!(peer.HasBackingWidget || peer.IsWidgetCreated) || !(rootPeer.HasBackingWidget || rootPeer.IsWidgetCreated))
			return null;
		return peer.FocusWidget.ComputeBounds(rootPeer.Widget, out var b) ? new Rect(b.X, b.Y, b.Width, b.Height) : (Rect?)null;
	}

	static bool Intersects(Rect a, Rect b) =>
		a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;

	const double Slack = 1;

	static bool IsAhead(FocusNavigationDirection direction, Rect start, Rect b) => direction switch
	{
		FocusNavigationDirection.Right => b.Left >= start.Right - Slack,
		FocusNavigationDirection.Left => b.Right <= start.Left + Slack,
		FocusNavigationDirection.Down => b.Top >= start.Bottom - Slack,
		_ => b.Bottom <= start.Top + Slack,
	};

	static bool Horizontal(FocusNavigationDirection direction) =>
		direction is FocusNavigationDirection.Left or FocusNavigationDirection.Right;

	/// <summary>The gap between the start and a candidate along the direction of the move (never negative).</summary>
	static double PrimaryGap(FocusNavigationDirection direction, Rect start, Rect b) => Math.Max(0, direction switch
	{
		FocusNavigationDirection.Right => b.Left - start.Right,
		FocusNavigationDirection.Left => start.Left - b.Right,
		FocusNavigationDirection.Down => b.Top - start.Bottom,
		_ => start.Top - b.Bottom,
	});

	/// <summary>The gap between the spans of the start and a candidate across the move; 0 when they overlap.</summary>
	static double CrossGap(FocusNavigationDirection direction, Rect start, Rect b) => Math.Max(0, Horizontal(direction)
		? Math.Max(b.Top - start.Bottom, start.Top - b.Bottom)
		: Math.Max(b.Left - start.Right, start.Left - b.Right));

	/// <summary>Whether the spans of the start and a candidate overlap across the direction of the move.</summary>
	static bool Overlaps(FocusNavigationDirection direction, Rect start, Rect b) => Horizontal(direction)
		? Math.Min(b.Bottom, start.Bottom) - Math.Max(b.Top, start.Top) > 0
		: Math.Min(b.Right, start.Right) - Math.Max(b.Left, start.Left) > 0;

	static double CrossCenterOffset(FocusNavigationDirection direction, Rect start, Rect b) => Horizontal(direction)
		? Math.Abs((b.Top + b.Bottom) / 2 - (start.Top + start.Bottom) / 2)
		: Math.Abs((b.Left + b.Right) / 2 - (start.Left + start.Right) / 2);

	static UIElement? Pick(
		List<(UIElement Element, Rect Bounds)> ahead, FocusNavigationDirection direction, Rect start,
		XYFocusNavigationStrategy strategy)
	{
		IEnumerable<(UIElement Element, Rect Bounds)> pool = ahead;
		var projected = ahead.Where(c => Overlaps(direction, start, c.Bounds)).ToList();
		switch (strategy)
		{
			case XYFocusNavigationStrategy.Projection:
				pool = projected;
				break;
			case XYFocusNavigationStrategy.Auto when projected.Count > 0:
				pool = projected;
				break;
		}
		if (strategy == XYFocusNavigationStrategy.RectilinearDistance)
			return pool.OrderBy(c => PrimaryGap(direction, start, c.Bounds) + CrossGap(direction, start, c.Bounds))
				.ThenBy(c => CrossCenterOffset(direction, start, c.Bounds)).Select(c => c.Element).FirstOrDefault();
		return pool.OrderBy(c => PrimaryGap(direction, start, c.Bounds))
			.ThenBy(c => CrossCenterOffset(direction, start, c.Bounds)).Select(c => c.Element).FirstOrDefault();
	}

	/// <summary>The engine's directional search, used while the tree has no layout to rank by.</summary>
	static UIElement? FindByEngine(UIElement current, FocusNavigationDirection direction, FindNextElementOptions? options)
	{
		var wpfDirection = direction switch
		{
			FocusNavigationDirection.Up => WpfInput.FocusNavigationDirection.Up,
			FocusNavigationDirection.Down => WpfInput.FocusNavigationDirection.Down,
			FocusNavigationDirection.Left => WpfInput.FocusNavigationDirection.Left,
			_ => WpfInput.FocusNavigationDirection.Right,
		};
		var found = current.Peer.PredictFocus(wpfDirection);
		for (var node = found; node != null; node = Wpf.LogicalTreeHelper.GetParent(node))
			if (UIElement.OwnerOf(node) is { } owner && !ReferenceEquals(owner, current))
				return owner.IsFocusCandidate && InSearchRoot(owner, options?.SearchRoot) ? owner : null;
		return null;
	}

	static bool InSearchRoot(UIElement element, DependencyObject? searchRoot)
	{
		if (searchRoot == null)
			return true;
		for (DependencyObject? node = element; node != null; node = (node as FrameworkElement)?.ParentCore)
			if (ReferenceEquals(node, searchRoot))
				return true;
		return false;
	}
}
