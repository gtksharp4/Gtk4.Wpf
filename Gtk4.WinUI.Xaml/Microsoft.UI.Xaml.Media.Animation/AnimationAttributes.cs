using System;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>Marks a property that animates on the composition thread (a build-time marker).</summary>
public sealed class IndependentlyAnimatableAttribute : Attribute
{
	public IndependentlyAnimatableAttribute()
	{
	}
}

/// <summary>Marks a property that animates on the composition thread only under some conditions (a build-time marker).</summary>
public sealed class ConditionallyIndependentlyAnimatableAttribute : Attribute
{
	public ConditionallyIndependentlyAnimatableAttribute()
	{
	}
}

/// <summary>The parts of a connected animation whose animation can be replaced.</summary>
public enum ConnectedAnimationComponent
{
	OffsetX = 0,
	OffsetY = 1,
	CrossFade = 2,
	Scale = 3,
}
