using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using global::Windows.Graphics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls.AnimatedVisuals;

/// <summary>
/// The animated Back icon of WinUI. The composition tree is the Lottie-generated one of microsoft-ui-xaml
/// (MIT, the LottieGen output ported to C#): the same shapes, key frames and markers, built on the layer's
/// composition engine. The "Foreground" colour property (<see cref="IAnimatedVisualSource2.SetColorProperty"/>)
/// colours the icon. Expression key frames (the generator's smoothing between two Lottie segments) are evaluated
/// by the animation runtime against the progress-bound properties, like the other key frames.
/// </summary>
public sealed class AnimatedBackVisualSource : IAnimatedVisualSource, IAnimatedVisualSource2
{
	static readonly IReadOnlyDictionary<string, double> _markers = new Dictionary<string, double>
	{
		["NormalToPointerOver_Start"] = 0.0,
		["NormalToPointerOver_End"] = 0.113125,
		["NormalToPressed_Start"] = 0.125625,
		["NormalToPressed_End"] = 0.238125,
		["PointerOverToNormal_Start"] = 0.250625,
		["PointerOverToNormal_End"] = 0.363125,
		["PointerOverToPressed_Start"] = 0.375625,
		["PointerOverToPressed_End"] = 0.488125,
		["PressedToNormal_Start"] = 0.500625,
		["PressedToNormal_End"] = 0.738125,
		["PressedToPointerOver_Start"] = 0.750625,
		["PressedToPointerOver_End"] = 0.988125,
	};

	CompositionPropertySet? _themeProperties;
	Color _themeForeground = Color.FromArgb(255, 0, 0, 0);

	public AnimatedBackVisualSource()
	{
	}

	/// <summary>The progress marker names (for example "NormalToPointerOver_Start") and their progress values.</summary>
	public IReadOnlyDictionary<string, double> Markers => _markers;

	/// <summary>Only "Foreground" is a colour property of the visual; any other name is ignored.</summary>
	public void SetColorProperty(string propertyName, Color value)
	{
		if (propertyName != "Foreground")
			return;
		_themeForeground = value;
		_themeProperties?.InsertVector4("Foreground", ColorAsVector4(_themeForeground));
	}

	public IAnimatedVisual TryCreateAnimatedVisual(Compositor compositor, out object diagnostics)
	{
		if (_themeProperties == null)
		{
			_themeProperties = compositor.CreatePropertySet();
			_themeProperties.InsertVector4("Foreground", ColorAsVector4(_themeForeground));
		}
		diagnostics = null!;
		return new AnimatedVisual(compositor, _themeProperties);
	}

	static Vector4 ColorAsVector4(Color color) => new Vector4(color.R, color.G, color.B, color.A);

	sealed class AnimatedVisual : LottieVisualBase, IAnimatedVisual
	{
		const long c_durationTicks = 13333333L;
		CompositionColorBrush _themeColor_Foreground = null!;
		CompositionPathGeometry _pathGeometry_0 = null!;
		CompositionPathGeometry _pathGeometry_1 = null!;
		CompositionPathGeometry _pathGeometry_2 = null!;
		ContainerVisual _root = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_0 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_1 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_2 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_3 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_4 = null!;
		ExpressionAnimation _rootProgress = null!;
		InsetClip _insetClip_0 = null!;
		StepEasingFunction _holdThenStepEasingFunction = null!;
		StepEasingFunction _stepThenHoldEasingFunction = null!;

		public AnimatedVisual(Compositor compositor, CompositionPropertySet themeProperties)
			: base(compositor, themeProperties, c_durationTicks)
		{
			_ = Root();
		}

		public TimeSpan Duration => new TimeSpan(c_durationTicks);

		public Visual RootVisual => _root;

		public Vector2 Size => new Vector2(48.0F, 48.0F);

