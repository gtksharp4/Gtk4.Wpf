using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using global::Windows.Graphics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls.AnimatedVisuals;

/// <summary>
/// The animated ChevronRightDownSmall icon of WinUI. The composition tree is the Lottie-generated one of microsoft-ui-xaml
/// (MIT, the LottieGen output ported to C#): the same shapes, key frames and markers, built on the layer's
/// composition engine. The "Foreground" colour property (<see cref="IAnimatedVisualSource2.SetColorProperty"/>)
/// colours the icon. Expression key frames (the generator's smoothing between two Lottie segments) are evaluated
/// by the animation runtime against the progress-bound properties, like the other key frames.
/// </summary>
public sealed class AnimatedChevronRightDownSmallVisualSource : IAnimatedVisualSource, IAnimatedVisualSource2
{
	static readonly IReadOnlyDictionary<string, double> _markers = new Dictionary<string, double>
	{
		["NormalOnToNormalOff_Start"] = 0.0,
		["NormalOnToNormalOff_End"] = 0.0411363636363636,
		["NormalOnToPointerOverOn_Start"] = 0.0456818181818182,
		["NormalOnToPointerOverOn_End"] = 0.0865909090909091,
		["NormalOnToPressedOn_Start"] = 0.0911363636363636,
		["NormalOnToPressedOn_End"] = 0.132045454545455,
		["NormalOffToNormalOn_Start"] = 0.136590909090909,
		["NormalOffToNormalOn_End"] = 0.268409090909091,
		["NormalOffToPointerOverOff_Start"] = 0.272954545454545,
		["NormalOffToPointerOverOff_End"] = 0.313863636363636,
		["NormalOffToPressedOff_Start"] = 0.318409090909091,
		["NormalOffToPressedOff_End"] = 0.359318181818182,
		["PointerOverOnToPointerOverOff_Start"] = 0.363863636363636,
		["PointerOverOnToPointerOverOff_End"] = 0.404772727272727,
		["PointerOverOnToNormalOn_Start"] = 0.409318181818182,
		["PointerOverOnToNormalOn_End"] = 0.450227272727273,
		["PointerOverOnToPressedOn_Start"] = 0.454772727272727,
		["PointerOverOnToPressedOn_End"] = 0.495681818181818,
		["PointerOverOffToPointerOverOn_Start"] = 0.500227272727273,
		["PointerOverOffToPointerOverOn_End"] = 0.541136363636364,
		["PointerOverOffToNormalOff_Start"] = 0.545681818181818,
		["PointerOverOffToNormalOff_End"] = 0.586590909090909,
		["PointerOverOffToPressedOff_Start"] = 0.591136363636364,
		["PointerOverOffToPressedOff_End"] = 0.632045454545455,
		["PressedOnToPressedOff_Start"] = 0.636590909090909,
		["PressedOnToPressedOff_End"] = 0.6775,
		["PressedOnToPointerOverOff_Start"] = 0.682045454545455,
		["PressedOnToPointerOverOff_End"] = 0.722954545454546,
		["PressedOnToNormalOff_Start"] = 0.7275,
		["PressedOnToNormalOff_End"] = 0.768409090909091,
		["PressedOffToPressedOn_Start"] = 0.772954545454546,
		["PressedOffToPressedOn_End"] = 0.813863636363636,
		["PressedOffToPointerOverOn_Start"] = 0.818409090909091,
		["PressedOffToPointerOverOn_End"] = 0.904772727272727,
		["PressedOffToNormalOn_Start"] = 0.909318181818182,
		["PressedOffToNormalOn_End"] = 0.995681818181818,
	};

	CompositionPropertySet? _themeProperties;
	Color _themeForeground = Color.FromArgb(255, 0, 0, 0);

