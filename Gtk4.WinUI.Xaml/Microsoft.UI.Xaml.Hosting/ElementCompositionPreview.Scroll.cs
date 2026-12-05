using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Hosting;

public static partial class ElementCompositionPreview
{
	static readonly ConditionalWeakTable<ScrollViewer, CompositionPropertySet> _scrollSets =
		new ConditionalWeakTable<ScrollViewer, CompositionPropertySet>();

	/// <summary>
	/// The property set that follows a scroll viewer, for expression animations (parallax, sticky headers): its
	/// Vector3 "Translation" is the negated scroll offset (scrolling down by 100 gives Y = -100) and its Vector3
	/// "Scale" is the zoom factor on each axis (always 1 here). It is updated when the view changes (ViewChanged), so
	/// an expression sees the offset after the viewer reported it, not during inertia.
	/// </summary>
	public static CompositionPropertySet GetScrollViewerManipulationPropertySet(ScrollViewer scrollViewer)
	{
		if (scrollViewer == null)
			throw new ArgumentNullException(nameof(scrollViewer));
		return _scrollSets.GetValue(scrollViewer, viewer =>
		{
			var set = CompositorSource.Shared.CreatePropertySet();
			Update(viewer, set);
			viewer.ViewChanged += (s, e) => Update(viewer, set);
			return set;
		});
	}

	static void Update(ScrollViewer viewer, CompositionPropertySet set)
	{
		set.InsertVector3("Translation", new Vector3((float)-viewer.HorizontalOffset, (float)-viewer.VerticalOffset, 0f));
		float zoom = viewer.ZoomFactor;
		set.InsertVector3("Scale", new Vector3(zoom, zoom, 1f));
	}
}
