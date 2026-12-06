using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using global::Windows.Graphics;
using SysMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Controls.AnimatedVisuals;

/// <summary>
/// What the Lottie-generated animated visuals of WinUI (AnimatedBackVisualSource and the others) share: the helpers
/// the generator emits at the top of each visual class, ported from the C++/WinRT output in microsoft-ui-xaml.
/// </summary>
abstract class LottieVisualBase
{
	readonly ExpressionAnimation _reusableExpressionAnimation;
	readonly CompositionPropertySet _themeProperties;
	readonly List<CompositionObject> _animated = new List<CompositionObject>();

	protected LottieVisualBase(Compositor compositor, CompositionPropertySet themeProperties, long durationTicks)
	{
		_c = compositor;
		_themeProperties = themeProperties;
		DurationTicks = durationTicks;
		_reusableExpressionAnimation = compositor.CreateExpressionAnimation();
	}

	protected Compositor _c { get; }

	protected long DurationTicks { get; }

	protected void StartProgressBoundAnimation(CompositionObject target, string animatedPropertyName,
		CompositionAnimation animation, ExpressionAnimation controllerProgressExpression)
	{
		target.StartAnimation(animatedPropertyName, animation);
		var controller = target.TryGetAnimationController(animatedPropertyName);
		controller.Pause();
		controller.StartAnimation("Progress", controllerProgressExpression);
		_animated.Add(target);
		_animated.Add(controller);
	}

	protected void BindProperty(CompositionObject target, string animatedPropertyName, string expression,
		string referenceParameterName, CompositionObject referencedObject)
	{
		_reusableExpressionAnimation.ClearAllParameters();
		_reusableExpressionAnimation.Expression = expression;
		_reusableExpressionAnimation.SetReferenceParameter(referenceParameterName, referencedObject);
		target.StartAnimation(animatedPropertyName, _reusableExpressionAnimation);
		_animated.Add(target);
	}

	protected CompositionPropertySet ThemeProperties => _themeProperties;

	/// <summary>Stops every animation the visual started: they are held by the clock until their target is disposed.</summary>
	protected void DisposeAnimatedObjects()
	{
		foreach (var item in _animated)
			item.Dispose();
		_animated.Clear();
	}

	protected BooleanKeyFrameAnimation CreateBooleanKeyFrameAnimation(float initialProgress, bool initialValue)
	{
		var result = _c.CreateBooleanKeyFrameAnimation();
		result.Duration = new TimeSpan(DurationTicks);
		result.InsertKeyFrame(initialProgress, initialValue);
		return result;
	}

	protected ScalarKeyFrameAnimation CreateScalarKeyFrameAnimation(float initialProgress, float initialValue,
		CompositionEasingFunction initialEasingFunction)
	{
		var result = _c.CreateScalarKeyFrameAnimation();
		result.Duration = new TimeSpan(DurationTicks);
		result.InsertKeyFrame(initialProgress, initialValue, initialEasingFunction);
		return result;
	}

	protected Vector2KeyFrameAnimation CreateVector2KeyFrameAnimation(float initialProgress, Vector2 initialValue,
		CompositionEasingFunction initialEasingFunction)
	{
		var result = _c.CreateVector2KeyFrameAnimation();
		result.Duration = new TimeSpan(DurationTicks);
		result.InsertKeyFrame(initialProgress, initialValue, initialEasingFunction);
		return result;
	}

	protected CompositionSpriteShape CreateSpriteShape(CompositionGeometry geometry, Matrix3x2 transformMatrix,
		CompositionBrush fillBrush)
	{
		var result = _c.CreateSpriteShape(geometry);
		result.TransformMatrix = transformMatrix;
		result.FillBrush = fillBrush;
		return result;
	}

	protected CompositionSpriteShape CreateSpriteShape(CompositionGeometry geometry, Matrix3x2 transformMatrix)
	{
		var result = _c.CreateSpriteShape(geometry);
		result.TransformMatrix = transformMatrix;
		return result;
	}

	/// <summary>The geometry a generated visual builds: the sink calls of the generator, on the engine's geometry.</summary>
	protected sealed class PathBuilder
	{
		readonly SysMedia.PathGeometry _geometry = new SysMedia.PathGeometry();
		SysMedia.PathFigure? _figure;

		public void SetFillMode(bool evenOdd) =>
			_geometry.FillRule = evenOdd ? global::System.Windows.Shapes.FillRule.EvenOdd
				: global::System.Windows.Shapes.FillRule.Nonzero;

		public void BeginFigure(float x, float y)
		{
			_figure = new SysMedia.PathFigure { StartPoint = new global::System.Windows.Point(x, y), IsFilled = true };
		}

		public void AddLine(float x, float y) =>
			_figure!.Segments.Add(new SysMedia.LineSegment(new global::System.Windows.Point(x, y), true));

		public void AddBezier(float x1, float y1, float x2, float y2, float x3, float y3) =>
			_figure!.Segments.Add(new SysMedia.BezierSegment(new global::System.Windows.Point(x1, y1),
				new global::System.Windows.Point(x2, y2), new global::System.Windows.Point(x3, y3), true));

		public void EndFigure(bool closed)
		{
			_figure!.IsClosed = closed;
			_geometry.Figures.Add(_figure);
			_figure = null;
		}

		/// <summary>Adds the figures of another built geometry (a geometry group of the generator).</summary>
		public void AddGeometry(IGeometrySource2D source)
		{
			foreach (var figure in ((PeerGeometrySource)source).Geometry is SysMedia.PathGeometry path
				? path.Figures : new SysMedia.PathFigureCollection())
				_geometry.Figures.Add(figure);
		}

		public IGeometrySource2D Build()
		{
			_geometry.Freeze();
			return new PeerGeometrySource(_geometry);
		}
	}
}
