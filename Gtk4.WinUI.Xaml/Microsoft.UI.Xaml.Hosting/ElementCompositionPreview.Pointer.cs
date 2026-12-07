using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Input;

namespace Microsoft.UI.Xaml.Hosting;

public static partial class ElementCompositionPreview
{
	static readonly ConditionalWeakTable<UIElement, CompositionPropertySet> _pointerSets =
		new ConditionalWeakTable<UIElement, CompositionPropertySet>();

	/// <summary>
	/// The property set that follows the pointer over an element, for expression animations (a spotlight, a tilt): its
	/// Vector3 "Position" is the pointer position in the element's coordinates (Z is 0). It starts at the origin, is
	/// updated on every pointer move over the element (also one a child handled), and keeps the last position when the
	/// pointer leaves. The set has no other property.
	/// </summary>
	public static CompositionPropertySet GetPointerPositionPropertySet(UIElement targetElement)
	{
		if (targetElement == null)
			throw new ArgumentNullException(nameof(targetElement));
		return _pointerSets.GetValue(targetElement, element =>
		{
			var set = CompositorSource.Shared.CreatePropertySet();
			set.InsertVector3("Position", Vector3.Zero);
			element.AddHandler(UIElement.PointerMovedEvent, new PointerEventHandler((s, e) =>
			{
				var p = e.GetCurrentPoint(element).Position;
				set.InsertVector3("Position", new Vector3((float)p.X, (float)p.Y, 0f));
			}), true);
			return set;
		});
	}
}