	public AnimatedChevronRightDownSmallVisualSource()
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
		const long c_durationTicks = 36666666L;
		ContainerVisual _root = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_0 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_1 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_2 = null!;
		ExpressionAnimation _rootProgress = null!;
		StepEasingFunction _holdThenStepEasingFunction = null!;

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
			b.BeginFigure(-3.85400009F, -2.10400009F);
			b.AddBezier(-3.65899992F, -2.29900002F, -3.34100008F, -2.29900002F, -3.14599991F, -2.10400009F);
			b.AddLine(0.0F, 1.04299998F);
			b.AddLine(3.14599991F, -2.10400009F);
			b.AddBezier(3.34100008F, -2.29900002F, 3.65899992F, -2.29900002F, 3.85400009F, -2.10400009F);
			b.AddBezier(4.04899979F, -1.90900004F, 4.04899979F, -1.59099996F, 3.85400009F, -1.39600003F);
			b.AddLine(0.354000002F, 2.10400009F);
			b.AddBezier(0.158999994F, 2.29900002F, -0.158999994F, 2.29900002F, -0.354000002F, 2.10400009F);
			b.AddLine(-3.85400009F, -1.39600003F);
			b.AddBezier(-4.04899979F, -1.59099996F, -4.04899979F, -1.90900004F, -3.85400009F, -2.10400009F);
			b.EndFigure(true);
			return b.Build();
		}

		CompositionColorBrush ThemeColor_Foreground()
		{
			var result = _c.CreateColorBrush();
			BindProperty(result, "Color", "ColorRGB(_theme.Foreground.W,_theme.Foreground.X,_theme.Foreground.Y,_theme.Foreground.Z)", "_theme", ThemeProperties);
			return result;
		}

		CompositionContainerShape ContainerShape()
		{
			var result = _c.CreateContainerShape();
			result.Scale = new Vector2(4.0F, 4.0F);
			result.Shapes.Add(SpriteShape());
			StartProgressBoundAnimation(result, "RotationAngleInDegrees", RotationAngleInDegreesScalarAnimation_90_to_90(), RootProgress());
			StartProgressBoundAnimation(result, "Offset", OffsetVector2Animation(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry()
		{
			return _c.CreatePathGeometry(new CompositionPath(Geometry()));
		}

		CompositionSpriteShape SpriteShape()
		{
			var geometry = PathGeometry();
			var result = CreateSpriteShape(geometry, new Matrix3x2(0.0F, -1.0F, 1.0F, 0.0F, 0.0F, 0.0F), ThemeColor_Foreground());
			return result;
		}

		ContainerVisual ContainerVisual_0()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = InsetClip_0();
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_0());
			return result;
		}

		ContainerVisual Root()
		{
			var result = _root = _c.CreateContainerVisual();
			var propertySet = result.Properties;
			propertySet.InsertScalar("Progress", 0.0F);
			result.Children.InsertAtTop(ContainerVisual_0());
			return result;
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_0()
		{
			return _cubicBezierEasingFunction_0 = _c.CreateCubicBezierEasingFunction(new Vector2(0.166999996F, 0.166999996F), new Vector2(0.0F, 1.0F));
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_1()
		{
			return _cubicBezierEasingFunction_1 = _c.CreateCubicBezierEasingFunction(new Vector2(0.850000024F, 0.0F), new Vector2(0.75F, 1.0F));
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_2()
		{
			return _cubicBezierEasingFunction_2 = _c.CreateCubicBezierEasingFunction(new Vector2(0.349999994F, 0.0F), new Vector2(0.0F, 1.0F));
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

		ScalarKeyFrameAnimation RotationAngleInDegreesScalarAnimation_90_to_90()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 90.0F, HoldThenStepEasingFunction());
			result.InsertKeyFrame(0.0409090891F, 0.0F, CubicBezierEasingFunction_0());
			result.InsertKeyFrame(0.0454545468F, 90.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.0909090936F, 90.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.131818175F, 0.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.13636364F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.181818187F, 90.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.272727281F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.318181813F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.359090894F, 90.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.363636374F, 90.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.404545456F, 0.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.409090906F, 90.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.454545468F, 90.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.49545455F, 0.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.5F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.540909111F, 90.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.545454562F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.590909064F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.631818175F, 90.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.636363626F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.677272737F, 90.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.681818187F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.727272749F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.772727251F, 90.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.813636363F, 0.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.818181813F, 90.0F, _holdThenStepEasingFunction);
			return result;
		}

		ShapeVisual ShapeVisual_0()
		{
			var result = _c.CreateShapeVisual();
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

		Vector2KeyFrameAnimation OffsetVector2Animation()
		{
			var result = CreateVector2KeyFrameAnimation(0.0F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.0454545468F, new Vector2(24.1709995F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.13636364F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.181818187F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.204545453F, new Vector2(24.0F, 30.0F), CubicBezierEasingFunction_1());
			result.InsertKeyFrame(0.268181831F, new Vector2(24.0F, 24.0F), CubicBezierEasingFunction_2());
			result.InsertKeyFrame(0.272727281F, new Vector2(24.1709995F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.318181813F, new Vector2(24.1709995F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.363636374F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.409090906F, new Vector2(24.1709995F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.454545468F, new Vector2(24.1709995F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.5F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.545454562F, new Vector2(24.1709995F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.590909064F, new Vector2(24.1709995F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.636363626F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.818181813F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.840909064F, new Vector2(24.0F, 30.0F), _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.904545426F, new Vector2(24.0F, 24.0F), _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.909090936F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.931818187F, new Vector2(24.0F, 30.0F), _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.99545455F, new Vector2(24.0F, 24.0F), _cubicBezierEasingFunction_2);
			return result;
		}
	}
}