		public void Dispose()
		{
			DisposeAnimatedObjects();
			_root?.Dispose();
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_0()
		{
			var result = CreateBooleanKeyFrameAnimation(0.125F, true);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_1()
		{
			var result = CreateBooleanKeyFrameAnimation(0.375F, false);
			return result;
		}

		IGeometrySource2D Geometry_0()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(7.5F, 0.499000013F);
			b.AddBezier(7.77600002F, 0.499000013F, 8.0F, 0.275000006F, 8.0F, -0.00100000005F);
			b.AddBezier(8.0F, -0.27700001F, 7.77600002F, -0.500999987F, 7.5F, -0.500999987F);
			b.AddLine(7.5F, 0.499000013F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_1()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(-5.33400011F, 0.495000005F);
			b.AddLine(7.5F, 0.499000013F);
			b.AddLine(7.5F, -0.500999987F);
			b.AddLine(-5.33099985F, -0.504999995F);
			b.AddLine(-5.33400011F, 0.495000005F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_2()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(-0.837000012F, 6.86800003F);
			b.AddBezier(-0.633000016F, 7.0539999F, -0.317000002F, 7.03999996F, -0.130999997F, 6.83599997F);
			b.AddBezier(0.0549999997F, 6.63199997F, 0.0410000011F, 6.31500006F, -0.163000003F, 6.12900019F);
			b.AddLine(-6.33099985F, 0.499000013F);
			b.AddLine(-5.32800007F, 0.488999993F);
			b.AddLine(-5.32800007F, -0.510999978F);
			b.AddLine(-6.32800007F, -0.500999987F);
			b.AddLine(-0.163000003F, -6.12900019F);
			b.AddBezier(0.0410000011F, -6.31500006F, 0.0549999997F, -6.63199997F, -0.130999997F, -6.83599997F);
			b.AddBezier(-0.317000002F, -7.03999996F, -0.633000016F, -7.0539999F, -0.837000012F, -6.86800003F);
			b.AddLine(-7.75299978F, -0.55400002F);
			b.AddBezier(-7.89300013F, -0.425999999F, -7.97300005F, -0.257999986F, -7.99300003F, -0.0850000009F);
			b.AddBezier(-7.99800014F, -0.0579999983F, -8.0F, -0.0299999993F, -8.0F, -0.00100000005F);
			b.AddBezier(-8.0F, 0.0260000005F, -7.99800014F, 0.0520000011F, -7.99399996F, 0.0780000016F);
			b.AddBezier(-7.97599983F, 0.254000008F, -7.89499998F, 0.423999995F, -7.75299978F, 0.55400002F);
			b.AddLine(-0.837000012F, 6.86800003F);
			b.EndFigure(true);
			return b.Build();
		}

		CompositionColorBrush ThemeColor_Foreground()
		{
			var result = _themeColor_Foreground = _c.CreateColorBrush();
			BindProperty(result, "Color", "ColorRGB(_theme.Foreground.W,_theme.Foreground.X,_theme.Foreground.Y,_theme.Foreground.Z)", "_theme", ThemeProperties);
			return result;
		}

		CompositionContainerShape ContainerShape()
		{
			var result = _c.CreateContainerShape();
			var shapes = result.Shapes;
			shapes.Add(SpriteShape_0());
			shapes.Add(SpriteShape_1());
			StartProgressBoundAnimation(result, "Offset", OffsetVector2Animation_0(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry_0()
		{
			return _pathGeometry_0 = _c.CreatePathGeometry(new CompositionPath(Geometry_0()));
		}

		CompositionPathGeometry PathGeometry_1()
		{
			return _pathGeometry_1 = _c.CreatePathGeometry(new CompositionPath(Geometry_1()));
		}

		CompositionPathGeometry PathGeometry_2()
		{
			return _pathGeometry_2 = _c.CreatePathGeometry(new CompositionPath(Geometry_2()));
		}

		CompositionSpriteShape SpriteShape_0()
		{
			var geometry = PathGeometry_0();
			var result = CreateSpriteShape(geometry, new Matrix3x2(2.25F, 0.0F, 0.0F, 2.25F, 0.0F, 0.0F), ThemeColor_Foreground());
			return result;
		}

		CompositionSpriteShape SpriteShape_1()
		{
			var result = _c.CreateSpriteShape(PathGeometry_1());
			result.CenterPoint = new Vector2(7.5F, -0.00300000003F);
			result.Offset = new Vector2(9.375F, -0.00400000019F);
			result.FillBrush = _themeColor_Foreground;
			StartProgressBoundAnimation(result, "Scale.X", ScaleXScalarAnimation_2p25_to_2p25(), RootProgress());
			StartProgressBoundAnimation(result, "Scale.Y", ScaleYScalarAnimation_2p25_to_2p25(), _rootProgress);
			return result;
		}

		CompositionSpriteShape SpriteShape_2()
		{
			var result = _c.CreateSpriteShape(PathGeometry_2());
			result.Scale = new Vector2(2.25F, 2.25F);
			result.FillBrush = _themeColor_Foreground;
			StartProgressBoundAnimation(result, "Offset", OffsetVector2Animation_1(), _rootProgress);
			return result;
		}

		CompositionSpriteShape SpriteShape_3()
		{
			var geometry = _pathGeometry_0;
			var result = CreateSpriteShape(geometry, new Matrix3x2(2.25F, 0.0F, 0.0F, 2.25F, 24.0F, 24.0F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_4()
		{
			var geometry = _pathGeometry_1;
			var result = CreateSpriteShape(geometry, new Matrix3x2(2.25F, 0.0F, 0.0F, 2.25F, 24.0F, 23.9997501F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_5()
		{
			var geometry = _pathGeometry_2;
			var result = CreateSpriteShape(geometry, new Matrix3x2(2.25F, 0.0F, 0.0F, 2.25F, 24.0F, 24.0F), _themeColor_Foreground);
			return result;
		}

		ContainerVisual ContainerVisual_0()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = InsetClip_0();
			result.IsVisible = false;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_0());
			StartProgressBoundAnimation(result, "Opacity", OpacityScalarAnimation_1_to_1_0(), _rootProgress);
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_0(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_1()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_1());
			StartProgressBoundAnimation(result, "Opacity", OpacityScalarAnimation_1_to_1_1(), _rootProgress);
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_1(), _rootProgress);
			return result;
		}

		ContainerVisual Root()
		{
			var result = _root = _c.CreateContainerVisual();
			var propertySet = result.Properties;
			propertySet.InsertScalar("Progress", 0.0F);
			propertySet.InsertScalar("t0", 0.0F);
			var children = result.Children;
			children.InsertAtTop(ContainerVisual_0());
			children.InsertAtTop(ContainerVisual_1());
			StartProgressBoundAnimation(propertySet, "t0", t0ScalarAnimation_0_to_1(), _rootProgress);
			return result;
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_0()
		{
			return _cubicBezierEasingFunction_0 = _c.CreateCubicBezierEasingFunction(new Vector2(0.166999996F, 0.166999996F), new Vector2(0.0F, 1.0F));
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_1()
		{
			return _cubicBezierEasingFunction_1 = _c.CreateCubicBezierEasingFunction(new Vector2(0.550000012F, 0.0F), new Vector2(0.75F, 1.0F));
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_2()
		{
			return _cubicBezierEasingFunction_2 = _c.CreateCubicBezierEasingFunction(new Vector2(0.349999994F, 0.0F), new Vector2(0.0F, 1.0F));
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_3()
		{
			return _cubicBezierEasingFunction_3 = _c.CreateCubicBezierEasingFunction(new Vector2(0.166999996F, 0.0F), new Vector2(0.0F, 1.0F));
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_4()
		{
			return _cubicBezierEasingFunction_4 = _c.CreateCubicBezierEasingFunction(new Vector2(0.850000024F, 0.0F), new Vector2(0.75F, 1.0F));
		}

		ExpressionAnimation RootProgress()
		{
			var result = _rootProgress = _c.CreateExpressionAnimation("_.Progress");
			result.SetReferenceParameter("_", _root);
			return result;
		}

		InsetClip InsetClip_0()
		{
			var result = _insetClip_0 = _c.CreateInsetClip();
			return result;
		}

		ScalarKeyFrameAnimation OpacityScalarAnimation_1_to_1_0()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 1.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.125F, 1.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.25F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.375F, 1.0F, _holdThenStepEasingFunction);
			return result;
		}

		ScalarKeyFrameAnimation OpacityScalarAnimation_1_to_1_1()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 1.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.125F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.25F, 1.0F, _holdThenStepEasingFunction);
			return result;
		}

		ScalarKeyFrameAnimation ScaleXScalarAnimation_2p25_to_2p25()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 2.25F, StepThenHoldEasingFunction());
			result.InsertKeyFrame(0.125F, 2.25F, HoldThenStepEasingFunction());
			result.InsertKeyFrame(0.237499997F, 1.62211001F, CubicBezierEasingFunction_0());
			result.InsertKeyFrame(0.375F, 2.25F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.487500012F, 1.62211001F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.5F, 1.62211001F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.625F, 2.26947999F, CubicBezierEasingFunction_1());
			result.InsertKeyFrame(0.737500012F, 2.25F, CubicBezierEasingFunction_2());
			result.InsertKeyFrame(0.75F, 1.62211001F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.875F, 2.26947999F, _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.987500012F, 2.25F, _cubicBezierEasingFunction_2);
			return result;
		}

		ScalarKeyFrameAnimation ScaleYScalarAnimation_2p25_to_2p25()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 2.25F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.125F, 2.25F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.237499997F, 2.25F, CubicBezierEasingFunction_3());
			result.InsertKeyFrame(0.375F, 2.25F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.487500012F, 2.25F, _cubicBezierEasingFunction_3);
			result.InsertKeyFrame(0.5F, 2.25F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.625F, 2.25F, _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.737500012F, 2.25F, _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.75F, 2.25F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.875F, 2.25F, _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.987500012F, 2.25F, _cubicBezierEasingFunction_2);
			return result;
		}

		ScalarKeyFrameAnimation t0ScalarAnimation_0_to_1()
		{
			var result = CreateScalarKeyFrameAnimation(0.62500006F, 0.0F, _stepThenHoldEasingFunction);
			result.SetReferenceParameter("_", _root);
			result.InsertKeyFrame(0.737499952F, 1.0F, _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.87500006F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.987499952F, 1.0F, _cubicBezierEasingFunction_2);
			return result;
		}

		ShapeVisual ShapeVisual_0()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			var shapes = result.Shapes;
			shapes.Add(ContainerShape());
			shapes.Add(SpriteShape_2());
			return result;
		}

		ShapeVisual ShapeVisual_1()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			var shapes = result.Shapes;
			shapes.Add(SpriteShape_3());
			shapes.Add(SpriteShape_4());
			shapes.Add(SpriteShape_5());
			return result;
		}

		StepEasingFunction HoldThenStepEasingFunction()
		{
			var result = _holdThenStepEasingFunction = _c.CreateStepEasingFunction();
			result.IsFinalStepSingleFrame = true;
			return result;
		}

		StepEasingFunction StepThenHoldEasingFunction()
		{
			var result = _stepThenHoldEasingFunction = _c.CreateStepEasingFunction();
			result.IsInitialStepSingleFrame = true;
			return result;
		}

		Vector2KeyFrameAnimation OffsetVector2Animation_0()
		{
			var result = CreateVector2KeyFrameAnimation(0.0F, new Vector2(24.0F, 24.0F), _stepThenHoldEasingFunction);
			result.SetReferenceParameter("_", _root);
			result.InsertKeyFrame(0.125F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.237499997F, new Vector2(24.9379997F, 24.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.375F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.487500012F, new Vector2(24.9379997F, 24.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.5F, new Vector2(24.9379997F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.625F, new Vector2(20.25F, 24.0F), _cubicBezierEasingFunction_1);
			result.InsertExpressionKeyFrame(0.737499952F, "Pow(1-_.t0,3)*Vector2(20.25,24)+(3*Square(1-_.t0)*_.t0*Vector2(20.094,24))+(3*(1-_.t0)*Square(_.t0)*Vector2(23.375,24))+(Pow(_.t0,3)*Vector2(24,24))", _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.737500012F, new Vector2(24.0F, 24.0F), _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.75F, new Vector2(24.9379997F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.875F, new Vector2(20.25F, 24.0F), _cubicBezierEasingFunction_1);
			result.InsertExpressionKeyFrame(0.987499952F, "Pow(1-_.t0,3)*Vector2(20.25,24)+(3*Square(1-_.t0)*_.t0*Vector2(20.094,24))+(3*(1-_.t0)*Square(_.t0)*Vector2(23.375,24))+(Pow(_.t0,3)*Vector2(24,24))", _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.987500012F, new Vector2(24.0F, 24.0F), _stepThenHoldEasingFunction);
			return result;
		}

		Vector2KeyFrameAnimation OffsetVector2Animation_1()
		{
			var result = CreateVector2KeyFrameAnimation(0.0F, new Vector2(24.0F, 24.0F), _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.125F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.237499997F, new Vector2(33.0F, 24.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.375F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.487500012F, new Vector2(33.0F, 24.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.5F, new Vector2(33.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.625F, new Vector2(19.9839993F, 24.0F), CubicBezierEasingFunction_4());
			result.InsertKeyFrame(0.737500012F, new Vector2(24.0F, 24.0F), _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.75F, new Vector2(33.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.875F, new Vector2(19.9839993F, 24.0F), _cubicBezierEasingFunction_4);
			result.InsertKeyFrame(0.987500012F, new Vector2(24.0F, 24.0F), _cubicBezierEasingFunction_2);
			return result;
		}
	}
}
