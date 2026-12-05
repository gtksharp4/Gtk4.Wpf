using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>The Composition expression language and ExpressionAnimation, stepped by hand on the manual clock.</summary>
public sealed class ExpressionAnimationTests : IDisposable
{
	readonly Compositor _compositor = new Compositor();

	public ExpressionAnimationTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static void Step(int milliseconds = 16) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	/// <summary>Runs an expression into a property of the seed's type and returns the value.</summary>
	T Eval<T>(T seed, string expression, Action<ExpressionAnimation>? configure = null)
	{
		var set = _compositor.CreatePropertySet();
		Insert(set, seed!);
		var animation = _compositor.CreateExpressionAnimation(expression);
		configure?.Invoke(animation);
		set.StartAnimation("Out", animation);
		return Read<T>(set);
	}

	static void Insert(CompositionPropertySet set, object seed)
	{
		switch (seed)
		{
			case float v: set.InsertScalar("Out", v); break;
			case bool v: set.InsertBoolean("Out", v); break;
			case Vector2 v: set.InsertVector2("Out", v); break;
			case Vector3 v: set.InsertVector3("Out", v); break;
			case Vector4 v: set.InsertVector4("Out", v); break;
			case Color v: set.InsertColor("Out", v); break;
			case Quaternion v: set.InsertQuaternion("Out", v); break;
			case Matrix3x2 v: set.InsertMatrix3x2("Out", v); break;
			case Matrix4x4 v: set.InsertMatrix4x4("Out", v); break;
			default: throw new NotSupportedException();
		}
	}

	static T Read<T>(CompositionPropertySet set)
	{
		object value;
		switch (default(T))
		{
			case float:
				set.TryGetScalar("Out", out var f);
				value = f;
				break;
			case bool:
				set.TryGetBoolean("Out", out var b);
				value = b;
				break;
			case Vector2:
				set.TryGetVector2("Out", out var v2);
				value = v2;
				break;
			case Vector3:
				set.TryGetVector3("Out", out var v3);
				value = v3;
				break;
			case Vector4:
				set.TryGetVector4("Out", out var v4);
				value = v4;
				break;
			case Color:
				set.TryGetColor("Out", out var c);
				value = c;
				break;
			case Quaternion:
				set.TryGetQuaternion("Out", out var q);
				value = q;
				break;
			case Matrix3x2:
				set.TryGetMatrix3x2("Out", out var m3);
				value = m3;
				break;
			default:
				set.TryGetMatrix4x4("Out", out var m4);
				value = m4;
				break;
		}
		return (T)value;
	}

	[Theory]
	[InlineData("1 + 2 * 3", 7f)]
	[InlineData("(1 + 2) * 3", 9f)]
	[InlineData("-2 + 5", 3f)]
	[InlineData("10 - 4 - 3", 3f)]
	[InlineData("10 / 4", 2.5f)]
	[InlineData("10 % 4", 2f)]
	[InlineData("0.5f * 4", 2f)]
	[InlineData(".25 + 1e1", 10.25f)]
	[InlineData("2 * -3", -6f)]
	[InlineData("- -3", 3f)]
	[InlineData("1 < 2 ? 10 : 20", 10f)]
	[InlineData("1 > 2 ? 10 : 20", 20f)]
	[InlineData("true ? 1 : false ? 2 : 3", 1f)]
	[InlineData("false ? 1 : true ? 2 : 3", 2f)]
	[InlineData("2 >= 2 && 3 <= 2 ? 1 : 0", 0f)]
	[InlineData("2 >= 2 || 3 <= 2 ? 1 : 0", 1f)]
	[InlineData("1 == 1 && 1 != 2 ? 5 : 6", 5f)]
	[InlineData("!(1 > 2) ? 5 : 6", 5f)]
	[InlineData("1 + 2 > 2 ? 1 : 0", 1f)]
	public void Scalar_operators_follow_precedence(string expression, float expected) =>
		Assert.Equal(expected, Eval(0f, expression), 4);

