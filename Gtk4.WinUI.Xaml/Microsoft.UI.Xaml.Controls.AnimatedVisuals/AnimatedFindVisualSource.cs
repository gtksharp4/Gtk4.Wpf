using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using global::Windows.Graphics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls.AnimatedVisuals;

/// <summary>
/// The animated Find icon of WinUI. The composition tree is the Lottie-generated one of microsoft-ui-xaml
/// (MIT, the LottieGen output ported to C#): the same shapes, key frames and markers, built on the layer's
/// composition engine. The "Foreground" colour property (<see cref="IAnimatedVisualSource2.SetColorProperty"/>)
/// colours the icon. Expression key frames (the generator's smoothing between two Lottie segments) are evaluated
/// by the animation runtime against the progress-bound properties, like the other key frames.
/// </summary>
public sealed class AnimatedFindVisualSource : IAnimatedVisualSource, IAnimatedVisualSource2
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

	public AnimatedFindVisualSource()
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
		ContainerVisual _root = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_0 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_1 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_2 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_3 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_4 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_5 = null!;
		ExpressionAnimation _rootProgress = null!;
		ScalarKeyFrameAnimation _scalarAnimation_1_to_1 = null!;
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

		IGeometrySource2D Geometry()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(12.9329996F, 278.140015F);
			b.AddLine(9.42300034F, 281.64801F);
			b.AddBezier(9.25599957F, 281.815002F, 9.25599957F, 282.087006F, 9.42300034F, 282.253998F);
			b.AddBezier(9.57199955F, 282.403015F, 9.80300045F, 282.419006F, 9.97000027F, 282.303009F);
			b.AddLine(10.0290003F, 282.253998F);
			b.AddLine(13.5340004F, 278.748993F);
			b.AddBezier(13.5340004F, 278.748993F, 13.3599997F, 278.609985F, 13.1879997F, 278.432007F);
			b.AddBezier(13.0159998F, 278.253998F, 12.9329996F, 278.140015F, 12.9329996F, 278.140015F);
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
			result.CenterPoint = new Vector2(3.81299996F, -3.93799996F);
			result.Offset = new Vector2(24.0F, 24.0F);
			result.Shapes.Add(SpriteShape_1());
			StartProgressBoundAnimation(result, "Scale.X", ScalarAnimation_1_to_1(), _rootProgress);
			StartProgressBoundAnimation(result, "Scale.Y", _scalarAnimation_1_to_1, _rootProgress);
			return result;
		}

		CompositionEllipseGeometry Ellipse_14p188()
		{
			var result = _c.CreateEllipseGeometry();
			result.Radius = new Vector2(14.1875F, 14.1875F);
			return result;
		}

		CompositionPathGeometry PathGeometry()
		{
			return _c.CreatePathGeometry(new CompositionPath(Geometry()));
		}

		CompositionSpriteShape SpriteShape_0()
		{
			var result = _c.CreateSpriteShape(PathGeometry());
			result.CenterPoint = new Vector2(13.566F, 278.109985F);
			result.Scale = new Vector2(3.0F, 3.0F);
			result.FillBrush = ThemeColor_Foreground();
			StartProgressBoundAnimation(result, "Offset", OffsetVector2Animation(), RootProgress());
			return result;
		}

		CompositionSpriteShape SpriteShape_1()
		{
			var result = CreateSpriteShape(Ellipse_14p188(), new Matrix3x2(0.922860026F, 0.0F, 0.0F, 0.922860026F, 3.81200004F, -3.93799996F));
			result.StrokeBrush = _themeColor_Foreground;
			StartProgressBoundAnimation(result, "StrokeThickness", StrokeThicknessScalarAnimation_2p5_to_2p5(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_0()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = InsetClip_0();
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F);
			var children = result.Children;
			children.InsertAtTop(ShapeVisual_0());
			children.InsertAtTop(ShapeVisual_1());
			return result;
		}

		ContainerVisual Root()
		{
			var result = _root = _c.CreateContainerVisual();
			var propertySet = result.Properties;
			propertySet.InsertScalar("Progress", 0.0F);
			propertySet.InsertScalar("t0", 0.0F);
			propertySet.InsertScalar("t1", 0.0F);
			propertySet.InsertScalar("t2", 0.0F);
			result.Children.InsertAtTop(ContainerVisual_0());
			StartProgressBoundAnimation(propertySet, "t0", t0ScalarAnimation_0_to_1(), _rootProgress);
			StartProgressBoundAnimation(propertySet, "t1", t1ScalarAnimation_0_to_1(), _rootProgress);
			StartProgressBoundAnimation(propertySet, "t2", t2ScalarAnimation_0_to_1(), _rootProgress);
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
			return _cubicBezierEasingFunction_3 = _c.CreateCubicBezierEasingFunction(new Vector2(0.166999996F, 0.166999996F), new Vector2(0.449999988F, 1.0F));
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_4()
		{
			return _cubicBezierEasingFunction_4 = _c.CreateCubicBezierEasingFunction(new Vector2(0.449999988F, 0.0F), new Vector2(0.75F, 1.0F));
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_5()
		{
			return _cubicBezierEasingFunction_5 = _c.CreateCubicBezierEasingFunction(new Vector2(0.75F, 0.0F), new Vector2(0.75F, 1.0F));
		}

		ExpressionAnimation RootProgress()
		{
			var result = _rootProgress = _c.CreateExpressionAnimation("_.Progress");
			result.SetReferenceParameter("_", _root);
			return result;
		}

		InsetClip InsetClip_0()
		{
			var result = _c.CreateInsetClip();
			return result;
		}

		ScalarKeyFrameAnimation ScalarAnimation_1_to_1()
		{
			var result = _scalarAnimation_1_to_1 = CreateScalarKeyFrameAnimation(0.0F, 1.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.125F, 1.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.237499997F, 0.800000012F, CubicBezierEasingFunction_3());
			result.InsertKeyFrame(0.25F, 1.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.375F, 1.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.487500012F, 0.800000012F, _cubicBezierEasingFunction_3);
			result.InsertKeyFrame(0.5F, 0.800000012F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.5625F, 1.20000005F, CubicBezierEasingFunction_4());
			result.InsertKeyFrame(0.737500012F, 1.0F, _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.75F, 0.800000012F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.8125F, 1.20000005F, _cubicBezierEasingFunction_4);
			result.InsertKeyFrame(0.987500012F, 1.0F, _cubicBezierEasingFunction_2);
			return result;
		}

		ScalarKeyFrameAnimation StrokeThicknessScalarAnimation_2p5_to_2p5()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 2.5F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.125F, 2.5F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.237499997F, 3.0F, CubicBezierEasingFunction_0());
			result.InsertKeyFrame(0.25F, 2.5F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.375F, 2.5F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.487500012F, 3.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.5F, 3.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.5625F, 2.20000005F, CubicBezierEasingFunction_1());
			result.InsertKeyFrame(0.737500012F, 2.5F, CubicBezierEasingFunction_2());
			result.InsertKeyFrame(0.75F, 3.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.8125F, 2.20000005F, _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.987500012F, 2.5F, _cubicBezierEasingFunction_2);
			return result;
		}

		ScalarKeyFrameAnimation t0ScalarAnimation_0_to_1()
		{
			var result = CreateScalarKeyFrameAnimation(0.125000015F, 0.0F, _stepThenHoldEasingFunction);
			result.SetReferenceParameter("_", _root);
			result.InsertKeyFrame(0.237499982F, 1.0F, _cubicBezierEasingFunction_3);
			result.InsertKeyFrame(0.37500003F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.487499982F, 1.0F, _cubicBezierEasingFunction_3);
			return result;
		}

		ScalarKeyFrameAnimation t1ScalarAnimation_0_to_1()
		{
			var result = CreateScalarKeyFrameAnimation(0.50000006F, 0.0F, _stepThenHoldEasingFunction);
			result.SetReferenceParameter("_", _root);
			result.InsertKeyFrame(0.56249994F, 1.0F, CubicBezierEasingFunction_5());
			result.InsertKeyFrame(0.5625F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.737499952F, 1.0F, _cubicBezierEasingFunction_2);
			return result;
		}

		ScalarKeyFrameAnimation t2ScalarAnimation_0_to_1()
		{
			var result = CreateScalarKeyFrameAnimation(0.75000006F, 0.0F, _stepThenHoldEasingFunction);
			result.SetReferenceParameter("_", _root);
			result.InsertKeyFrame(0.81249994F, 1.0F, _cubicBezierEasingFunction_5);
			result.InsertKeyFrame(0.8125F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.987499952F, 1.0F, _cubicBezierEasingFunction_2);
			return result;
		}

		ShapeVisual ShapeVisual_0()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_0());
			return result;
		}

		ShapeVisual ShapeVisual_1()
		{
			var result = _c.CreateShapeVisual();
			result.Opacity = 0.970000029F;
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(ContainerShape());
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

		Vector2KeyFrameAnimation OffsetVector2Animation()
		{
			var result = CreateVector2KeyFrameAnimation(0.0F, new Vector2(5.64699984F, -249.322998F), HoldThenStepEasingFunction());
			result.SetReferenceParameter("_", _root);
			result.InsertKeyFrame(0.125F, new Vector2(5.64699984F, -249.322998F), _holdThenStepEasingFunction);
			result.InsertExpressionKeyFrame(0.237499982F, "Pow(1-_.t0,3)*Vector2(5.647,-249.323)+(3*Square(1-_.t0)*_.t0*Vector2(5.939,-249.615))+(3*(1-_.t0)*Square(_.t0)*Vector2(7.105,-250.781))+(Pow(_.t0,3)*Vector2(7.397,-251.073))", StepThenHoldEasingFunction());
			result.InsertKeyFrame(0.237499997F, new Vector2(7.39699984F, -251.072998F), _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.25F, new Vector2(5.64699984F, -249.322998F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.375F, new Vector2(5.64699984F, -249.322998F), _holdThenStepEasingFunction);
			result.InsertExpressionKeyFrame(0.487499982F, "Pow(1-_.t0,3)*Vector2(5.647,-249.323)+(3*Square(1-_.t0)*_.t0*Vector2(5.939,-249.615))+(3*(1-_.t0)*Square(_.t0)*Vector2(7.105,-250.781))+(Pow(_.t0,3)*Vector2(7.397,-251.073))", _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.487500012F, new Vector2(7.39699984F, -251.072998F), _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.5F, new Vector2(7.39699984F, -251.072998F), _holdThenStepEasingFunction);
			result.InsertExpressionKeyFrame(0.56249994F, "Pow(1-_.t1,3)*Vector2(7.397,-251.073)+(3*Square(1-_.t1)*_.t1*Vector2(6.767,-250.443))+(3*(1-_.t1)*Square(_.t1)*Vector2(3.616,-247.292))+(Pow(_.t1,3)*Vector2(3.616,-247.292))", _stepThenHoldEasingFunction);
			result.InsertExpressionKeyFrame(0.737499952F, "Pow(1-_.t1,3)*Vector2(3.616,-247.292)+(3*Square(1-_.t1)*_.t1*Vector2(3.616,-247.292))+(3*(1-_.t1)*Square(_.t1)*Vector2(5.308,-248.984))+(Pow(_.t1,3)*Vector2(5.647,-249.323))", _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.737500012F, new Vector2(5.64699984F, -249.322998F), _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.75F, new Vector2(7.39699984F, -251.072998F), _holdThenStepEasingFunction);
			result.InsertExpressionKeyFrame(0.81249994F, "Pow(1-_.t2,3)*Vector2(7.397,-251.073)+(3*Square(1-_.t2)*_.t2*Vector2(6.767,-250.443))+(3*(1-_.t2)*Square(_.t2)*Vector2(3.616,-247.292))+(Pow(_.t2,3)*Vector2(3.616,-247.292))", _stepThenHoldEasingFunction);
			result.InsertExpressionKeyFrame(0.987499952F, "Pow(1-_.t2,3)*Vector2(3.616,-247.292)+(3*Square(1-_.t2)*_.t2*Vector2(3.616,-247.292))+(3*(1-_.t2)*Square(_.t2)*Vector2(5.308,-248.984))+(Pow(_.t2,3)*Vector2(5.647,-249.323))", _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.987500012F, new Vector2(5.64699984F, -249.322998F), _stepThenHoldEasingFunction);
			return result;
		}
	}
}
