using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using global::Windows.Graphics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls.AnimatedVisuals;

/// <summary>
/// The animated ChevronUpDownSmall icon of WinUI. The composition tree is the Lottie-generated one of microsoft-ui-xaml
/// (MIT, the LottieGen output ported to C#): the same shapes, key frames and markers, built on the layer's
/// composition engine. The "Foreground" colour property (<see cref="IAnimatedVisualSource2.SetColorProperty"/>)
/// colours the icon. Expression key frames (the generator's smoothing between two Lottie segments) are evaluated
/// by the animation runtime against the progress-bound properties, like the other key frames.
/// </summary>
public sealed class AnimatedChevronUpDownSmallVisualSource : IAnimatedVisualSource, IAnimatedVisualSource2
{
	static readonly IReadOnlyDictionary<string, double> _markers = new Dictionary<string, double>
	{
		["NormalOnToNormalOff_Start"] = 0.0,
		["NormalOnToNormalOff_End"] = 0.111730769230769,
		["NormalOnToPointerOverOn_Start"] = 0.115576923076923,
		["NormalOnToPointerOverOn_End"] = 0.150192307692308,
		["NormalOnToPressedOn_Start"] = 0.154038461538462,
		["NormalOnToPressedOn_End"] = 0.188653846153846,
		["NormalOffToNormalOn_Start"] = 0.1925,
		["NormalOffToNormalOn_End"] = 0.304038461538462,
		["NormalOffToPointerOverOff_Start"] = 0.307884615384615,
		["NormalOffToPointerOverOff_End"] = 0.3425,
		["NormalOffToPressedOff_Start"] = 0.346346153846154,
		["NormalOffToPressedOff_End"] = 0.380961538461538,
		["PointerOverOnToPointerOverOff_Start"] = 0.384807692307692,
		["PointerOverOnToPointerOverOff_End"] = 0.419423076923077,
		["PointerOverOnToNormalOn_Start"] = 0.423269230769231,
		["PointerOverOnToNormalOn_End"] = 0.457884615384615,
		["PointerOverOnToPressedOn_Start"] = 0.461730769230769,
		["PointerOverOnToPressedOn_End"] = 0.496346153846154,
		["PointerOverOffToPointerOverOn_Start"] = 0.500192307692308,
		["PointerOverOffToPointerOverOn_End"] = 0.534807692307692,
		["PointerOverOffToNormalOff_Start"] = 0.538653846153846,
		["PointerOverOffToNormalOff_End"] = 0.573269230769231,
		["PointerOverOffToPressedOff_Start"] = 0.577115384615385,
		["PointerOverOffToPressedOff_End"] = 0.611730769230769,
		["PressedOnToPressedOff_Start"] = 0.615576923076923,
		["PressedOnToPressedOff_End"] = 0.650192307692308,
		["PressedOnToPointerOverOff_Start"] = 0.654038461538462,
		["PressedOnToPointerOverOff_End"] = 0.727115384615385,
		["PressedOnToNormalOff_Start"] = 0.730961538461539,
		["PressedOnToNormalOff_End"] = 0.804038461538462,
		["PressedOffToPressedOn_Start"] = 0.807884615384615,
		["PressedOffToPressedOn_End"] = 0.8425,
		["PressedOffToPointerOverOn_Start"] = 0.846346153846154,
		["PressedOffToPointerOverOn_End"] = 0.919423076923077,
		["PressedOffToNormalOn_Start"] = 0.923269230769231,
		["PressedOffToNormalOn_End"] = 0.996346153846154,
	};

	CompositionPropertySet? _themeProperties;
	Color _themeForeground = Color.FromArgb(255, 0, 0, 0);