	[Theory]
	[InlineData("Abs(-3)", 3f)]
	[InlineData("Clamp(5, 0, 3)", 3f)]
	[InlineData("Clamp(-5, 0, 3)", 0f)]
	[InlineData("Clamp(2, 0, 3)", 2f)]
	[InlineData("Lerp(10, 20, 0.25)", 12.5f)]
	[InlineData("Min(3, 4)", 3f)]
	[InlineData("Max(3, 4)", 4f)]
	[InlineData("Sin(0)", 0f)]
	[InlineData("Cos(0)", 1f)]
	[InlineData("Tan(0)", 0f)]
	[InlineData("Sqrt(16)", 4f)]
	[InlineData("Square(3)", 9f)]
	[InlineData("Pow(2, 10)", 1024f)]
	[InlineData("Mod(7, 4)", 3f)]
	[InlineData("Round(2.5)", 3f)]
	[InlineData("Floor(2.9)", 2f)]
	[InlineData("Ceiling(2.1)", 3f)]
	[InlineData("Ln(1)", 0f)]
	[InlineData("Log10(1000)", 3f)]
	[InlineData("ToDegrees(3.14159274)", 180f)]
	[InlineData("ToRadians(180)", 3.14159274f)]
	[InlineData("Acos(1)", 0f)]
	[InlineData("Asin(0)", 0f)]
	[InlineData("Atan(0)", 0f)]
	[InlineData("Max(Min(1, 2), Abs(-0.5))", 1f)]
	public void Scalar_functions_give_their_values(string expression, float expected) =>
		Assert.Equal(expected, Eval(0f, expression), 3);

	[Fact]
	public void Vector_constructors_arithmetic_and_swizzles_work()
	{
		Assert.Equal(new Vector2(4, 6), Eval(Vector2.Zero, "Vector2(1, 2) + Vector2(3, 4)"));
		Assert.Equal(new Vector3(2, 4, 6), Eval(Vector3.Zero, "Vector3(1, 2, 3) * 2"));
		Assert.Equal(new Vector3(2, 4, 6), Eval(Vector3.Zero, "2 * Vector3(1, 2, 3)"));
		Assert.Equal(new Vector3(0.5f, 1, 1.5f), Eval(Vector3.Zero, "Vector3(1, 2, 3) / 2"));
		Assert.Equal(new Vector4(1, 2, 3, 4), Eval(Vector4.Zero, "Vector4(1, 2, 3, 4)"));
		Assert.Equal(new Vector2(3, 2), Eval(Vector2.Zero, "Vector3(2, 3, 4).YX + Vector2(0, 0)"));
		Assert.Equal(new Vector2(1, 2), Eval(Vector2.Zero, "Vector3(1, 2, 3).XY"));
		Assert.Equal(new Vector3(3, 2, 1), Eval(Vector3.Zero, "Vector3(1, 2, 3).ZYX"));
		Assert.Equal(7f, Eval(0f, "Vector3(5, 6, 7).Z"));
		Assert.Equal(new Vector3(0, 0, 0), Eval(Vector3.One, "-Vector3(0, 0, 0)"));
		Assert.Equal(new Vector2(-1, -2), Eval(Vector2.Zero, "-Vector2(1, 2)"));
	}

	[Fact]
	public void Vector_functions_work()
	{
		Assert.Equal(5f, Eval(0f, "Length(Vector2(3, 4))"), 4);
		Assert.Equal(25f, Eval(0f, "LengthSquared(Vector2(3, 4))"), 4);
		Assert.Equal(5f, Eval(0f, "Distance(Vector3(1, 1, 1), Vector3(4, 5, 1))"), 4);
		Assert.Equal(25f, Eval(0f, "DistanceSquared(Vector3(1, 1, 1), Vector3(4, 5, 1))"), 4);
		Assert.Equal(11f, Eval(0f, "Dot(Vector2(1, 2), Vector2(3, 4))"), 4);
		Assert.Equal(new Vector3(0, 0, 1), Eval(Vector3.Zero, "Cross(Vector3(1, 0, 0), Vector3(0, 1, 0))"));
		Assert.Equal(new Vector2(0.6f, 0.8f), Eval(Vector2.Zero, "Normalize(Vector2(3, 4))"));
		Assert.Equal(new Vector2(5, 10), Eval(Vector2.Zero, "Lerp(Vector2(0, 0), Vector2(10, 20), 0.5)"));
		Assert.Equal(new Vector3(1, 5, 3), Eval(Vector3.Zero, "Max(Vector3(1, 2, 3), Vector3(0, 5, 0))"));
		Assert.Equal(new Vector2(1, 2), Eval(Vector2.Zero, "Abs(Vector2(-1, -2))"));
		Assert.Equal(new Vector3(5, 2, 2), Eval(Vector3.Zero, "Clamp(Vector3(5, 2, 0), Vector3(2, 2, 2), Vector3(9, 9, 2))"));
	}

