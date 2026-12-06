using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using global::Windows.Graphics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls.AnimatedVisuals;

/// <summary>
/// The animated Settings icon of WinUI. The composition tree is the Lottie-generated one of microsoft-ui-xaml
/// (MIT, the LottieGen output ported to C#): the same shapes, key frames and markers, built on the layer's
/// composition engine. The "Foreground" colour property (<see cref="IAnimatedVisualSource2.SetColorProperty"/>)
/// colours the icon. Expression key frames (the generator's smoothing between two Lottie segments) are evaluated
/// by the animation runtime against the progress-bound properties, like the other key frames.
/// </summary>
public sealed class AnimatedSettingsVisualSource : IAnimatedVisualSource, IAnimatedVisualSource2
{
	static readonly IReadOnlyDictionary<string, double> _markers = new Dictionary<string, double>
	{
		["NormalToPointerOver_Start"] = 0.0,
		["NormalToPointerOver_End"] = 0.0754166666666667,
		["NormalToPressed_Start"] = 0.08375,
		["NormalToPressed_End"] = 0.15875,
		["PointerOverToNormal_Start"] = 0.167083333333333,
		["PointerOverToNormal_End"] = 0.242083333333333,
		["PointerOverToPressed_Start"] = 0.250416666666667,
		["PointerOverToPressed_End"] = 0.325416666666667,
		["PressedToNormal_Start"] = 0.33375,
		["PressedToNormal_End"] = 0.65875,
		["PressedToPointerOver_Start"] = 0.667083333333333,
		["PressedToPointerOver_End"] = 0.992083333333333,
	};

	CompositionPropertySet? _themeProperties;
	Color _themeForeground = Color.FromArgb(255, 0, 0, 0);

