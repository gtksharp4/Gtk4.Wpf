using System.Collections.Generic;

namespace System.Windows.Controls.Primitives;

/// <summary>
/// Lays out the headers of a <see cref="TabControl"/>: a row that wraps (top/bottom placement) or a stack
/// (left/right placement), following <see cref="TabControl.TabStripPlacement"/> of the templated parent.
/// Backed by a <see cref="Gtk.FlowBox"/> for the widget tree; layout is the managed Measure/Arrange.
/// </summary>
public class TabPanel : Panel
{
	/// <summary>Creates a tab panel.</summary>
	public TabPanel() { }

	Gtk.FlowBox? _flow;
	readonly Dictionary<UIElement, Gtk.FlowBoxChild> _wrappers = new Dictionary<UIElement, Gtk.FlowBoxChild>();

	/// <inheritdoc/>
	internal override bool IsWidgetCreated => _flow != null;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_flow = new Gtk.FlowBox { Homogeneous = false, MinChildrenPerLine = 1, MaxChildrenPerLine = 1000 };
		_flow.SelectionMode = Gtk.SelectionMode.None;
		foreach (var child in Children) WrapAndAppend(child);
		return _flow;
	}

	/// <inheritdoc/>
	protected override void AddChildWidget(UIElement child) => WrapAndAppend(child);

	/// <inheritdoc/>
	protected override void RemoveChildWidget(UIElement child)
	{
		if (!_wrappers.TryGetValue(child, out var wrapper)) return;
		_flow!.Remove(wrapper);
		_wrappers.Remove(child);
	}

	void WrapAndAppend(UIElement child)
	{
		var wrapper = new Gtk.FlowBoxChild { Child = child.Widget };
		_wrappers[child] = wrapper;
		_flow!.Append(wrapper);
	}

	Dock Placement => (TemplatedParent as TabControl)?.TabStripPlacement ?? Dock.Top;

	bool IsHorizontal => Placement == Dock.Top || Placement == Dock.Bottom;

	/// <inheritdoc/>
	protected override Size MeasureOverride(Size availableSize)
	{
		bool horizontal = IsHorizontal;
		double limit = horizontal ? availableSize.Width : double.PositiveInfinity;
		double lineMain = 0, lineCross = 0, totalMain = 0, totalCross = 0;
		foreach (UIElement child in Children)
		{
			if (child.Visibility == Visibility.Collapsed) continue;
			child.Measure(availableSize);
			var s = child.DesiredSize;
			double main = horizontal ? s.Width : s.Height, cross = horizontal ? s.Height : s.Width;
			if (horizontal && lineMain > 0 && lineMain + main > limit)
			{
				totalMain = Math.Max(totalMain, lineMain);
				totalCross += lineCross;
				lineMain = lineCross = 0;
			}
			if (horizontal) lineMain += main;
			else
			{
				totalMain += main;
				lineMain = 0;
			}
			lineCross = Math.Max(lineCross, cross);
		}
		if (horizontal)
		{
			totalMain = Math.Max(totalMain, lineMain);
			totalCross += lineCross;
			return new Size(totalMain, totalCross);
		}
		return new Size(lineCross, totalMain);
	}

	/// <inheritdoc/>
	protected override Size ArrangeOverride(Size finalSize)
	{
		if (!IsHorizontal)
		{
			double y = 0;
			foreach (UIElement child in Children)
			{
				if (child.Visibility == Visibility.Collapsed) continue;
				double h = child.DesiredSize.Height;
				child.Arrange(new Rect(0, y, finalSize.Width, h));
				y += h;
			}
			return finalSize;
		}

		var rows = new List<List<UIElement>>();
		var row = new List<UIElement>();
		double rowWidth = 0;
		foreach (UIElement child in Children)
		{
			if (child.Visibility == Visibility.Collapsed) continue;
			double w = child.DesiredSize.Width;
			if (row.Count > 0 && rowWidth + w > finalSize.Width)
			{
				rows.Add(row);
				row = new List<UIElement>();
				rowWidth = 0;
			}
			row.Add(child);
			rowWidth += w;
		}
		if (row.Count > 0) rows.Add(row);

		double top = 0;
		foreach (var r in rows)
		{
			double natural = 0, height = 0;
			foreach (var c in r)
			{
				natural += c.DesiredSize.Width;
				height = Math.Max(height, c.DesiredSize.Height);
			}
			// Wrapped rows stretch their tabs to fill the width, as WPF does.
			double extra = rows.Count > 1 && r.Count > 0 ? (finalSize.Width - natural) / r.Count : 0;
			double x = 0;
			foreach (var c in r)
			{
				double w = c.DesiredSize.Width + Math.Max(0, extra);
				c.Arrange(new Rect(x, top, w, height));
				x += w;
			}
			top += height;
		}
		return finalSize;
	}
}