	[Fact]
	public void Colours_blend_and_construct()
	{
		var red = Color.FromArgb(255, 255, 0, 0);
		var blue = Color.FromArgb(255, 0, 0, 255);
		var mid = Eval(red, "ColorLerp(c1, c2, 0.5)", a =>
		{
			a.SetColorParameter("c1", red);
			a.SetColorParameter("c2", blue);
		});
		Assert.Equal(Color.FromArgb(255, 128, 0, 128), mid);
		Assert.Equal(Color.FromArgb(10, 20, 30, 40), Eval(red, "ColorRgb(10, 20, 30, 40)"));
		Assert.Equal(200f, Eval(0f, "c.R", a => a.SetColorParameter("c", Color.FromArgb(1, 200, 3, 4))));
	}

	[Fact]
	public void Matrices_and_quaternions_are_built_and_composed()
	{
		var translation = Eval(Matrix3x2.Identity, "Matrix3x2.CreateTranslation(Vector2(5, 7))");
		Assert.Equal(Matrix3x2.CreateTranslation(5, 7), translation);
		var combined = Eval(Matrix3x2.Identity, "Matrix3x2.CreateTranslation(Vector2(1, 0)) * Matrix3x2.CreateScale(2)");
		Assert.Equal(Matrix3x2.CreateTranslation(1, 0) * Matrix3x2.CreateScale(2), combined);
		Assert.Equal(Matrix3x2.CreateScale(2, 3), Eval(Matrix3x2.Identity, "Matrix3x2.CreateFromScale(Vector2(2, 3))"));
		Assert.Equal(Matrix4x4.CreateTranslation(1, 2, 3),
			Eval(Matrix4x4.Identity, "Matrix4x4.CreateFromTranslation(Vector3(1, 2, 3))"));
		Assert.Equal(7f, Eval(0f, "Matrix4x4.CreateTranslation(Vector3(1, 2, 3)).M41 + 6"));
		var turn = Eval(Quaternion.Identity, "Quaternion.CreateFromAxisAngle(Vector3(0, 0, 1), 1.5707964)");
		Assert.Equal(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2).Z, turn.Z, 4);
		var moved = Eval(Vector2.Zero, "Transform(Vector2(1, 1), Matrix3x2.CreateTranslation(Vector2(2, 3)))");
		Assert.Equal(new Vector2(3, 4), moved);
		var inverse = Eval(Matrix3x2.Identity, "Inverse(Matrix3x2.CreateTranslation(Vector2(2, 3)))");
		Assert.Equal(Matrix3x2.CreateTranslation(-2, -3), inverse);
	}

	[Fact]
	public void Parameters_of_every_kind_are_read()
	{
		Assert.Equal(7f, Eval(0f, "a + 4", a => a.SetScalarParameter("a", 3)));
		Assert.Equal(new Vector2(3, 4), Eval(Vector2.Zero, "a", a => a.SetVector2Parameter("a", new Vector2(3, 4))));
		Assert.Equal(new Vector3(1, 2, 3), Eval(Vector3.Zero, "a", a => a.SetVector3Parameter("a", new Vector3(1, 2, 3))));
		Assert.Equal(new Vector4(1, 2, 3, 4), Eval(Vector4.Zero, "a", a => a.SetVector4Parameter("a", new Vector4(1, 2, 3, 4))));
		Assert.Equal(2f, Eval(0f, "a ? 2 : 3", a => a.SetBooleanParameter("a", true)));
		Assert.Equal(Quaternion.Identity, Eval(new Quaternion(1, 0, 0, 0), "a",
			a => a.SetQuaternionParameter("a", Quaternion.Identity)));
		Assert.Equal(Matrix4x4.CreateScale(2), Eval(Matrix4x4.Identity, "a",
			a => a.SetMatrix4x4Parameter("a", Matrix4x4.CreateScale(2))));
		Assert.Equal(Matrix3x2.CreateScale(2), Eval(Matrix3x2.Identity, "a",
			a => a.SetMatrix3x2Parameter("a", Matrix3x2.CreateScale(2))));
		Assert.Equal(1f, Eval(0f, "a.X + b.Y", a =>
		{
			a.SetVector2Parameter("a", new Vector2(1, 0));
			a.SetVector3Parameter("b", new Vector3(0, 0, 0));
		}));
	}

	[Fact]
	public void Parameters_are_read_when_the_animation_starts()
	{
		var set = _compositor.CreatePropertySet();
		set.InsertScalar("Out", 0f);
		var animation = _compositor.CreateExpressionAnimation("a");
		animation.SetScalarParameter("a", 1);
		set.StartAnimation("Out", animation);
		animation.SetScalarParameter("a", 2);
		Step();
		set.TryGetScalar("Out", out var value);
		Assert.Equal(1f, value);
	}

	[Fact]
	public void A_reference_parameter_is_read_live_and_the_target_follows_each_frame()
	{
		var source = _compositor.CreateSpriteVisual();
		var target = _compositor.CreateSpriteVisual();
		var animation = _compositor.CreateExpressionAnimation("source.Offset.X * 2 + 1");
		animation.SetReferenceParameter("source", source);
		target.StartAnimation("Opacity", animation);
		Assert.Equal(1f, target.Opacity);
		source.Offset = new Vector3(0.25f, 0, 0);
		Assert.Equal(1f, target.Opacity);
		Step();
		Assert.Equal(1.5f, target.Opacity, 4);
		source.Offset = new Vector3(0.5f, 0, 0);
		Step();
		Assert.Equal(2f, target.Opacity, 4);
	}

	[Fact]
	public void SetExpressionReferenceParameter_reads_a_composition_object()
	{
		var source = _compositor.CreateSpriteVisual();
		source.Size = new Vector2(40, 10);
		var animation = _compositor.CreateExpressionAnimation("s.Size.X / 80");
		animation.SetExpressionReferenceParameter("s", source);
		var target = _compositor.CreateSpriteVisual();
		target.StartAnimation("Opacity", animation);
		Assert.Equal(0.5f, target.Opacity, 4);
	}

	[Fact]
	public void A_property_set_is_an_expression_source()
	{
		var set = _compositor.CreatePropertySet();
		set.InsertScalar("Progress", 0.5f);
		set.InsertVector3("Shift", new Vector3(10, 20, 0));
		var visual = _compositor.CreateSpriteVisual();
		var animation = _compositor.CreateExpressionAnimation("Vector3(p.Shift.X * p.Progress, p.Shift.Y, 0)");
		animation.SetReferenceParameter("p", set);
		visual.StartAnimation("Offset", animation);
		Assert.Equal(new Vector3(5, 20, 0), visual.Offset);
		set.InsertScalar("Progress", 1f);
		Step();
		Assert.Equal(new Vector3(10, 20, 0), visual.Offset);
	}

	[Fact]
	public void The_properties_of_a_visual_are_reached_through_Properties()
	{
		var owner = _compositor.CreateContainerVisual();
		owner.Properties.InsertScalar("Level", 0.25f);
		var animation = _compositor.CreateExpressionAnimation("o.Properties.Level");
		animation.SetReferenceParameter("o", owner);
		var target = _compositor.CreateSpriteVisual();
		target.StartAnimation("Opacity", animation);
		Assert.Equal(0.25f, target.Opacity);
	}

	[Fact]
	public void An_expression_can_read_another_expression_in_the_same_frame()
	{
		var a = _compositor.CreatePropertySet();
		a.InsertScalar("V", 1f);
		var b = _compositor.CreatePropertySet();
		b.InsertScalar("V", 0f);
		var c = _compositor.CreatePropertySet();
		c.InsertScalar("V", 0f);
		var first = _compositor.CreateExpressionAnimation("a.V + 1");
		first.SetReferenceParameter("a", a);
		var second = _compositor.CreateExpressionAnimation("b.V + 1");
		second.SetReferenceParameter("b", b);
		// Started in reverse order of the dependency: the second is evaluated first, and needs another pass.
		c.StartAnimation("V", second);
		b.StartAnimation("V", first);
		a.InsertScalar("V", 10f);
		Step();
		c.TryGetScalar("V", out var value);
		Assert.Equal(12f, value);
	}

	[Fact]
	public void The_target_and_its_values_are_available_to_the_expression()
	{
		var visual = _compositor.CreateSpriteVisual();
		visual.Opacity = 0.5f;
		var starting = _compositor.CreateExpressionAnimation("this.StartingValue * 0.5");
		visual.StartAnimation("Opacity", starting);
		Assert.Equal(0.25f, visual.Opacity, 4);
		visual.Offset = new Vector3(8, 0, 0);
		var self = _compositor.CreateExpressionAnimation("this.Target.Offset.X / 16");
		visual.StartAnimation("Opacity", self);
		Assert.Equal(0.5f, visual.Opacity, 4);
		var current = _compositor.CreateExpressionAnimation("this.CurrentValue");
		visual.StartAnimation("Opacity", current);
		Assert.Equal(0.5f, visual.Opacity, 4);
	}

	[Fact]
	public void A_component_of_a_property_is_a_scalar_target()
	{
		var source = _compositor.CreatePropertySet();
		source.InsertScalar("V", 4f);
		var visual = _compositor.CreateSpriteVisual();
		var animation = _compositor.CreateExpressionAnimation("s.V * 10");
		animation.SetReferenceParameter("s", source);
		visual.StartAnimation("Offset.Y", animation);
		Assert.Equal(new Vector3(0, 40, 0), visual.Offset);
		var rotation = _compositor.CreateExpressionAnimation("90");
		visual.StartAnimation("RotationAngleInDegrees", rotation);
		Assert.Equal(MathF.PI / 2, visual.RotationAngle, 4);
	}

	[Fact]
	public void Stopping_the_animation_leaves_the_value_and_ends_the_updates()
	{
		var source = _compositor.CreatePropertySet();
		source.InsertScalar("V", 1f);
		var visual = _compositor.CreateSpriteVisual();
		var animation = _compositor.CreateExpressionAnimation("s.V");
		animation.SetReferenceParameter("s", source);
		visual.StartAnimation("Opacity", animation);
		source.InsertScalar("V", 0.6f);
		Step();
		Assert.Equal(0.6f, visual.Opacity);
		visual.StopAnimation("Opacity");
		source.InsertScalar("V", 0.1f);
		Step();
		Assert.Equal(0.6f, visual.Opacity);
	}

	[Fact]
	public void A_key_frame_animation_replaces_an_expression_and_the_other_way_round()
	{
		var source = _compositor.CreatePropertySet();
		source.InsertScalar("V", 0.9f);
		var visual = _compositor.CreateSpriteVisual();
		var expression = _compositor.CreateExpressionAnimation("s.V");
		expression.SetReferenceParameter("s", source);
		visual.StartAnimation("Opacity", expression);
		var fade = _compositor.CreateScalarKeyFrameAnimation();
		fade.InsertKeyFrame(1f, 0f);
		fade.Duration = TimeSpan.FromSeconds(1);
		visual.StartAnimation("Opacity", fade);
		source.InsertScalar("V", 0.3f);
		Step(500);
		Assert.Equal(0.45f, visual.Opacity, 3);
		visual.StartAnimation("Opacity", expression);
		Assert.Equal(0.3f, visual.Opacity, 4);
		Step(1000);
		Assert.Equal(0.3f, visual.Opacity, 4);
	}

	[Fact]
	public void An_expression_animation_drives_a_group_started_on_a_visual()
	{
		var source = _compositor.CreatePropertySet();
		source.InsertScalar("V", 0.5f);
		var visual = _compositor.CreateSpriteVisual();
		var animation = _compositor.CreateExpressionAnimation("s.V");
		animation.SetReferenceParameter("s", source);
		animation.Target = "Opacity";
		var group = _compositor.CreateAnimationGroup();
		group.Add(animation);
		visual.StartAnimationGroup(group);
		Assert.Equal(0.5f, visual.Opacity);
		visual.StopAnimationGroup(group);
		source.InsertScalar("V", 0.2f);
		Step();
		Assert.Equal(0.5f, visual.Opacity);
	}

	[Theory]
	[InlineData("1 +")]
	[InlineData("(1 + 2")]
	[InlineData("1 2")]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData("Unknown(1)")]
	[InlineData("Abs()")]
	[InlineData("Abs(1, 2)")]
	[InlineData("missing + 1")]
	[InlineData("1 # 2")]
	[InlineData("this.Bogus")]
	[InlineData("this")]
	[InlineData("1 ? 2 : 3")]
	[InlineData("Vector2(1, 2)")]
	[InlineData("Vector2(1, 2).Q + 1")]
	[InlineData("true + 1")]
	[InlineData("Length(1)")]
	[InlineData("1 < Vector2(1, 1) ? 1 : 2")]
	public void An_invalid_expression_throws_when_the_animation_starts(string expression)
	{
		var visual = _compositor.CreateSpriteVisual();
		var animation = _compositor.CreateExpressionAnimation(expression);
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Opacity", animation));
	}

	[Fact]
	public void A_failed_start_leaves_the_running_animation_alone()
	{
		var visual = _compositor.CreateSpriteVisual();
		var good = _compositor.CreateExpressionAnimation("0.5");
		visual.StartAnimation("Opacity", good);
		Assert.Throws<ArgumentException>(() =>
			visual.StartAnimation("Opacity", _compositor.CreateExpressionAnimation("Vector2(1, 1)")));
		visual.Opacity = 1f;
		Step();
		Assert.Equal(0.5f, visual.Opacity);
	}

	[Fact]
	public void A_reference_to_an_unknown_property_does_not_stop_the_animation_later()
	{
		var source = _compositor.CreatePropertySet();
		source.InsertScalar("V", 1f);
		var animation = _compositor.CreateExpressionAnimation("s.V");
		animation.SetReferenceParameter("s", source);
		var visual = _compositor.CreateSpriteVisual();
		Assert.Throws<ArgumentException>(() =>
			visual.StartAnimation("Opacity", _compositor.CreateExpressionAnimation("s.Nope")));
		visual.StartAnimation("Opacity", animation);
		Assert.Equal(1f, visual.Opacity);
	}

	[Fact]
	public void CreateExpressionAnimation_keeps_the_expression_text()
	{
		Assert.Equal("1 + 1", _compositor.CreateExpressionAnimation("1 + 1").Expression);
		var animation = _compositor.CreateExpressionAnimation();
		Assert.Equal(string.Empty, animation.Expression);
		animation.Expression = "2";
		Assert.Equal("2", animation.Expression);
	}

	[Fact]
	public void PopulatePropertyInfo_reports_whether_the_property_exists()
	{
		var visual = _compositor.CreateSpriteVisual();
		var info = _compositor.CreateAnimationPropertyInfo();
		visual.PopulatePropertyInfo("Opacity", info);
		Assert.Equal(AnimationPropertyAccessMode.ReadWrite, info.AccessMode);
		Assert.Same(visual, info.GetResolvedCompositionObject());
		Assert.Equal("Opacity", info.GetResolvedCompositionObjectProperty());
		visual.PopulatePropertyInfo("Nope", info);
		Assert.Equal(AnimationPropertyAccessMode.None, info.AccessMode);
	}
}