	public AnimatedSettingsVisualSource()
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
		const long c_durationTicks = 20000000L;
		CompositionColorBrush _themeColor_Foreground = null!;
		CompositionPathGeometry _pathGeometry = null!;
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

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_0()
		{
			var result = CreateBooleanKeyFrameAnimation(0.666666687F, true);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_1()
		{
			var result = CreateBooleanKeyFrameAnimation(0.333333343F, true);
			result.InsertKeyFrame(0.666666687F, false);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_2()
		{
			var result = CreateBooleanKeyFrameAnimation(0.333333343F, false);
			return result;
		}

		IGeometrySource2D Geometry_0()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.AddGeometry(Geometry_1());
			b.AddGeometry(Geometry_2());
			b.AddGeometry(Geometry_3());
			b.AddGeometry(Geometry_4());
			return b.Build();
		}

		IGeometrySource2D Geometry_1()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(48.8800011F, 30.9810009F);
			b.AddBezier(49.1990013F, 29.9960003F, 49.7229996F, 29.0919991F, 50.4160004F, 28.3250008F);
			b.AddBezier(50.5330009F, 28.1949997F, 50.7169991F, 28.1490002F, 50.8810005F, 28.2080002F);
			b.AddLine(52.5359993F, 28.7989998F);
			b.AddBezier(52.9850006F, 28.9589996F, 53.4790001F, 28.7259998F, 53.6389999F, 28.2770004F);
			b.AddBezier(53.6549988F, 28.2329998F, 53.6669998F, 28.1879997F, 53.6749992F, 28.1420002F);
			b.AddLine(53.9900017F, 26.4109993F);
			b.AddBezier(54.0209999F, 26.2390003F, 54.1539993F, 26.1019993F, 54.3250008F, 26.066F);
			b.AddBezier(54.8260002F, 25.9589996F, 55.3390007F, 25.9060001F, 55.8590012F, 25.9060001F);
			b.AddBezier(56.3790016F, 25.9060001F, 56.8919983F, 25.9599991F, 57.3919983F, 26.066F);
			b.AddBezier(57.5629997F, 26.1019993F, 57.6949997F, 26.2390003F, 57.7260017F, 26.4109993F);
			b.AddLine(58.0419998F, 28.1420002F);
			b.AddBezier(58.1279984F, 28.6110001F, 58.5769997F, 28.9209995F, 59.0460014F, 28.8360004F);
			b.AddBezier(59.0919991F, 28.8279991F, 59.137001F, 28.8150005F, 59.1809998F, 28.7989998F);
			b.AddLine(60.8359985F, 28.2080002F);
			b.AddBezier(61.0F, 28.1490002F, 61.1850014F, 28.1949997F, 61.3019981F, 28.3250008F);
			b.AddBezier(61.9949989F, 29.0919991F, 62.519001F, 29.9960003F, 62.8380013F, 30.9810009F);
			b.AddBezier(62.8919983F, 31.1469994F, 62.8390007F, 31.3299999F, 62.7060013F, 31.4430008F);
			b.AddLine(61.3650017F, 32.5810013F);
			b.AddBezier(61.0019989F, 32.8889999F, 60.9580002F, 33.4350014F, 61.2659988F, 33.7980003F);
			b.AddBezier(61.2960014F, 33.8339996F, 61.3289986F, 33.8670006F, 61.3650017F, 33.8969994F);
			b.AddLine(62.7060013F, 35.0359993F);
			b.AddBezier(62.8390007F, 35.1489983F, 62.8919983F, 35.3310013F, 62.8380013F, 35.4970016F);
			b.AddBezier(62.519001F, 36.4819984F, 61.9949989F, 37.387001F, 61.3019981F, 38.1539993F);
			b.AddBezier(61.1850014F, 38.2840004F, 61.0F, 38.3300018F, 60.8359985F, 38.2709999F);
			b.AddLine(59.1809998F, 37.6790009F);
			b.AddBezier(58.7319984F, 37.519001F, 58.2389984F, 37.7519989F, 58.0789986F, 38.2010002F);
			b.AddBezier(58.0629997F, 38.2449989F, 58.0499992F, 38.2910004F, 58.0419998F, 38.3370018F);
			b.AddLine(57.7260017F, 40.0680008F);
			b.AddBezier(57.6949997F, 40.2400017F, 57.5629997F, 40.3759995F, 57.3919983F, 40.4119987F);
			b.AddBezier(56.8919983F, 40.5180016F, 56.3790016F, 40.5730019F, 55.8590012F, 40.5730019F);
			b.AddBezier(55.3390007F, 40.5730019F, 54.8260002F, 40.519001F, 54.3250008F, 40.4119987F);
			b.AddBezier(54.1539993F, 40.3759995F, 54.0209999F, 40.2389984F, 53.9900017F, 40.0670013F);
			b.AddLine(53.6749992F, 38.3370018F);
			b.AddBezier(53.5900002F, 37.868F, 53.1409988F, 37.5569992F, 52.6720009F, 37.6430016F);
			b.AddBezier(52.6259995F, 37.651001F, 52.5800018F, 37.6629982F, 52.5359993F, 37.6790009F);
			b.AddLine(50.8810005F, 38.2709999F);
			b.AddBezier(50.7169991F, 38.3300018F, 50.5330009F, 38.2840004F, 50.4160004F, 38.1539993F);
			b.AddBezier(49.7229996F, 37.387001F, 49.1990013F, 36.4819984F, 48.8800011F, 35.4970016F);
			b.AddBezier(48.8260002F, 35.3310013F, 48.8779984F, 35.1489983F, 49.0110016F, 35.0359993F);
			b.AddLine(50.3520012F, 33.8969994F);
			b.AddBezier(50.7150002F, 33.5890007F, 50.7599983F, 33.0439987F, 50.4519997F, 32.6809998F);
			b.AddBezier(50.4220009F, 32.6450005F, 50.3880005F, 32.6110001F, 50.3520012F, 32.5810013F);
			b.AddLine(49.0110016F, 31.4430008F);
			b.AddBezier(48.8779984F, 31.3299999F, 48.8260002F, 31.1469994F, 48.8800011F, 30.9810009F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_2()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(49.7949982F, 30.9759998F);
			b.AddLine(50.9109993F, 31.9239998F);
			b.AddBezier(50.9819984F, 31.9850006F, 51.0480003F, 32.0509987F, 51.1090012F, 32.1220016F);
			b.AddBezier(51.7260017F, 32.8479996F, 51.637001F, 33.9370003F, 50.9109993F, 34.5540009F);
			b.AddLine(49.7949982F, 35.5019989F);
			b.AddBezier(50.0470009F, 36.1769981F, 50.4099998F, 36.8040009F, 50.8689995F, 37.3590012F);
			b.AddLine(52.2459984F, 36.8670006F);
			b.AddBezier(52.3339996F, 36.8349991F, 52.4249992F, 36.8110008F, 52.5169983F, 36.7939987F);
			b.AddBezier(53.4550018F, 36.6230011F, 54.3530006F, 37.2439995F, 54.5239983F, 38.1819992F);
			b.AddLine(54.7859993F, 39.6209984F);
			b.AddBezier(55.1380005F, 39.6800003F, 55.4970016F, 39.7099991F, 55.8590012F, 39.7099991F);
			b.AddBezier(56.2210007F, 39.7099991F, 56.5789986F, 39.6800003F, 56.9309998F, 39.6209984F);
			b.AddLine(57.1940002F, 38.1819992F);
			b.AddBezier(57.2109985F, 38.0900002F, 57.2340012F, 37.9990005F, 57.2659988F, 37.9109993F);
			b.AddBezier(57.5870018F, 37.0139999F, 58.5740013F, 36.5460014F, 59.4720001F, 36.8670006F);
			b.AddLine(60.848999F, 37.3590012F);
			b.AddBezier(61.3069992F, 36.8040009F, 61.6710014F, 36.1769981F, 61.9230003F, 35.5019989F);
			b.AddLine(60.8069992F, 34.5540009F);
			b.AddBezier(60.7360001F, 34.493F, 60.6689987F, 34.4269981F, 60.6080017F, 34.355999F);
			b.AddBezier(59.9910011F, 33.6300011F, 60.0810013F, 32.5410004F, 60.8069992F, 31.9239998F);
			b.AddLine(61.9230003F, 30.9759998F);
			b.AddBezier(61.6710014F, 30.3010006F, 61.3069992F, 29.6739998F, 60.848999F, 29.1189995F);
			b.AddLine(59.4720001F, 29.6119995F);
			b.AddBezier(59.3839989F, 29.6439991F, 59.2929993F, 29.6669998F, 59.2010002F, 29.684F);
			b.AddBezier(58.2639999F, 29.8549995F, 57.3650017F, 29.2339993F, 57.1940002F, 28.2970009F);
			b.AddLine(56.9309998F, 26.8570004F);
			b.AddBezier(56.5789986F, 26.7980003F, 56.2210007F, 26.7679996F, 55.8590012F, 26.7679996F);
			b.AddBezier(55.4970016F, 26.7679996F, 55.1380005F, 26.7980003F, 54.7859993F, 26.8570004F);
			b.AddLine(54.5239983F, 28.2959995F);
			b.AddBezier(54.507F, 28.3880005F, 54.4830017F, 28.4799995F, 54.4510002F, 28.5680008F);
			b.AddBezier(54.1300011F, 29.4650002F, 53.1430016F, 29.9330006F, 52.2459984F, 29.6119995F);
			b.AddLine(50.8689995F, 29.1189995F);
			b.AddBezier(50.4099998F, 29.6739998F, 50.0470009F, 30.3010006F, 49.7949982F, 30.9759998F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_3()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(53.7019997F, 33.2389984F);
			b.AddBezier(53.7019997F, 32.0480003F, 54.6679993F, 31.0820007F, 55.8590012F, 31.0820007F);
			b.AddBezier(57.0499992F, 31.0820007F, 58.0159988F, 32.0480003F, 58.0159988F, 33.2389984F);
			b.AddBezier(58.0159988F, 34.4300003F, 57.0499992F, 35.3959999F, 55.8590012F, 35.3959999F);
			b.AddBezier(54.6679993F, 35.3959999F, 53.7019997F, 34.4300003F, 53.7019997F, 33.2389984F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_4()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(54.5649986F, 33.2389984F);
			b.AddBezier(54.5649986F, 33.9539986F, 55.144001F, 34.5330009F, 55.8590012F, 34.5330009F);
			b.AddBezier(56.5740013F, 34.5330009F, 57.1529999F, 33.9539986F, 57.1529999F, 33.2389984F);
			b.AddBezier(57.1529999F, 32.5239983F, 56.5740013F, 31.9449997F, 55.8590012F, 31.9449997F);
			b.AddBezier(55.144001F, 31.9449997F, 54.5649986F, 32.5239983F, 54.5649986F, 33.2389984F);
			b.EndFigure(true);
			return b.Build();
		}

		CompositionColorBrush ThemeColor_Foreground()
		{
			var result = _themeColor_Foreground = _c.CreateColorBrush();
			BindProperty(result, "Color", "ColorRGB(_theme.Foreground.W,_theme.Foreground.X,_theme.Foreground.Y,_theme.Foreground.Z)", "_theme", ThemeProperties);
			return result;
		}

		CompositionPathGeometry PathGeometry()
		{
			return _pathGeometry = _c.CreatePathGeometry(new CompositionPath(Geometry_0()));
		}

		CompositionSpriteShape SpriteShape_0()
		{
			var result = _c.CreateSpriteShape(PathGeometry());
			result.CenterPoint = new Vector2(55.8590012F, 33.2389984F);
			result.Offset = new Vector2(-31.8590012F, -9.23899841F);
			result.Scale = new Vector2(3.0F, 3.0F);
			result.FillBrush = ThemeColor_Foreground();
			StartProgressBoundAnimation(result, "RotationAngleInDegrees", RotationAngleInDegreesScalarAnimation_0_to_360_0(), RootProgress());
			return result;
		}

		CompositionSpriteShape SpriteShape_1()
		{
			var result = _c.CreateSpriteShape(_pathGeometry);
			result.CenterPoint = new Vector2(55.8590012F, 33.2389984F);
			result.Offset = new Vector2(-31.8590012F, -9.23899841F);
			result.Scale = new Vector2(3.0F, 3.0F);
			result.FillBrush = _themeColor_Foreground;
			StartProgressBoundAnimation(result, "RotationAngleInDegrees", RotationAngleInDegreesScalarAnimation_0_to_360_1(), _rootProgress);
			return result;
		}

		CompositionSpriteShape SpriteShape_2()
		{
			var result = _c.CreateSpriteShape(_pathGeometry);
			result.CenterPoint = new Vector2(55.8590012F, 33.2389984F);
			result.Offset = new Vector2(-31.8590012F, -9.23899841F);
			result.Scale = new Vector2(3.0F, 3.0F);
			result.FillBrush = _themeColor_Foreground;
			StartProgressBoundAnimation(result, "RotationAngleInDegrees", RotationAngleInDegreesScalarAnimation_0_to_m20(), _rootProgress);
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
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_0(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_1()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.IsVisible = false;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_1());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_1(), _rootProgress);
			return result;
		}

		ContainerVisual ContainerVisual_2()
		{
			var result = _c.CreateContainerVisual();
			result.Clip = _insetClip_0;
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_2());
			StartProgressBoundAnimation(result, "IsVisible", IsVisibleBooleanAnimation_2(), _rootProgress);
			return result;
		}

		ContainerVisual Root()
		{
			var result = _root = _c.CreateContainerVisual();
			var propertySet = result.Properties;
			propertySet.InsertScalar("Progress", 0.0F);
			var children = result.Children;
			children.InsertAtTop(ContainerVisual_0());
			children.InsertAtTop(ContainerVisual_1());
			children.InsertAtTop(ContainerVisual_2());
			return result;
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_0()
		{
			return _cubicBezierEasingFunction_0 = _c.CreateCubicBezierEasingFunction(new Vector2(0.166999996F, 0.166999996F), new Vector2(1.0F, 1.0F));
		}

		CubicBezierEasingFunction CubicBezierEasingFunction_1()
		{
			return _cubicBezierEasingFunction_1 = _c.CreateCubicBezierEasingFunction(new Vector2(0.0F, 0.0F), new Vector2(0.0F, 1.0F));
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

		ScalarKeyFrameAnimation RotationAngleInDegreesScalarAnimation_0_to_360_0()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, StepThenHoldEasingFunction());
			result.InsertKeyFrame(0.583333313F, 0.0F, HoldThenStepEasingFunction());
			result.InsertKeyFrame(0.666666687F, -20.0F, CubicBezierEasingFunction_0());
			result.InsertKeyFrame(0.991666675F, 360.0F, CubicBezierEasingFunction_1());
			return result;
		}

		ScalarKeyFrameAnimation RotationAngleInDegreesScalarAnimation_0_to_360_1()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.25F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.333333343F, -20.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.658333361F, 360.0F, _cubicBezierEasingFunction_1);
			return result;
		}

		ScalarKeyFrameAnimation RotationAngleInDegreesScalarAnimation_0_to_m20()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.0833333358F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.158333331F, -20.0F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.166666672F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.25F, 0.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.324999988F, -20.0F, _cubicBezierEasingFunction_0);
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
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_1());
			return result;
		}

		ShapeVisual ShapeVisual_2()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			result.Shapes.Add(SpriteShape_2());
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
