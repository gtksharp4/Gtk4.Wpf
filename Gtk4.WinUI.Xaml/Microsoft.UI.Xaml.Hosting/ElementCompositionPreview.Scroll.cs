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
	/// "Scale" is the zoom factor on each axis. "Pan" equals Translation (there is no overpan), "CenterPoint" is zero
	/// and the Matrix4x4 "Matrix" is the scale followed by the translation. It is updated when the view changes (ViewChanged), so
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
		var translation = new Vector3((float)-viewer.HorizontalOffset, (float)-viewer.VerticalOffset, 0f);
		set.InsertVector3("Translation", translation);
		set.InsertVector3("Pan", translation);
		set.InsertVector3("CenterPoint", Vector3.Zero);
		float zoom = viewer.ZoomFactor;
		var scale = new Vector3(zoom, zoom, 1f);
		set.InsertVector3("Scale", scale);
		set.InsertMatrix4x4("Matrix", Matrix4x4.CreateScale(scale) * Matrix4x4.CreateTranslation(translation));
	}
}
