using System;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	sealed class TransformBaseline
	{
		public Point ReportedBefore;
		public Point LayoutOnly;
	}

	static readonly ConditionalWeakTable<Wpf.UIElement, TransformBaseline> _baselines =
		new ConditionalWeakTable<Wpf.UIElement, TransformBaseline>();

	/// <summary>
	/// Remembers where the engine puts the element just before its render transform changes. GTK applies a new
	/// transform at its next allocation, so until then the reported offset still is this one: it tells a transform
	/// that has not been applied yet from one that has, which the axes cannot for a translation.
	/// </summary>
	void NoteTransformAboutToChange()
	{
		var element = Peer;
		_baselines.TryGetValue(element, out var previous);
		_baselines.Remove(element);
		if (!element.IsWidgetCreated || !element.Widget.IsMapped
			|| Wpf.Media.VisualTreeHelper.GetParent(element) is not Wpf.UIElement parent || !parent.IsWidgetCreated
			|| !TryParentPoint(element, parent, 0, 0, out var reported))
			return;
		var about = AboutMatrix(element);
		// Changed twice before GTK allocated: the first baseline still describes the engine.
		var layoutOnly = previous?.LayoutOnly ?? new Point(reported.X - about.OffsetX, reported.Y - about.OffsetY);
		_baselines.Add(element, new TransformBaseline { ReportedBefore = reported, LayoutOnly = layoutOnly });
	}

	static Matrix AboutMatrix(Wpf.UIElement element)
	{
		if (element.RenderTransform is not { } transform || transform.Value.IsIdentity)
			return Matrix.Identity;
		var t = transform.Value;
		double ox = element.RenderTransformOrigin.X * element.RenderSize.Width;
		double oy = element.RenderTransformOrigin.Y * element.RenderSize.Height;
		return Matrix.Multiply(
			Matrix.Multiply(Matrix.Translation(-ox, -oy), new Matrix(t.M11, t.M12, t.M21, t.M22, t.OffsetX, t.OffsetY)),
			Matrix.Translation(ox, oy));
	}

	/// <summary>
	/// The layout offset of a translation-only transform from the baseline taken before it was set, while the engine
	/// still reports that baseline (not applied yet) or the baseline moved by the translation (applied).
	/// </summary>
	static bool TryLayoutFromBaseline(Wpf.UIElement element, Point reported, Matrix about, out Point layoutOnly)
	{
		layoutOnly = default;
		if (!_baselines.TryGetValue(element, out var baseline))
			return false;
		var applied = new Point(baseline.LayoutOnly.X + about.OffsetX, baseline.LayoutOnly.Y + about.OffsetY);
		if (Near(reported, baseline.ReportedBefore) && !Near(baseline.ReportedBefore, applied))
		{
			layoutOnly = baseline.LayoutOnly;
			return true;
		}
		if (Near(reported, applied))
		{
			_baselines.Remove(element);
			layoutOnly = baseline.LayoutOnly;
			return true;
		}
		_baselines.Remove(element);
		return false;
	}

	static bool Near(Point a, Point b) => Math.Abs(a.X - b.X) < 0.5 && Math.Abs(a.Y - b.Y) < 0.5;
}
