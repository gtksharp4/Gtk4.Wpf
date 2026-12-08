using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using global::Windows.Graphics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls.AnimatedVisuals;

/// <summary>
/// The animated Accept (check mark) icon of WinUI. The composition tree is the Lottie-generated one of microsoft-ui-xaml
/// (MIT, the LottieGen output ported to C#): the same shapes, key frames and markers, built on the layer's
/// composition engine. The "Foreground" colour property (<see cref="IAnimatedVisualSource2.SetColorProperty"/>)
/// colours the check mark. The marker names are the state transitions of a check box (for example
/// "NormalOnToNormalOff_Start") plus the three indeterminate poses.
/// </summary>
public sealed class AnimatedAcceptVisualSource : IAnimatedVisualSource, IAnimatedVisualSource2
{
	static readonly IReadOnlyDictionary<string, double> _markers = new Dictionary<string, double>
	{
		["NormalOnToNormalOff_Start"] = 0.0,
		["NormalOnToNormalOff_End"] = 0.0253125,
		["NormalOnToPointerOverOn_Start"] = 0.0315625,
		["NormalOnToPointerOverOn_End"] = 0.0565625,
		["NormalOnToPressedOn_Start"] = 0.0628125,
		["NormalOnToPressedOn_End"] = 0.0878125,
		["NormalOffToNormalOn_Start"] = 0.0940625,
		["NormalOffToNormalOn_End"] = 0.2128125,
		["NormalOffToPointerOverOff_Start"] = 0.2190625,
		["NormalOffToPointerOverOff_End"] = 0.2440625,
		["NormalOffToPressedOff_Start"] = 0.2503125,
		["NormalOffToPressedOff_End"] = 0.2753125,
		["PointerOverOnToPointerOverOff_Start"] = 0.2815625,
		["PointerOverOnToPointerOverOff_End"] = 0.3065625,
		["PointerOverOnToNormalOn_Start"] = 0.3128125,
		["PointerOverOnToNormalOn_End"] = 0.3378125,
		["PointerOverOnToPressedOn_Start"] = 0.3440625,
		["PointerOverOnToPressedOn_End"] = 0.3690625,
		["PointerOverOffToPointerOverOn_Start"] = 0.3753125,
		["PointerOverOffToPointerOverOn_End"] = 0.4940625,
		["PointerOverOffToNormalOff_Start"] = 0.5003125,
		["PointerOverOffToNormalOff_End"] = 0.5253125,
		["PointerOverOffToPressedOff_Start"] = 0.5315625,
		["PointerOverOffToPressedOff_End"] = 0.5565625,
		["PressedOnToPressedOff_Start"] = 0.5628125,
		["PressedOnToPressedOff_End"] = 0.5878125,
		["PressedOnToPointerOverOff_Start"] = 0.5940625,
		["PressedOnToPointerOverOff_End"] = 0.6190625,
		["PressedOnToNormalOff_Start"] = 0.6253125,
		["PressedOnToNormalOff_End"] = 0.6503125,
		["PressedOffToPressedOn_Start"] = 0.6565625,
		["PressedOffToPressedOn_End"] = 0.7128125,
		["PressedOffToPointerOverOn_Start"] = 0.7190625,
		["PressedOffToPointerOverOn_End"] = 0.8378125,
		["PressedOffToNormalOn_Start"] = 0.8440625,
		["PressedOffToNormalOn_End"] = 0.9628125,
		["NormalIndeterminate"] = 0.9690625,
		["PointerOverIndeterminate"] = 0.9815625,
		["PressedIndeterminate"] = 0.9940625,
	};

	CompositionPropertySet? _themeProperties;
	Color _themeForeground = Color.FromArgb(255, 0, 0, 0);

	public AnimatedAcceptVisualSource()
	{
	}

