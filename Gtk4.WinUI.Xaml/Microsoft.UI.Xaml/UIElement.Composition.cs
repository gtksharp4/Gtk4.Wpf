using System.Numerics;
using global::Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	/// <summary>
	/// An extra translation of the element, in pixels, which composition animations can drive ("Translation",
	/// "Translation.X", ...). It moves the element's render transform like <c>Offset</c> of its visual does.
	/// </summary>
	public Vector3 Translation
	{
		get => ElementCompositionPreview.ElementVisualOf(this).Translation;
		set => ElementCompositionPreview.ElementVisualOf(this).Translation = value;
	}

	/// <summary>Starts the animation on the visual of the element (a group needs a <c>Target</c> per animation).</summary>
	public void StartAnimation(ICompositionAnimationBase animation) =>
		ElementCompositionPreview.ElementVisualOf(this).StartAnimationGroup(animation);

	public void StopAnimation(ICompositionAnimationBase animation) =>
		ElementCompositionPreview.ElementVisualOf(this).StopAnimationGroup(animation);
}
