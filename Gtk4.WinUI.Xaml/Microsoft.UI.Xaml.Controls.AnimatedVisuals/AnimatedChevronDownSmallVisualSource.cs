using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using global::Windows.Graphics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls.AnimatedVisuals;

/// <summary>
/// The animated ChevronDownSmall icon of WinUI. The composition tree is the Lottie-generated one of microsoft-ui-xaml
/// (MIT, the LottieGen output ported to C#): the same shapes, key frames and markers, built on the layer's
/// composition engine. The "Foreground" colour property (<see cref="IAnimatedVisualSource2.SetColorProperty"/>)
/// colours the icon. Expression key frames (the generator's smoothing between two Lottie segments) are evaluated
/// by the animation runtime against the progress-bound properties, like the other key frames.
/// </summary>
public sealed class AnimatedChevronDownSmallVisualSource : IAnimatedVisualSource, IAnimatedVisualSource2
{
	static readonly IReadOnlyDictionary<string, double> _markers = new Dictionary<string, double>
	{
		["NormalToPointerOver_Start"] = 0.0,
		["NormalToPointerOver_End"] = 0.0,
		["NormalToPressed_Start"] = 0.0,
		["NormalToPressed_End"] = 0.312068965517241,
		["PointerOverToNormal_Start"] = 0.0,
		["PointerOverToNormal_End"] = 0.0,
		["PointerOverToPressed_Start"] = 0.0,
		["PointerOverToPressed_End"] = 0.312068965517241,
		["PressedToNormal_Start"] = 0.346551724137931,
		["PressedToNormal_End"] = 0.967241379310345,
		["PressedToPointerOver_Start"] = 0.346551724137931,
		["PressedToPointerOver_End"] = 0.967241379310345,
	};

	CompositionPropertySet? _themeProperties;
	Color _themeForeground = Color.FromArgb(255, 0, 0, 0);

	public AnimatedChevronDownSmallVisualSource()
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
		const long c_durationTicks = 4833333L;
		CompositionColorBrush _themeColor_Foreground = null!;
		CompositionPathGeometry _pathGeometry = null!;
		ContainerVisual _root = null!;
		ExpressionAnimation _rootProgress = null!;
		InsetClip _insetClip_0 = null!;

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
			var result = CreateBooleanKeyFrameAnimation(0.344827592F, true);
			return result;
		}

		BooleanKeyFrameAnimation IsVisibleBooleanAnimation_1()
		{
			var result = CreateBooleanKeyFrameAnimation(0.344827592F, false);
			return result;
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
			var result = _themeColor_Foreground = _c.CreateColorBrush();
			BindProperty(result, "Color", "ColorRGB(_theme.Foreground.W,_theme.Foreground.X,_theme.Foreground.Y,_theme.Foreground.Z)", "_theme", ThemeProperties);
			return result;
		}

		CompositionPathGeometry PathGeometry()
		{
			return _pathGeometry = _c.CreatePathGeometry(new CompositionPath(Geometry()));
		}

		CompositionSpriteShape SpriteShape_0()
		{
			var result = _c.CreateSpriteShape(PathGeometry());
			result.Scale = new Vector2(4.0F, 4.0F);
			result.FillBrush = ThemeColor_Foreground();
			StartProgressBoundAnimation(result, "Offset", OffsetVector2Animation_0(), RootProgress());
			return result;
		}

		CompositionSpriteShape SpriteShape_1()
		{
			var result = _c.CreateSpriteShape(_pathGeometry);
			result.Scale = new Vector2(4.0F, 4.0F);
			result.FillBrush = _themeColor_Foreground;
			StartProgressBoundAnimation(result, "Offset", OffsetVector2Animation_1(), _rootProgress);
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
			result.Size = new Vector2(48.0F, 48.0F);
			result.TransformMatrix = new Matrix4x4(1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 0.0F, 1.0F);
			result.Children.InsertAtTop(ShapeVisual_1());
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

		StepEasingFunction HoldThenStepEasingFunction()
		{
			var result = _c.CreateStepEasingFunction();
			result.IsFinalStepSingleFrame = true;
			return result;
		}

		Vector2KeyFrameAnimation OffsetVector2Animation_0()
		{
			var result = CreateVector2KeyFrameAnimation(0.0F, new Vector2(24.0F, 24.0F), HoldThenStepEasingFunction());
			result.InsertKeyFrame(0.344827592F, new Vector2(24.0F, 31.5F), _c.CreateCubicBezierEasingFunction(new Vector2(0.166999996F, 0.166999996F), new Vector2(0.0F, 1.0F)));
			result.InsertKeyFrame(0.517241359F, new Vector2(24.0F, 21.0F), _c.CreateCubicBezierEasingFunction(new Vector2(0.550000012F, 0.0F), new Vector2(0.75F, 1.0F)));
			result.InsertKeyFrame(1.0F, new Vector2(24.0F, 24.0F), _c.CreateCubicBezierEasingFunction(new Vector2(0.349999994F, 0.0F), new Vector2(0.0F, 1.0F)));
			return result;
		}

		Vector2KeyFrameAnimation OffsetVector2Animation_1()
		{
			var result = CreateVector2KeyFrameAnimation(0.0F, new Vector2(24.0F, 24.0F), _c.CreateCubicBezierEasingFunction(new Vector2(0.166999996F, 0.166999996F), new Vector2(0.833000004F, 0.833000004F)));
			result.InsertKeyFrame(0.310344815F, new Vector2(24.0F, 31.5F), _c.CreateCubicBezierEasingFunction(new Vector2(0.166999996F, 0.166999996F), new Vector2(0.649999976F, 1.0F)));
			return result;
		}
	}
}