	/// <summary>The progress marker names (for example "NormalOnToNormalOff_Start") and their progress values.</summary>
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
		const long c_durationTicks = 26666666L;
		CompositionColorBrush _themeColor_Foreground = null!;
		CompositionPath _path = null!;
		CompositionPathGeometry _pathGeometry_09 = null!;
		ContainerVisual _root = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_0 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_1 = null!;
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

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_00()
		{
			var result = CreateBooleanKeyFrameAnimation(0.96875F, true);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_01()
		{
			var result = CreateBooleanKeyFrameAnimation(0.84375F, true);
			result.InsertKeyFrame(0.96875F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_02()
		{
			var result = CreateBooleanKeyFrameAnimation(0.71875F, true);
			result.InsertKeyFrame(0.84375F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_03()
		{
			var result = CreateBooleanKeyFrameAnimation(0.65625F, true);
			result.InsertKeyFrame(0.71875F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_04()
		{
			var result = CreateBooleanKeyFrameAnimation(0.625F, true);
			result.InsertKeyFrame(0.65625F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_05()
		{
			var result = CreateBooleanKeyFrameAnimation(0.59375F, true);
			result.InsertKeyFrame(0.625F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_06()
		{
			var result = CreateBooleanKeyFrameAnimation(0.5625F, true);
			result.InsertKeyFrame(0.59375F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_07()
		{
			var result = CreateBooleanKeyFrameAnimation(0.53125F, true);
			result.InsertKeyFrame(0.5625F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_08()
		{
			var result = CreateBooleanKeyFrameAnimation(0.5F, true);
			result.InsertKeyFrame(0.53125F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_09()
		{
			var result = CreateBooleanKeyFrameAnimation(0.375F, true);
			result.InsertKeyFrame(0.5F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_10()
		{
			var result = CreateBooleanKeyFrameAnimation(0.34375F, true);
			result.InsertKeyFrame(0.375F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_11()
		{
			var result = CreateBooleanKeyFrameAnimation(0.3125F, true);
			result.InsertKeyFrame(0.34375F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_12()
		{
			var result = CreateBooleanKeyFrameAnimation(0.28125F, true);
			result.InsertKeyFrame(0.3125F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_13()
		{
			var result = CreateBooleanKeyFrameAnimation(0.25F, true);
			result.InsertKeyFrame(0.28125F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_14()
		{
			var result = CreateBooleanKeyFrameAnimation(0.21875F, true);
			result.InsertKeyFrame(0.25F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_15()
		{
			var result = CreateBooleanKeyFrameAnimation(0.09375F, true);
			result.InsertKeyFrame(0.21875F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_16()
		{
			var result = CreateBooleanKeyFrameAnimation(0.0625F, true);
			result.InsertKeyFrame(0.09375F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_17()
		{
			var result = CreateBooleanKeyFrameAnimation(0.03125F, true);
			result.InsertKeyFrame(0.0625F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_18()
		{
			var result = CreateBooleanKeyFrameAnimation(0.03125F, false);
			return result;
		}

			IGeometrySource2D Geometry_0()
			{
				var b = new PathBuilder();
				b.BeginFigure(-11.75F, -0.125F);
				b.AddLine(11.875F, -0.125F);
				b.EndFigure(false);
				return b.Build();
			}

			IGeometrySource2D Geometry_1()
			{
				var b = new PathBuilder();
				b.BeginFigure(-15.1719999F, 0.0160000008F);
				b.AddLine(-5.0F, 10.1879997F);
				b.AddLine(15.3369999F, -10.3369999F);
				b.EndFigure(false);
				return b.Build();
			}

			IGeometrySource2D Geometry_2()
			{
				var b = new PathBuilder();
				b.BeginFigure(-15.1719999F, 0.0160000008F);
				b.AddLine(-5.0F, 10.1879997F);
				b.AddLine(15.3369999F, -10.2810001F);
				b.EndFigure(false);
				return b.Build();
			}

		CompositionColorBrush ThemeColor_Foreground()
		{
			var result = _themeColor_Foreground = _c.CreateColorBrush();
			BindProperty(result, "Color", "ColorRGB(_theme.Foreground.W,_theme.Foreground.X,_theme.Foreground.Y,_theme.Foreground.Z)", "_theme", ThemeProperties);
			return result;
		}

		CompositionPath Path()
		{
			var result = _path = new CompositionPath(Geometry_1());
			return result;
		}

		CompositionPathGeometry PathGeometry_00()
		{
			return _c.CreatePathGeometry(new CompositionPath(Geometry_0()));
		}

		CompositionPathGeometry PathGeometry_01()
		{
			var result = _c.CreatePathGeometry(Path());
			StartProgressBoundAnimation(result, "TrimEnd", TrimEndScalarAnimation_0_to_1_0(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry_02()
		{
			var result = _c.CreatePathGeometry(_path);
			StartProgressBoundAnimation(result, "TrimEnd", TrimEndScalarAnimation_0_to_1_1(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry_03()
		{
			var result = _c.CreatePathGeometry(_path);
			StartProgressBoundAnimation(result, "TrimEnd", TrimEndScalarAnimation_0_to_1_2(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry_04()
		{
			var result = _c.CreatePathGeometry(_path);
			StartProgressBoundAnimation(result, "TrimStart", TrimStartScalarAnimation_0_to_1_0(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry_05()
		{
			var result = _c.CreatePathGeometry(_path);
			StartProgressBoundAnimation(result, "TrimStart", TrimStartScalarAnimation_0_to_1_1(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry_06()
		{
			var result = _c.CreatePathGeometry(_path);
			StartProgressBoundAnimation(result, "TrimStart", TrimStartScalarAnimation_0_to_1_2(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry_07()
		{
			var result = _c.CreatePathGeometry(_path);
			StartProgressBoundAnimation(result, "TrimEnd", TrimEndScalarAnimation_0_to_1_3(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry_08()
		{
			return _c.CreatePathGeometry(new CompositionPath(Geometry_2()));
		}

		CompositionPathGeometry PathGeometry_09()
		{
			return _pathGeometry_09 = _c.CreatePathGeometry(_path);
		}

		CompositionPathGeometry PathGeometry_10()
		{
			var result = _c.CreatePathGeometry(_path);
			StartProgressBoundAnimation(result, "TrimStart", TrimStartScalarAnimation_0_to_1_3(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry_11()
		{
			var result = _c.CreatePathGeometry(_path);
			StartProgressBoundAnimation(result, "TrimEnd", TrimEndScalarAnimation_0_to_1_4(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry_12()
		{
			var result = _c.CreatePathGeometry(_path);
			StartProgressBoundAnimation(result, "TrimStart", TrimStartScalarAnimation_0_to_1_4(), _rootProgress);
			return result;
		}

		CompositionSpriteShape SpriteShape_00()
		{
			var result = CreateSpriteShape(PathGeometry_00(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 24.0F));
			result.StrokeBrush = ThemeColor_Foreground();
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_01()
		{
			var result = CreateSpriteShape(PathGeometry_01(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_02()
		{
			var result = CreateSpriteShape(PathGeometry_02(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_03()
		{
			var result = CreateSpriteShape(PathGeometry_03(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_04()
		{
			var result = CreateSpriteShape(PathGeometry_04(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_05()
		{
			var result = CreateSpriteShape(PathGeometry_05(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_06()
		{
			var result = CreateSpriteShape(PathGeometry_06(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_07()
		{
			var result = CreateSpriteShape(PathGeometry_07(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_08()
		{
			var result = CreateSpriteShape(PathGeometry_08(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_09()
		{
			var result = CreateSpriteShape(PathGeometry_09(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_10()
		{
			var result = CreateSpriteShape(PathGeometry_10(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_11()
		{
			var result = CreateSpriteShape(PathGeometry_11(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_12()
		{
			var result = CreateSpriteShape(_pathGeometry_09, new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_13()
		{
			var result = CreateSpriteShape(_pathGeometry_09, new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		CompositionSpriteShape SpriteShape_14()
		{
			var result = CreateSpriteShape(PathGeometry_12(), new Matrix3x2(0.699999988F, 0.0F, 0.0F, 0.699999988F, 24.0F, 23.0F));
			result.StrokeBrush = _themeColor_Foreground;
			result.StrokeDashCap = CompositionStrokeCap.Round;
			result.StrokeStartCap = CompositionStrokeCap.Round;
			result.StrokeEndCap = CompositionStrokeCap.Round;
			result.StrokeLineJoin = CompositionStrokeLineJoin.Round;
			result.StrokeMiterLimit = 2.0F;
			result.StrokeThickness = 4.0F;
			return result;
		}

		ContainerVisual ContainerVisual_00()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_01());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_00(), RootProgress());
			return result;
		}

		ContainerVisual ContainerVisual_01()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = InsetClip_0();
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_00());
			return result;
		}

		ContainerVisual ContainerVisual_02()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_03());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_01(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_03()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_01());
			return result;
		}

		ContainerVisual ContainerVisual_04()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_05());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_02(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_05()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_02());
			return result;
		}

		ContainerVisual ContainerVisual_06()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_07());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_03(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_07()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_03());
			return result;
		}

		ContainerVisual ContainerVisual_08()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_09());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_04(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_09()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_04());
			return result;
		}

		ContainerVisual ContainerVisual_10()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_11());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_05(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_11()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_05());
			return result;
		}

		ContainerVisual ContainerVisual_12()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_13());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_06(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_13()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_06());
			return result;
		}

		ContainerVisual ContainerVisual_14()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_15());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_07(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_15()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_16());
			return result;
		}

		ContainerVisual ContainerVisual_16()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			return result;
		}

		ContainerVisual ContainerVisual_17()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_18());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_08(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_18()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_19());
			return result;
		}

		ContainerVisual ContainerVisual_19()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			return result;
		}

		ContainerVisual ContainerVisual_20()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_21());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_09(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_21()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_07());
			return result;
		}

		ContainerVisual ContainerVisual_22()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_23());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_10(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_23()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_08());
			return result;
		}

		ContainerVisual ContainerVisual_24()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_25());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_11(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_25()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_09());
			return result;
		}

		ContainerVisual ContainerVisual_26()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_27());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_12(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_27()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_10());
			return result;
		}

		ContainerVisual ContainerVisual_28()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_29());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_13(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_29()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_30());
			return result;
		}

		ContainerVisual ContainerVisual_30()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			return result;
		}

		ContainerVisual ContainerVisual_31()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_32());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_14(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_32()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_33());
			return result;
		}

		ContainerVisual ContainerVisual_33()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			return result;
		}

		ContainerVisual ContainerVisual_34()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_35());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_15(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_35()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_11());
			return result;
		}

		ContainerVisual ContainerVisual_36()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_37());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_16(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_37()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_12());
			return result;
		}

		ContainerVisual ContainerVisual_38()
		{
			var result = _c.CreateContainerVisual();
			result.IsVisible = false;
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_39());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_17(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_39()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_13());
			return result;
		}

		ContainerVisual ContainerVisual_40()
		{
			var result = _c.CreateContainerVisual();
			result.TransformMatrix = new Matrix4x4(1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 1.04999995F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 24.0F, 24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ContainerVisual_41());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_18(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_41()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, -24.0F, -24.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_14());
			return result;
		}

		ContainerVisual Root()
		{
			var result = _root = _c.CreateContainerVisual();
			var propertySet = result.Properties;
			propertySet.InsertScalar("Progress", 0.0F);
			var children = result.Children;
			children.InsertAtTop(ContainerVisual_00());
			children.InsertAtTop(ContainerVisual_02());
			children.InsertAtTop(ContainerVisual_04());
			children.InsertAtTop(ContainerVisual_06());
			children.InsertAtTop(ContainerVisual_08());
			children.InsertAtTop(ContainerVisual_10());
			children.InsertAtTop(ContainerVisual_12());
			children.InsertAtTop(ContainerVisual_14());
			children.InsertAtTop(ContainerVisual_17());
			children.InsertAtTop(ContainerVisual_20());
			children.InsertAtTop(ContainerVisual_22());
			children.InsertAtTop(ContainerVisual_24());
			children.InsertAtTop(ContainerVisual_26());
			children.InsertAtTop(ContainerVisual_28());
			children.InsertAtTop(ContainerVisual_31());
			children.InsertAtTop(ContainerVisual_34());
			children.InsertAtTop(ContainerVisual_36());
			children.InsertAtTop(ContainerVisual_38());
			children.InsertAtTop(ContainerVisual_40());
			return result;
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_0()
		{
			return _cubicBezierEasingFunction_0 = _c.CreateCubicBezierEasingFunction(new Vector2(0.550000012F, 0.0F), new Vector2(0.0F, 1.0F));
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_1()
		{
			return _cubicBezierEasingFunction_1 = _c.CreateCubicBezierEasingFunction(new Vector2(0.166999996F, 0.166999996F), new Vector2(0.833000004F, 0.833000004F));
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

		ScalarKeyFrameAnimation TrimEndScalarAnimation_0_to_1_0()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, StepThenHoldEasingFunction());
			result.InsertKeyFrame(0.84375F, 0.0F, HoldThenStepEasingFunction());
			result.InsertKeyFrame(0.962499976F, 1.0F, CubicBezierEasingFunction_0());
			return result;
		}

		ScalarKeyFrameAnimation TrimEndScalarAnimation_0_to_1_1()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.71875F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.837499976F, 1.0F, _cubicBezierEasingFunction_0);
			return result;
		}

		ScalarKeyFrameAnimation TrimEndScalarAnimation_0_to_1_2()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.65625F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.712499976F, 1.0F, _cubicBezierEasingFunction_0);
			return result;
		}

		ScalarKeyFrameAnimation TrimEndScalarAnimation_0_to_1_3()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.375F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.493750006F, 1.0F, _cubicBezierEasingFunction_0);
			return result;
		}

		ScalarKeyFrameAnimation TrimEndScalarAnimation_0_to_1_4()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.09375F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.212500006F, 1.0F, _cubicBezierEasingFunction_0);
			return result;
		}

		ScalarKeyFrameAnimation TrimStartScalarAnimation_0_to_1_0()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.625F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.649999976F, 1.0F, CubicBezierEasingFunction_1());
			return result;
		}

		ScalarKeyFrameAnimation TrimStartScalarAnimation_0_to_1_1()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.59375F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.618749976F, 1.0F, _cubicBezierEasingFunction_1);
			return result;
		}

		ScalarKeyFrameAnimation TrimStartScalarAnimation_0_to_1_2()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.5625F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.587499976F, 1.0F, _cubicBezierEasingFunction_1);
			return result;
		}

		ScalarKeyFrameAnimation TrimStartScalarAnimation_0_to_1_3()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.28125F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.306250006F, 1.0F, _cubicBezierEasingFunction_1);
			return result;
		}

		ScalarKeyFrameAnimation TrimStartScalarAnimation_0_to_1_4()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.0250000004F, 1.0F, _cubicBezierEasingFunction_1);
			return result;
		}

		ShapeVisual ShapeVisual_00()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_00());
			return result;
		}

		ShapeVisual ShapeVisual_01()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_01());
			return result;
		}

		ShapeVisual ShapeVisual_02()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_02());
			return result;
		}

		ShapeVisual ShapeVisual_03()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_03());
			return result;
		}

		ShapeVisual ShapeVisual_04()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_04());
			return result;
		}

		ShapeVisual ShapeVisual_05()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_05());
			return result;
		}

		ShapeVisual ShapeVisual_06()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_06());
			return result;
		}

		ShapeVisual ShapeVisual_07()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_07());
			return result;
		}

		ShapeVisual ShapeVisual_08()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_08());
			return result;
		}

		ShapeVisual ShapeVisual_09()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_09());
			return result;
		}

		ShapeVisual ShapeVisual_10()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_10());
			return result;
		}

		ShapeVisual ShapeVisual_11()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_11());
			return result;
		}

		ShapeVisual ShapeVisual_12()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_12());
			return result;
		}

		ShapeVisual ShapeVisual_13()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_13());
			return result;
		}

		ShapeVisual ShapeVisual_14()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_14());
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
	}
}
