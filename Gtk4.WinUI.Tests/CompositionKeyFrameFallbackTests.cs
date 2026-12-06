using System;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The expression reads that fall back to a property set, and the bool key frame animation.</summary>
public sealed class CompositionKeyFrameFallbackTests : IDisposable
{
	readonly Compositor _compositor = new Compositor();

	public CompositionKeyFrameFallbackTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static void Step(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	[Fact]
	public void An_expression_reads_a_property_that_only_the_property_set_of_a_visual_has()
	{
		var source = _compositor.CreateSpriteVisual();
		source.Properties.InsertScalar("Foo", 0.25f);
		var target = _compositor.CreateSpriteVisual();
		var animation = _compositor.CreateExpressionAnimation("v.Foo");
		animation.SetReferenceParameter("v", source);
		target.StartAnimation("Opacity", animation);
		Assert.Equal(0.25f, target.Opacity, 3);
		source.Properties.InsertScalar("Foo", 0.5f);
		Step(16);
		Assert.Equal(0.5f, target.Opacity, 3);
	}

	[Fact]
	public void A_boolean_key_frame_animation_hides_a_visual_until_its_key_frame()
	{
		var visual = _compositor.CreateSpriteVisual();
		var animation = _compositor.CreateBooleanKeyFrameAnimation();
		animation.Duration = TimeSpan.FromSeconds(1);
		animation.InsertKeyFrame(0f, false);
		animation.InsertKeyFrame(0.5f, true);
		visual.StartAnimation("IsVisible", animation);
		Assert.False(visual.IsVisible);
		Step(400);
		Assert.False(visual.IsVisible);
		Step(100);
		Assert.True(visual.IsVisible);
		Step(500);
		Assert.True(visual.IsVisible);
	}
}
