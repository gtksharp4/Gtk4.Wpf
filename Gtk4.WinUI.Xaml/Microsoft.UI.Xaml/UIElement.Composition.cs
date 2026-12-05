using System.Numerics;
using global::Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;
using Wpf = System.Windows;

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

	/// <summary>
	/// Writes the composition transform of the element's visual to the engine peer. The peer pivots on the origin
	/// of <see cref="RenderTransformOrigin"/> unless the visual transform (which is about the top left) is set.
	/// </summary>
	internal void ApplyCompositionTransform(Wpf.Media.Transform? transform)
	{
		NoteTransformAboutToChange();
		if (RenderTransform != null)
		{
			ApplyComposedTransform(transform);
			return;
		}
		Peer.RenderTransformOrigin = transform == null
			? new Wpf.Point(RenderTransformOrigin.X, RenderTransformOrigin.Y)
			: new Wpf.Point(0, 0);
		Peer.RenderTransform = transform;
	}

	/// <summary>The element's own RenderTransform was written to the peer: restore the origin, redo the visual's.</summary>
	void OnRenderTransformApplied()
	{
		Peer.RenderTransformOrigin = new Wpf.Point(RenderTransformOrigin.X, RenderTransformOrigin.Y);
		ElementCompositionPreview.ReapplyTransform(this);
	}

	/// <summary>
	/// Starts the animation on the visual of the element (a group needs a <c>Target</c> per animation). The target
	/// <c>Rotation</c> (degrees) names the rotation like <c>UIElement.Rotation</c> does.
	/// </summary>
	public void StartAnimation(ICompositionAnimationBase animation) =>
		ElementCompositionPreview.ElementVisualOf(this).StartAnimationGroup(animation);

	public void StopAnimation(ICompositionAnimationBase animation) =>
		ElementCompositionPreview.ElementVisualOf(this).StopAnimationGroup(animation);
}
