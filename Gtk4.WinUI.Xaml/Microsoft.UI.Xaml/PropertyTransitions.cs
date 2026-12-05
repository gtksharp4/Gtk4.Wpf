using System;

namespace Microsoft.UI.Xaml;

/// <summary>
/// How a scalar property (<see cref="UIElement.Opacity"/>) animates when it changes. A change of
/// <see cref="UIElement.Opacity"/> in code runs a linear tween of <see cref="Duration"/> from the old to the new
/// value. <see cref="UIElement.RotationTransition"/> is stored only (the element has no Rotation here).
/// </summary>
public class ScalarTransition
{
	public ScalarTransition()
	{
	}

	/// <summary>The length of the transition; default 300 ms.</summary>
	public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(300);
}

/// <summary>Which components of a vector the <see cref="Vector3Transition"/> animates.</summary>
[Flags]
public enum Vector3TransitionComponents
{
	X = 1,
	Y = 2,
	Z = 4,
}

/// <summary>
/// How the Scale and Translation of an element animate when they change. Kept (Components and Duration) so code that
/// configures it runs unchanged; the element has no Scale or Translation here, so nothing animates.
/// </summary>
public class Vector3Transition
{
	public Vector3Transition()
	{
	}

	/// <summary>The components that animate; default X, Y and Z.</summary>
	public Vector3TransitionComponents Components { get; set; } =
		Vector3TransitionComponents.X | Vector3TransitionComponents.Y | Vector3TransitionComponents.Z;

	/// <summary>The length of the transition; default 300 ms.</summary>
	public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(300);
}
