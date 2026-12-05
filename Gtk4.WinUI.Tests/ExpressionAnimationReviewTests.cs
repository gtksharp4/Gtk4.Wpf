using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>The documented spellings and functions of the expression language, NaN, ticker lifetime and controllers.</summary>
public sealed class ExpressionAnimationReviewTests : IDisposable
{
	readonly Compositor _compositor = new Compositor();

	public ExpressionAnimationReviewTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	float Scalar(string expression)
	{
		var set = _compositor.CreatePropertySet();
		set.InsertScalar("Out", -1f);
		set.StartAnimation("Out", _compositor.CreateExpressionAnimation(expression));
		set.TryGetScalar("Out", out var value);
		return value;
	}

	T Value<T>(string expression, Action<CompositionPropertySet> insert, Func<CompositionPropertySet, T> read)
	{
		var set = _compositor.CreatePropertySet();
		insert(set);
		set.StartAnimation("Out", _compositor.CreateExpressionAnimation(expression));
		return read(set);
	}

	[Theory]
	[InlineData("ACos(0.5)", 1.0471976f)]
	[InlineData("acos(0.5)", 1.0471976f)]
	[InlineData("ASin(1)", 1.5707964f)]
	[InlineData("ATan(1)", 0.7853982f)]
	[InlineData("Ceil(1.2)", 2f)]
	[InlineData("Ceiling(1.2)", 2f)]
	[InlineData("Pi", 3.1415927f)]
	[InlineData("PI * 2", 6.2831855f)]
	[InlineData("(TRUE ? 1 : 2)", 1f)]
	public void Documented_spellings_are_accepted(string expression, float expected) =>
		Assert.Equal(expected, Scalar(expression), 4);

	[Fact]
	public void ColorRGB_builds_a_colour_as_lottie_generated_code_writes_it()
	{
		var color = Value("ColorRGB(255, 10, 20, 30)", s => s.InsertColor("Out", default),
			s => { s.TryGetColor("Out", out var c); return c; });
		Assert.Equal(Color.FromArgb(255, 10, 20, 30), color);
	}

	[Fact]
	public void ColorHsl_and_the_two_colour_lerps_work()
	{
		var red = Value("ColorHsl(0, 1, 0.5)", s => s.InsertColor("Out", default),
			s => { s.TryGetColor("Out", out var c); return c; });
		Assert.Equal(Color.FromArgb(255, 255, 0, 0), red);
		var blue = Value("ColorHsl(240, 1, 0.5)", s => s.InsertColor("Out", default),
			s => { s.TryGetColor("Out", out var c); return c; });
		Assert.Equal(Color.FromArgb(255, 0, 0, 255), blue);
		var rgb = Value("ColorLerpRGB(ColorRGB(255, 0, 0, 0), ColorRGB(255, 100, 200, 50), 0.5)",
			s => s.InsertColor("Out", default), s => { s.TryGetColor("Out", out var c); return c; });
		Assert.Equal(Color.FromArgb(255, 50, 100, 25), rgb);
		var hsl = Value("ColorLerpHSL(ColorHsl(0, 1, 0.5), ColorHsl(120, 1, 0.5), 0.5)",
			s => s.InsertColor("Out", default), s => { s.TryGetColor("Out", out var c); return c; });
		Assert.Equal(Color.FromArgb(255, 255, 255, 0), hsl);
	}

