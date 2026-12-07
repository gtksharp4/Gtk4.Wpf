using System.Collections.Generic;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Dynamic overflow: while <see cref="IsDynamicOverflowEnabled"/> is true, primary commands that no longer fit the
/// width of the bar move to the top of the overflow menu (and come back, last moved first, when the bar widens). Commands
/// with a non-zero DynamicOverflowOrder move first, lowest value first; the others follow from right to left.
/// The widths are those of the commands as laid out; the bar acts after a layout pass, so a change shows one pass later.
/// DynamicOverflowItemsChanging is raised once per direction and pass, before the commands move.
/// </summary>
public partial class CommandBar
{
	const double OverflowButtonWidth = 40;

	readonly List<ICommandBarElement> _dynamic = new List<ICommandBarElement>();
	readonly Dictionary<ICommandBarElement, double> _dynamicWidths = new Dictionary<ICommandBarElement, double>();
	TypedEventHandler<CommandBar, DynamicOverflowItemsChangingEventArgs>? _dynamicOverflowChanging;
	bool _updatingDynamic;

	/// <summary>Raised before primary commands move to the overflow menu or back to the bar.</summary>
	public event TypedEventHandler<CommandBar, DynamicOverflowItemsChangingEventArgs> DynamicOverflowItemsChanging
	{
		add => _dynamicOverflowChanging += value;
		remove => _dynamicOverflowChanging -= value;
	}

	/// <summary>The primary commands now in the overflow menu (tests).</summary>
	internal IReadOnlyList<ICommandBarElement> DynamicallyOverflowed => _dynamic;

	void HookDynamicOverflow()
	{
		Peer.SizeChanged += (s, e) => UpdateDynamicOverflow();
		_primaryPanel.SizeChanged += (s, e) => UpdateDynamicOverflow();
	}

	IEnumerable<ICommandBarElement> OverflowElements()
	{
		foreach (var element in _dynamic)
			yield return element;
		foreach (var element in _secondary)
			yield return element;
	}

	internal void UpdateDynamicOverflow()
	{
		if (_updatingDynamic)
			return;
		_updatingDynamic = true;
		try
		{
			if (!IsDynamicOverflowEnabled)
			{
				if (_dynamic.Count > 0)
					MoveBack(_dynamic.Count);
				return;
			}
			double bar = BarWidth();
			if (Peer.ActualWidth <= 0 || bar <= 0 || double.IsNaN(bar))
				return;
			double content = _shownContent == null ? 0 : NaturalWidth(_shownContent);
			double total = 0;
			foreach (var element in _primary)
				if (!_dynamic.Contains(element) && element is UIElement inBar)
					total += NaturalWidth(inBar);
			bool buttonNeeded = _secondary.Count > 0 || _dynamic.Count > 0;
			double available = bar - content - (buttonNeeded ? OverflowButtonWidth : 0);
			if (total > available + 0.5)
				MoveOut(total - (available - (buttonNeeded ? 0 : OverflowButtonWidth)));
			else if (_dynamic.Count > 0)
				MoveBackWhileFits(available - total);
		}
		finally
		{
			_updatingDynamic = false;
		}
	}

	// Moves commands out until at least `excess` of width is freed or none is left.
	void MoveOut(double excess)
	{
		var moving = new List<ICommandBarElement>();
		double freed = 0;
		var taken = new HashSet<ICommandBarElement>();
		while (freed < excess - 0.5 && NextToOverflow(taken) is { } next)
		{
			taken.Add(next);
			moving.Add(next);
			freed += NaturalWidth((UIElement)next);
		}
		if (moving.Count == 0)
			return;
		_dynamicOverflowChanging?.Invoke(this,
			new DynamicOverflowItemsChangingEventArgs(CommandBarDynamicOverflowAction.AddingToOverflow));
		foreach (var element in moving)
		{
			var ui = (UIElement)element;
			_dynamicWidths[element] = NaturalWidth(ui);
			_primaryPanel.Children.Remove(ui.Peer);
			_dynamic.Add(element);
			SetInOverflowState(element, true);
		}
		RefreshOverflowButton();
	}

