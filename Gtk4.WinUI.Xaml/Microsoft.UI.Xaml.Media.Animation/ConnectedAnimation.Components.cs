using System.Collections.Generic;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;

namespace Microsoft.UI.Xaml.Media.Animation;

public sealed partial class ConnectedAnimation
{
	readonly Dictionary<ConnectedAnimationComponent, ICompositionAnimationBase> _components =
		new Dictionary<ConnectedAnimationComponent, ICompositionAnimationBase>();

	/// <summary>
	/// Replaces the animation of one part of the connected animation. The layer draws no default animation, so the
	/// custom animations are the only motion: <see cref="TryStart(UIElement)"/> starts each one on the visual of the
	/// destination, on its <c>Offset.X</c>, <c>Offset.Y</c>, <c>Opacity</c> (CrossFade) or <c>Scale</c>. A group is
	/// started as given (its animations name their targets). Null removes the custom animation of the part.
	/// </summary>
	public void SetAnimationComponent(ConnectedAnimationComponent component, ICompositionAnimationBase animation)
	{
		if (animation == null)
			_components.Remove(component);
		else
			_components[component] = animation;
	}

	static string TargetOf(ConnectedAnimationComponent component) => component switch
	{
		ConnectedAnimationComponent.OffsetX => "Offset.X",
		ConnectedAnimationComponent.OffsetY => "Offset.Y",
		ConnectedAnimationComponent.CrossFade => "Opacity",
		_ => "Scale",
	};

	void StartComponents(UIElement destination)
	{
		if (_components.Count == 0)
			return;
		var visual = ElementCompositionPreview.GetElementVisual(destination);
		foreach (var pair in _components)
		{
			if (pair.Value is CompositionAnimation single)
				visual.StartAnimation(TargetOf(pair.Key), single);
			else
				visual.StartAnimationGroup(pair.Value);
		}
	}
}