	[Fact]
	public void Scale_Slerp_and_the_constructors_work()
	{
		var scaled = Value("Scale(Vector3(1, 2, 3), 2)", s => s.InsertVector3("Out", default),
			s => { s.TryGetVector3("Out", out var v); return v; });
		Assert.Equal(new Vector3(2, 4, 6), scaled);
		var q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1f);
		var slerp = Value("Slerp(Quaternion(0, 0, 0, 1), Quaternion.CreateFromAxisAngle(Vector3(0, 0, 1), 1), 1)", s =>
			{
				s.InsertQuaternion("Out", default);
			}, s => { s.TryGetQuaternion("Out", out var v); return v; });
		Assert.Equal(q.Z, slerp.Z, 4);
		var m3 = Value("Matrix3x2(1, 0, 0, 1, 5, 6)", s => s.InsertMatrix3x2("Out", default),
			s => { s.TryGetMatrix3x2("Out", out var m); return m; });
		Assert.Equal(new Matrix3x2(1, 0, 0, 1, 5, 6), m3);
		var m4 = Value("Matrix4x4(Matrix3x2(1, 0, 0, 1, 5, 6))", s => s.InsertMatrix4x4("Out", default),
			s => { s.TryGetMatrix4x4("Out", out var m); return m; });
		Assert.Equal(new Matrix4x4(new Matrix3x2(1, 0, 0, 1, 5, 6)), m4);
		var m16 = Value("Matrix4x4(1,0,0,0, 0,1,0,0, 0,0,1,0, 7,8,9,1)", s => s.InsertMatrix4x4("Out", default),
			s => { s.TryGetMatrix4x4("Out", out var m); return m; });
		Assert.Equal(Matrix4x4.CreateTranslation(7, 8, 9), m16);
		var skew = Value("Matrix3x2.CreateSkew(0.5, 0)", s => s.InsertMatrix3x2("Out", default),
			s => { s.TryGetMatrix3x2("Out", out var m); return m; });
		Assert.Equal(Matrix3x2.CreateSkew(0.5f, 0), skew);
	}

	[Fact]
	public void CreateScale_takes_one_argument_only()
	{
		var set = _compositor.CreatePropertySet();
		set.InsertMatrix3x2("Out", default);
		Assert.Throws<ArgumentException>(() => set.StartAnimation("Out",
			_compositor.CreateExpressionAnimation("Matrix3x2.CreateScale(2, Vector2(1, 1))")));
	}

	[Fact]
	public void A_NaN_result_keeps_the_previous_value()
	{
		var set = _compositor.CreatePropertySet();
		set.InsertScalar("Out", 0f);
		set.InsertScalar("X", 4f);
		var animation = _compositor.CreateExpressionAnimation("Sqrt(s.X)");
		animation.SetReferenceParameter("s", set);
		set.StartAnimation("Out", animation);
		set.TryGetScalar("Out", out var first);
		Assert.Equal(2f, first);
		set.InsertScalar("X", -1f);
		AnimationClock.Advance(TimeSpan.FromMilliseconds(16));
		set.TryGetScalar("Out", out var kept);
		Assert.Equal(2f, kept);
		set.InsertScalar("X", 9f);
		AnimationClock.Advance(TimeSpan.FromMilliseconds(16));
		set.TryGetScalar("Out", out var resumed);
		Assert.Equal(3f, resumed);
	}

	[Fact]
	public void A_running_expression_does_not_keep_an_unreferenced_visual_alive()
	{
		int before = CompositionClock.TickerCount;
		var reference = StartOnUnreferencedVisual();
		for (int i = 0; i < 4; i++)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
		}
		Assert.False(reference.TryGetTarget(out _));
		AnimationClock.Advance(TimeSpan.FromMilliseconds(16));
		Assert.True(CompositionClock.TickerCount <= before, "the dead visual's expression is still ticking");
	}

	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
	WeakReference<CompositionObject> StartOnUnreferencedVisual()
	{
		var visual = _compositor.CreateSpriteVisual();
		var animation = _compositor.CreateExpressionAnimation("this.StartingValue");
		visual.StartAnimation("Opacity", animation);
		Assert.True(CompositionClock.TickerCount > 0);
		return new WeakReference<CompositionObject>(visual);
	}

	[Fact]
	public void A_controllers_Progress_can_be_driven_by_an_expression()
	{
		var visual = _compositor.CreateSpriteVisual();
		var animation = _compositor.CreateScalarKeyFrameAnimation();
		animation.InsertKeyFrame(0f, 0f);
		animation.InsertKeyFrame(1f, 100f, _compositor.CreateLinearEasingFunction());
		animation.Duration = TimeSpan.FromSeconds(1);
		visual.StartAnimation("Opacity", animation);
		var controller = visual.TryGetAnimationController("Opacity");
		controller.Pause();
		var source = _compositor.CreatePropertySet();
		source.InsertScalar("Progress", 0.5f);
		var binding = _compositor.CreateExpressionAnimation("_.Progress");
		binding.SetReferenceParameter("_", source);
		controller.StartAnimation("Progress", binding);
		Assert.Equal(0.5f, controller.Progress, 3);
		Assert.Equal(50f, visual.Opacity, 1);
		source.InsertScalar("Progress", 0.25f);
		AnimationClock.Advance(TimeSpan.FromMilliseconds(16));
		Assert.Equal(25f, visual.Opacity, 1);
	}
}