	void MoveBackWhileFits(double room)
	{
		int count = 0;
		for (int i = _dynamic.Count - 1; i >= 0; i--)
		{
			double width = _dynamicWidths.TryGetValue(_dynamic[i], out var w) ? w : 0;
			if (width > room)
				break;
			room -= width;
			count++;
		}
		// The overflow button leaves with the last command only when nothing else needs it.
		if (count == _dynamic.Count && _secondary.Count == 0 && room < OverflowButtonWidth)
			count--;
		if (count > 0)
			MoveBack(count);
	}

	void MoveBack(int count)
	{
		_dynamicOverflowChanging?.Invoke(this,
			new DynamicOverflowItemsChangingEventArgs(CommandBarDynamicOverflowAction.RemovingFromOverflow));
		for (int n = 0; n < count && _dynamic.Count > 0; n++)
		{
			var element = _dynamic[_dynamic.Count - 1];
			_dynamic.RemoveAt(_dynamic.Count - 1);
			_dynamicWidths.Remove(element);
			SetInOverflowState(element, false);
			int index = PanelIndexOf(element);
			_primaryPanel.Children.Insert(index, ((UIElement)element).Peer);
		}
		RefreshOverflowButton();
	}

	// Where a command goes back: after the commands before it in the primary vector that are in the bar.
	int PanelIndexOf(ICommandBarElement element)
	{
		int index = 0;
		foreach (var other in _primary)
		{
			if (ReferenceEquals(other, element))
				break;
			if (!_dynamic.Contains(other))
				index++;
		}
		return index;
	}

	// The width the commands share: the explicit Width of the bar (at most MaxWidth), else the width it was given.
	// GTK never allocates a bar less than its commands need, so a bar that is not given a Width or MaxWidth only
	// overflows when its host gives it less.
	double BarWidth()
	{
		double width = double.IsNaN(Width) ? Peer.ActualWidth : Width;
		return double.IsInfinity(MaxWidth) ? width : global::System.Math.Min(width, MaxWidth);
	}

	// The width a command takes, margin included: as laid out, else as measured (a collapsed one takes none).
	static double NaturalWidth(UIElement element)
	{
		var peer = element.Peer;
		if (peer.Visibility == Wpf.Visibility.Collapsed)
			return 0;
		if (peer.ActualWidth > 0)
			return peer.ActualWidth + peer.Margin.Left + peer.Margin.Right;
		peer.Measure(new Wpf.Size(double.PositiveInfinity, double.PositiveInfinity));
		return peer.DesiredSize.Width;
	}

	ICommandBarElement? NextToOverflow(HashSet<ICommandBarElement> taken)
	{
		ICommandBarElement? best = null;
		for (int i = _primary.Count - 1; i >= 0; i--)
		{
			var element = _primary[i];
			if (_dynamic.Contains(element) || taken.Contains(element) || element is not UIElement ui
				|| ui.Peer.Visibility == Wpf.Visibility.Collapsed)
				continue;
			if (best == null)
			{
				best = element;
				continue;
			}
			int order = OverflowOrderOf(element), bestOrder = OverflowOrderOf(best);
			if (order != 0 && (bestOrder == 0 || order < bestOrder))
				best = element;
		}
		return best;
	}

	// UWP keeps the order on ICommandBarElement2; the classes implement both.
	static int OverflowOrderOf(ICommandBarElement element) =>
#if GTK4_UWP
		element is ICommandBarElement2 e2 ? e2.DynamicOverflowOrder : 0;
#else
		element.DynamicOverflowOrder;
#endif

	void SetInOverflowState(ICommandBarElement element, bool value)
	{
		if (AppBarCommandRef.Of(element) is { } button)
		{
			button.SetInOverflow(value);
			if (value)
				button.AddClick(OnSecondaryClick);
			else
				button.RemoveClick(OnSecondaryClick);
		}
		else if (element is AppBarSeparator separator)
			separator.SetInOverflow(value);
		else if (element is AppBarElementContainer container)
			container.SetValue(AppBarElementContainer.IsInOverflowProperty, value);
	}
}