	public AnimatedChevronUpDownSmallVisualSource()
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
		const long c_durationTicks = 43333333L;
		ContainerVisual _root = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_0 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_1 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_2 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_3 = null!;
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
			b.BeginFigure(-3.54299998F, -1.79299998F);
			b.AddLine(0.0199999996F, 1.70700002F);
			b.AddLine(3.48900008F, -1.71500003F);
			b.EndFigure(false);
			return b.Build();
		}

		CompositionColorBrush ThemeColor_Foreground()
		{
			var result = _c.CreateColorBrush();
			BindProperty(result, "Color", "ColorRGB(_theme.Foreground.W,_theme.Foreground.X,_theme.Foreground.Y,_theme.Foreground.Z)", "_theme", ThemeProperties);
			return result;
		}

		CompositionPathGeometry PathGeometry()
		{
			return _c.CreatePathGeometry(new CompositionPath(Geometry()));
		}

		CompositionSpriteShape SpriteShape()
		{
			var result = _c.CreateSpriteShape(PathGeometry());
			result.Scale = new Vector2(4.0F, 4.0F);
			result.StrokeBrush = ThemeColor_Foreground();
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			StartProgressBoundAnimation(result, "RotationAngleInDegrees", RotationAngleInDegreesScalarAnimation_180_to_180(), RootProgress());
			StartProgressBoundAnimation(result, "Offset", OffsetVector2Animation(), _rootProgress);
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

		CubicBezierEasingFunction CubicBezierEasingFunction_3()
		{
			return _cubicBezierEasingFunction_3 = _c.CreateCubicBezierEasingFunction(new Vector2(0.850000024F, 0.0F), new Vector2(0.449999988F, 1.0F));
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

		ScalarKeyFrameAnimation RotationAngleInDegreesScalarAnimation_180_to_180()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 180.0F, StepThenHoldEasingFunction());
			result.InsertKeyFrame(0.057692308F, 180.0F, HoldThenStepEasingFunction());
			result.InsertKeyFrame(0.0961538479F, 0.0F, CubicBezierEasingFunction_0());
			result.InsertKeyFrame(0.115384616F, 180.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.15384616F, 180.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.192307696F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.25F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.288461536F, 180.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.307692319F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.346153855F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.384615391F, 180.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.419230759F, 0.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.423076928F, 180.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.461538464F, 180.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.5F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.534615397F, 180.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.538461566F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.576923072F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.615384638F, 180.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.649999976F, 0.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.653846145F, 180.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.673076928F, 180.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.711538434F, 0.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.730769217F, 180.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.75F, 180.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.788461566F, 0.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.807692289F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.842307687F, 180.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.846153855F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.865384638F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.903846145F, 180.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.923076928F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.942307711F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.980769217F, 180.0F, _cubicBezierEasingFunction_0);
			return result;
		}

		ShapeVisual ShapeVisual_0()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape());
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
			var result = _c.CreateStepEasingFunction();
			result.IsInitialStepSingleFrame = true;
			return result;
		}

		Vector2KeyFrameAnimation OffsetVector2Animation()
		{
			var result = CreateVector2KeyFrameAnimation(0.0F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.0384615399F, new Vector2(24.0F, 26.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.057692308F, new Vector2(24.0F, 18.0F), CubicBezierEasingFunction_1());
			result.InsertKeyFrame(0.111538462F, new Vector2(24.1709995F, 23.9230003F), CubicBezierEasingFunction_2());
			result.InsertKeyFrame(0.115384616F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.15384616F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.188461542F, new Vector2(24.0F, 26.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.192307696F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.230769232F, new Vector2(24.0F, 22.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.25F, new Vector2(24.0F, 30.0F), CubicBezierEasingFunction_3());
			result.InsertKeyFrame(0.303846151F, new Vector2(24.0F, 24.0F), _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.346153855F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.380769223F, new Vector2(24.0F, 22.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.384615391F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.461538464F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.496153831F, new Vector2(24.0F, 26.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.5F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.576923072F, new Vector2(24.0F, 24.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.61153847F, new Vector2(24.0F, 22.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.615384638F, new Vector2(24.0F, 26.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.649999976F, new Vector2(24.0F, 22.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.653846145F, new Vector2(24.0F, 26.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.673076928F, new Vector2(24.0F, 18.0F), _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.726923048F, new Vector2(24.1709995F, 23.9230003F), _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.730769217F, new Vector2(24.0F, 26.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.75F, new Vector2(24.0F, 18.0F), _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.80384618F, new Vector2(24.1709995F, 23.9230003F), _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.807692289F, new Vector2(24.0F, 22.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.842307687F, new Vector2(24.0F, 26.0F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.846153855F, new Vector2(24.0F, 22.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.865384638F, new Vector2(24.0F, 30.0F), _cubicBezierEasingFunction_3);
			result.InsertKeyFrame(0.919230759F, new Vector2(24.0F, 24.0F), _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.923076928F, new Vector2(24.0F, 22.0F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.942307711F, new Vector2(24.0F, 30.0F), _cubicBezierEasingFunction_3);
			result.InsertKeyFrame(0.996153831F, new Vector2(24.0F, 24.0F), _cubicBezierEasingFunction_2);
			return result;
		}
	}
}
