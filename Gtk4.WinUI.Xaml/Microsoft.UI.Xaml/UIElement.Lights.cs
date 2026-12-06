using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	public static DependencyProperty LightsProperty { get; } = DependencyProperty.Register(
		nameof(Lights), typeof(IList<XamlLight>), typeof(UIElement), new PropertyMetadata(null!));

	/// <summary>The lights of the element; a light connects to the element when it is added (see <see cref="XamlLight"/>).</summary>
	public IList<XamlLight> Lights
	{
		get
		{
			var lights = (IList<XamlLight>)GetValue(LightsProperty);
			if (lights == null)
			{
				lights = new XamlLightCollection(this);
				SetValue(LightsProperty, lights);
			}
			return lights;
		}
	}
}

public partial class UIElement : Microsoft.UI.Composition.IVisualElement, Microsoft.UI.Composition.IVisualElement2
{
	/// <summary>The composition visual of the element (the one <c>ElementCompositionPreview.GetElementVisual</c> gives).</summary>
	public Microsoft.UI.Composition.Visual GetVisualInternal() =>
		Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(this);
}
