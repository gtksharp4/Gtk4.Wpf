using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using global::Windows.Graphics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls.AnimatedVisuals;

/// <summary>
/// The animated GlobalNavigationButton icon of WinUI. The composition tree is the Lottie-generated one of microsoft-ui-xaml
/// (MIT, the LottieGen output ported to C#): the same shapes, key frames and markers, built on the layer's
/// composition engine. The "Foreground" colour property (<see cref="IAnimatedVisualSource2.SetColorProperty"/>)
/// colours the icon. Expression key frames (the generator's smoothing between two Lottie segments) are evaluated
/// by the animation runtime against the progress-bound properties, like the other key frames.
/// </summary>
public sealed class AnimatedGlobalNavigationButtonVisualSource : IAnimatedVisualSource, IAnimatedVisualSource2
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

	public AnimatedGlobalNavigationButtonVisualSource()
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
		CompositionPathGeometry _pathGeometry_00 = null!;
		CompositionPathGeometry _pathGeometry_01 = null!;
		CompositionPathGeometry _pathGeometry_02 = null!;
		CompositionPathGeometry _pathGeometry_03 = null!;
		CompositionPathGeometry _pathGeometry_04 = null!;
		CompositionPathGeometry _pathGeometry_05 = null!;
		ContainerVisual _root = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_0 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_1 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_2 = null!;
		CubicBezierEasingFunction _cubicBezierEasingFunction_3 = null!;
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

		IGeometrySource2D Geometry_00()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(7.5F, 0.5F);
			b.AddBezier(7.63500023F, 0.5F, 7.75299978F, 0.451000005F, 7.85200024F, 0.351999998F);
			b.AddBezier(7.95100021F, 0.252999991F, 8.0F, 0.135000005F, 8.0F, 0.0F);
			b.AddBezier(8.0F, -0.135000005F, 7.95100021F, -0.252999991F, 7.85200024F, -0.351999998F);
			b.AddBezier(7.75299978F, -0.451000005F, 7.63500023F, -0.5F, 7.5F, -0.5F);
			b.AddLine(7.5F, 0.5F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_01()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(7.5F, -0.486999989F);
			b.AddLine(7.5F, 0.513000011F);
			b.AddBezier(7.63500023F, 0.513000011F, 7.75299978F, 0.463F, 7.85200024F, 0.363999993F);
			b.AddBezier(7.95100021F, 0.264999986F, 8.0F, 0.148000002F, 8.0F, 0.0130000003F);
			b.AddBezier(8.0F, -0.122000001F, 7.95100021F, -0.239999995F, 7.85200024F, -0.338999987F);
			b.AddBezier(7.75299978F, -0.437999994F, 7.63500023F, -0.486999989F, 7.5F, -0.486999989F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_02()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(7.5F, -0.5F);
			b.AddLine(7.5F, 0.5F);
			b.AddBezier(7.63500023F, 0.5F, 7.75299978F, 0.451000005F, 7.85200024F, 0.351999998F);
			b.AddBezier(7.95100021F, 0.252999991F, 8.0F, 0.135000005F, 8.0F, 0.0F);
			b.AddBezier(8.0F, -0.135000005F, 7.95100021F, -0.252999991F, 7.85200024F, -0.351999998F);
			b.AddBezier(7.75299978F, -0.451000005F, 7.63500023F, -0.5F, 7.5F, -0.5F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_03()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(-7.5F, 0.5F);
			b.AddLine(-7.5F, -0.5F);
			b.AddBezier(-7.63500023F, -0.5F, -7.75299978F, -0.451000005F, -7.85200024F, -0.351999998F);
			b.AddBezier(-7.95100021F, -0.252999991F, -8.0F, -0.135000005F, -8.0F, 0.0F);
			b.AddBezier(-8.0F, 0.135000005F, -7.95100021F, 0.252999991F, -7.85200024F, 0.351999998F);
			b.AddBezier(-7.75299978F, 0.451000005F, -7.63500023F, 0.5F, -7.5F, 0.5F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_04()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(-7.5F, -0.486999989F);
			b.AddBezier(-7.63500023F, -0.486999989F, -7.75299978F, -0.437999994F, -7.85200024F, -0.338999987F);
			b.AddBezier(-7.95100021F, -0.239999995F, -8.0F, -0.122000001F, -8.0F, 0.0130000003F);
			b.AddBezier(-8.0F, 0.148000002F, -7.95100021F, 0.264999986F, -7.85200024F, 0.363999993F);
			b.AddBezier(-7.75299978F, 0.463F, -7.63500023F, 0.513000011F, -7.5F, 0.513000011F);
			b.AddLine(-7.5F, -0.486999989F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_05()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(-7.5F, -0.5F);
			b.AddBezier(-7.63500023F, -0.5F, -7.75299978F, -0.451000005F, -7.85200024F, -0.351999998F);
			b.AddBezier(-7.95100021F, -0.252999991F, -8.0F, -0.135000005F, -8.0F, 0.0F);
			b.AddBezier(-8.0F, 0.135000005F, -7.95100021F, 0.252999991F, -7.85200024F, 0.351999998F);
			b.AddBezier(-7.75299978F, 0.451000005F, -7.63500023F, 0.5F, -7.5F, 0.5F);
			b.AddLine(-7.5F, -0.5F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_06()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(-7.60599995F, 0.5F);
			b.AddLine(7.70100021F, 0.5F);
			b.AddLine(7.70100021F, -0.5F);
			b.AddLine(-7.60599995F, -0.5F);
			b.AddLine(-7.60599995F, 0.5F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_07()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(7.70100021F, -0.486999989F);
			b.AddLine(-7.60599995F, -0.486999989F);
			b.AddLine(-7.60599995F, 0.513000011F);
			b.AddLine(7.70100021F, 0.513000011F);
			b.AddLine(7.70100021F, -0.486999989F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_08()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(7.70100021F, -0.5F);
			b.AddLine(-7.60500002F, -0.5F);
			b.AddLine(-7.60500002F, 0.5F);
			b.AddLine(7.70100021F, 0.5F);
			b.AddLine(7.70100021F, -0.5F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_09()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(-7.5999999F, 0.5F);
			b.AddLine(7.6960001F, 0.5F);
			b.AddLine(7.6960001F, -0.5F);
			b.AddLine(-7.5999999F, -0.5F);
			b.AddLine(-7.5999999F, 0.5F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_10()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(7.6960001F, -0.486999989F);
			b.AddLine(-7.5999999F, -0.486999989F);
			b.AddLine(-7.5999999F, 0.513000011F);
			b.AddLine(7.6960001F, 0.513000011F);
			b.AddLine(7.6960001F, -0.486999989F);
			b.EndFigure(true);
			return b.Build();
		}

		IGeometrySource2D Geometry_11()
		{
			var b = new PathBuilder();
			b.SetFillMode(false);
			b.BeginFigure(7.6960001F, -0.5F);
			b.AddLine(-7.59899998F, -0.5F);
			b.AddLine(-7.59899998F, 0.5F);
			b.AddLine(7.6960001F, 0.5F);
			b.AddLine(7.6960001F, -0.5F);
			b.EndFigure(true);
			return b.Build();
		}

		CompositionColorBrush ThemeColor_Foreground()
		{
			var result = _themeColor_Foreground = _c.CreateColorBrush();
			BindProperty(result, "Color", "ColorRGB(_theme.Foreground.W,_theme.Foreground.X,_theme.Foreground.Y,_theme.Foreground.Z)", "_theme", ThemeProperties);
			return result;
		}

		CompositionContainerShape ContainerShape_0()
		{
			var result = _c.CreateContainerShape();
			result.CenterPoint = new Vector2(7.5F, -5.0F);
			result.Scale = new Vector2(3.0F, 3.0F);
			var shapes = result.Shapes;
			shapes.Add(SpriteShape_00());
			shapes.Add(SpriteShape_01());
			shapes.Add(SpriteShape_02());
			StartProgressBoundAnimation(result, "Offset", OffsetVector2Animation_0(), RootProgress());
			return result;
		}

		CompositionContainerShape ContainerShape_1()
		{
			var result = _c.CreateContainerShape();
			result.CenterPoint = new Vector2(-7.5F, -5.0F);
			result.Scale = new Vector2(3.0F, 3.0F);
			var shapes = result.Shapes;
			shapes.Add(SpriteShape_03());
			shapes.Add(SpriteShape_04());
			shapes.Add(SpriteShape_05());
			StartProgressBoundAnimation(result, "Offset", OffsetVector2Animation_1(), _rootProgress);
			return result;
		}

		CompositionContainerShape ContainerShape_2()
		{
			var result = _c.CreateContainerShape();
			result.CenterPoint = new Vector2(0.0480000004F, -5.0F);
			result.Offset = new Vector2(23.9559994F, 27.5F);
			var shapes = result.Shapes;
			shapes.Add(SpriteShape_06());
			shapes.Add(SpriteShape_07());
			shapes.Add(SpriteShape_08());
			StartProgressBoundAnimation(result, "Scale.X", ScaleXScalarAnimation_2p749_to_2p749(), _rootProgress);
			StartProgressBoundAnimation(result, "Scale.Y", ScaleYScalarAnimation_3_to_3(), _rootProgress);
			return result;
		}

		CompositionPathGeometry PathGeometry_00()
		{
			return _pathGeometry_00 = _c.CreatePathGeometry(new CompositionPath(Geometry_00()));
		}

		CompositionPathGeometry PathGeometry_01()
		{
			return _pathGeometry_01 = _c.CreatePathGeometry(new CompositionPath(Geometry_01()));
		}

		CompositionPathGeometry PathGeometry_02()
		{
			return _pathGeometry_02 = _c.CreatePathGeometry(new CompositionPath(Geometry_02()));
		}

		CompositionPathGeometry PathGeometry_03()
		{
			return _pathGeometry_03 = _c.CreatePathGeometry(new CompositionPath(Geometry_03()));
		}

		CompositionPathGeometry PathGeometry_04()
		{
			return _pathGeometry_04 = _c.CreatePathGeometry(new CompositionPath(Geometry_04()));
		}

		CompositionPathGeometry PathGeometry_05()
		{
			return _pathGeometry_05 = _c.CreatePathGeometry(new CompositionPath(Geometry_05()));
		}

		CompositionPathGeometry PathGeometry_06()
		{
			return _c.CreatePathGeometry(new CompositionPath(Geometry_06()));
		}

		CompositionPathGeometry PathGeometry_07()
		{
			return _c.CreatePathGeometry(new CompositionPath(Geometry_07()));
		}

		CompositionPathGeometry PathGeometry_08()
		{
			return _c.CreatePathGeometry(new CompositionPath(Geometry_08()));
		}

		CompositionPathGeometry PathGeometry_09()
		{
			return _c.CreatePathGeometry(new CompositionPath(Geometry_09()));
		}

		CompositionPathGeometry PathGeometry_10()
		{
			return _c.CreatePathGeometry(new CompositionPath(Geometry_10()));
		}

		CompositionPathGeometry PathGeometry_11()
		{
			return _c.CreatePathGeometry(new CompositionPath(Geometry_11()));
		}

		CompositionSpriteShape SpriteShape_00()
		{
			var geometry = PathGeometry_00();
			var result = CreateSpriteShape(geometry, new Matrix3x2(1.0F, 0.0F, 0.0F, 1.0F, 0.0F, -10.0F), ThemeColor_Foreground());
			return result;
		}

		CompositionSpriteShape SpriteShape_01()
		{
			var geometry = PathGeometry_01();
			var result = CreateSpriteShape(geometry, new Matrix3x2(1.0F, 0.0F, 0.0F, 1.0F, 0.0F, -5.01300001F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_02()
		{
			var result = _c.CreateSpriteShape(PathGeometry_02());
			result.FillBrush = _themeColor_Foreground;
			return result;
		}

		CompositionSpriteShape SpriteShape_03()
		{
			var geometry = PathGeometry_03();
			var result = CreateSpriteShape(geometry, new Matrix3x2(1.0F, 0.0F, 0.0F, 1.0F, 0.0F, -10.0F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_04()
		{
			var geometry = PathGeometry_04();
			var result = CreateSpriteShape(geometry, new Matrix3x2(1.0F, 0.0F, 0.0F, 1.0F, 0.0F, -5.01300001F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_05()
		{
			var result = _c.CreateSpriteShape(PathGeometry_05());
			result.FillBrush = _themeColor_Foreground;
			return result;
		}

		CompositionSpriteShape SpriteShape_06()
		{
			var geometry = PathGeometry_06();
			var result = CreateSpriteShape(geometry, new Matrix3x2(1.0F, 0.0F, 0.0F, 1.0F, 0.0F, -10.0F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_07()
		{
			var geometry = PathGeometry_07();
			var result = CreateSpriteShape(geometry, new Matrix3x2(1.0F, 0.0F, 0.0F, 1.0F, 0.0F, -5.01300001F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_08()
		{
			var result = _c.CreateSpriteShape(PathGeometry_08());
			result.FillBrush = _themeColor_Foreground;
			return result;
		}

		CompositionSpriteShape SpriteShape_09()
		{
			var geometry = _pathGeometry_00;
			var result = CreateSpriteShape(geometry, new Matrix3x2(3.0F, 0.0F, 0.0F, 3.0F, 22.5079994F, 7.5F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_10()
		{
			var geometry = _pathGeometry_01;
			var result = CreateSpriteShape(geometry, new Matrix3x2(3.0F, 0.0F, 0.0F, 3.0F, 22.5079994F, 22.4610004F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_11()
		{
			var geometry = _pathGeometry_02;
			var result = CreateSpriteShape(geometry, new Matrix3x2(3.0F, 0.0F, 0.0F, 3.0F, 22.5079994F, 37.5F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_12()
		{
			var geometry = _pathGeometry_03;
			var result = CreateSpriteShape(geometry, new Matrix3x2(3.0F, 0.0F, 0.0F, 3.0F, 25.5039997F, 7.5F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_13()
		{
			var geometry = _pathGeometry_04;
			var result = CreateSpriteShape(geometry, new Matrix3x2(3.0F, 0.0F, 0.0F, 3.0F, 25.5039997F, 22.4610004F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_14()
		{
			var geometry = _pathGeometry_05;
			var result = CreateSpriteShape(geometry, new Matrix3x2(3.0F, 0.0F, 0.0F, 3.0F, 25.5039997F, 37.5F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_15()
		{
			var geometry = PathGeometry_09();
			var result = CreateSpriteShape(geometry, new Matrix3x2(2.74900007F, 0.0F, 0.0F, 3.0F, 23.8720474F, 7.5F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_16()
		{
			var geometry = PathGeometry_10();
			var result = CreateSpriteShape(geometry, new Matrix3x2(2.74900007F, 0.0F, 0.0F, 3.0F, 23.8720474F, 22.4610004F), _themeColor_Foreground);
			return result;
		}

		CompositionSpriteShape SpriteShape_17()
		{
			var geometry = PathGeometry_11();
			var result = CreateSpriteShape(geometry, new Matrix3x2(2.74900007F, 0.0F, 0.0F, 3.0F, 23.8720474F, 37.5F), _themeColor_Foreground);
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
			var children = result.Children;
			children.InsertAtTop(ContainerVisual_0());
			children.InsertAtTop(ContainerVisual_1());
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
			return _cubicBezierEasingFunction_3 = _c.CreateCubicBezierEasingFunction(new Vector2(0.166999996F, 0.0F), new Vector2(0.0F, 1.0F));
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

		ScalarKeyFrameAnimation ScaleXScalarAnimation_2p749_to_2p749()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 2.74900007F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.125F, 2.74900007F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.237499997F, 1.43256998F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.375F, 2.74900007F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.487500012F, 1.43256998F, _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.5F, 1.43256998F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.600000024F, 2.88000011F, _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.737500012F, 2.74850011F, _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.75F, 1.43256998F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.850000024F, 2.88000011F, _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.987500012F, 2.74850011F, _cubicBezierEasingFunction_2);
			return result;
		}

		ScalarKeyFrameAnimation ScaleYScalarAnimation_3_to_3()
		{
			var result = CreateScalarKeyFrameAnimation(0.0F, 3.0F, _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.125F, 3.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.237499997F, 3.0F, CubicBezierEasingFunction_3());
			result.InsertKeyFrame(0.375F, 3.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.487500012F, 3.0F, _cubicBezierEasingFunction_3);
			result.InsertKeyFrame(0.5F, 3.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.600000024F, 2.98140001F, _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.737500012F, 3.0F, _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.75F, 3.0F, _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.850000024F, 2.98140001F, _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.987500012F, 3.0F, _cubicBezierEasingFunction_2);
			return result;
		}

		ShapeVisual ShapeVisual_0()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			var shapes = result.Shapes;
			shapes.Add(ContainerShape_0());
			shapes.Add(ContainerShape_1());
			shapes.Add(ContainerShape_2());
			return result;
		}

		ShapeVisual ShapeVisual_1()
		{
			var result = _c.CreateShapeVisual();
			result.Size = new Vector2(48.0F, 48.0F);
			var shapes = result.Shapes;
			shapes.Add(SpriteShape_09());
			shapes.Add(SpriteShape_10());
			shapes.Add(SpriteShape_11());
			shapes.Add(SpriteShape_12());
			shapes.Add(SpriteShape_13());
			shapes.Add(SpriteShape_14());
			shapes.Add(SpriteShape_15());
			shapes.Add(SpriteShape_16());
			shapes.Add(SpriteShape_17());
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
			var result = CreateVector2KeyFrameAnimation(0.0F, new Vector2(37.5079994F, 27.5F), StepThenHoldEasingFunction());
			result.InsertKeyFrame(0.125F, new Vector2(37.5079994F, 27.5F), HoldThenStepEasingFunction());
			result.InsertKeyFrame(0.237499997F, new Vector2(27.5079994F, 27.5F), CubicBezierEasingFunction_0());
			result.InsertKeyFrame(0.375F, new Vector2(37.5079994F, 27.5F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.487500012F, new Vector2(27.5079994F, 27.5F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.5F, new Vector2(27.5079994F, 27.5F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.600000024F, new Vector2(38.5040016F, 27.5F), CubicBezierEasingFunction_1());
			result.InsertKeyFrame(0.737500012F, new Vector2(37.5079994F, 27.5F), CubicBezierEasingFunction_2());
			result.InsertKeyFrame(0.75F, new Vector2(27.5079994F, 27.5F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.850000024F, new Vector2(38.5040016F, 27.5F), _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.987500012F, new Vector2(37.5079994F, 27.5F), _cubicBezierEasingFunction_2);
			return result;
		}

		Vector2KeyFrameAnimation OffsetVector2Animation_1()
		{
			var result = CreateVector2KeyFrameAnimation(0.0F, new Vector2(10.5039997F, 27.5F), _stepThenHoldEasingFunction);
			result.InsertKeyFrame(0.125F, new Vector2(10.5039997F, 27.5F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.237499997F, new Vector2(20.5079994F, 27.5F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.375F, new Vector2(10.5039997F, 27.5F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.487500012F, new Vector2(20.5079994F, 27.5F), _cubicBezierEasingFunction_0);
			result.InsertKeyFrame(0.5F, new Vector2(20.5079994F, 27.5F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.600000024F, new Vector2(9.50800037F, 27.5F), _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.737500012F, new Vector2(10.5039997F, 27.5F), _cubicBezierEasingFunction_2);
			result.InsertKeyFrame(0.75F, new Vector2(20.5079994F, 27.5F), _holdThenStepEasingFunction);
			result.InsertKeyFrame(0.850000024F, new Vector2(9.50800037F, 27.5F), _cubicBezierEasingFunction_1);
			result.InsertKeyFrame(0.987500012F, new Vector2(10.5039997F, 27.5F), _cubicBezierEasingFunction_2);
			return result;
		}
	}
}
