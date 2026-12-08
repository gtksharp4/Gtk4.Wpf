using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Dispatching;
using global::Windows.Foundation;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>
/// The factory of the Composition objects. The visuals it creates are drawn by the GTK engine once one is hosted on
/// an element (<c>ElementCompositionPreview.SetElementChildVisual</c>); animations run on the layer's animation clock.
/// </summary>
public sealed partial class Compositor : IDisposable
{
	readonly List<CompositionScopedBatch> _openBatches = new List<CompositionScopedBatch>();

	public Compositor()
	{
	}

	public string Comment { get; set; } = string.Empty;

	public DispatcherQueue DispatcherQueue => DispatcherQueue.GetForCurrentThread()!;

	/// <summary>The widest global playback rate (the metadata gives no number): <c>float.MaxValue</c>; nothing is clamped.</summary>
	public static float MaxGlobalPlaybackRate => float.MaxValue;

	/// <summary>The lowest global playback rate (the metadata gives no number): <c>-float.MaxValue</c>; nothing is clamped.</summary>
	public static float MinGlobalPlaybackRate => -float.MaxValue;

	/// <summary>A speed factor for every animation of this compositor.</summary>
	public float GlobalPlaybackRate { get; set; } = 1f;

	public void Dispose()
	{
	}

	internal IEnumerable<CompositionScopedBatch> OpenBatchesFor(CompositionAnimationRun run)
	{
		foreach (var batch in _openBatches.ToArray())
			if (batch.Accepts(run))
				yield return batch;
	}

	internal IEnumerable<CompositionScopedBatch> OpenBatchesFor(bool forever)
	{
		foreach (var batch in _openBatches.ToArray())
			if (batch.Accepts(forever))
				yield return batch;
	}

	internal void CloseBatch(CompositionScopedBatch batch) => _openBatches.Remove(batch);

	public CompositionScopedBatch CreateScopedBatch(CompositionBatchTypes batchType)
	{
		var batch = new CompositionScopedBatch(this, batchType);
		_openBatches.Add(batch);
		return batch;
	}

	public AnimationController CreateAnimationController() => new AnimationController(this);

	public CompositionAnimationGroup CreateAnimationGroup() => new CompositionAnimationGroup(this);

	public ImplicitAnimationCollection CreateImplicitAnimationCollection() => new ImplicitAnimationCollection(this);

	public CompositionPropertySet CreatePropertySet() => new CompositionPropertySet(this);

	// ---- animations and easing ---------------------------------------------------------------------------

	public ColorKeyFrameAnimation CreateColorKeyFrameAnimation() => new ColorKeyFrameAnimation(this);

	public ScalarKeyFrameAnimation CreateScalarKeyFrameAnimation() => new ScalarKeyFrameAnimation(this);

	public Vector2KeyFrameAnimation CreateVector2KeyFrameAnimation() => new Vector2KeyFrameAnimation(this);

	public Vector3KeyFrameAnimation CreateVector3KeyFrameAnimation() => new Vector3KeyFrameAnimation(this);

	public CubicBezierEasingFunction CreateCubicBezierEasingFunction(Vector2 controlPoint1, Vector2 controlPoint2) =>
		new CubicBezierEasingFunction(this, controlPoint1, controlPoint2);

	public LinearEasingFunction CreateLinearEasingFunction() => new LinearEasingFunction(this);

	public StepEasingFunction CreateStepEasingFunction() => new StepEasingFunction(this, 1);

	public StepEasingFunction CreateStepEasingFunction(int stepCount) => new StepEasingFunction(this, stepCount);

	// ---- visuals, brushes, clips -------------------------------------------------------------------------

	public ContainerVisual CreateContainerVisual() => new ContainerVisual(this);

	public SpriteVisual CreateSpriteVisual() => new SpriteVisual(this);

	public ShapeVisual CreateShapeVisual() => new ShapeVisual(this);

	public CompositionColorBrush CreateColorBrush() => new CompositionColorBrush(this, new Color());

	public CompositionColorBrush CreateColorBrush(Color color) => new CompositionColorBrush(this, color);

	public CompositionColorGradientStop CreateColorGradientStop() =>
		new CompositionColorGradientStop(this, 0f, new Color());

	public CompositionColorGradientStop CreateColorGradientStop(float offset, Color color) =>
		new CompositionColorGradientStop(this, offset, color);

	public CompositionLinearGradientBrush CreateLinearGradientBrush() => new CompositionLinearGradientBrush(this);

	public InsetClip CreateInsetClip() => new InsetClip(this, 0, 0, 0, 0);

	public InsetClip CreateInsetClip(float leftInset, float topInset, float rightInset, float bottomInset) =>
		new InsetClip(this, leftInset, topInset, rightInset, bottomInset);

	// ---- shapes ------------------------------------------------------------------------------------------

	public CompositionContainerShape CreateContainerShape() => new CompositionContainerShape(this);

	public CompositionSpriteShape CreateSpriteShape() => new CompositionSpriteShape(this, null);

	public CompositionSpriteShape CreateSpriteShape(CompositionGeometry geometry) => new CompositionSpriteShape(this, geometry);

	public CompositionEllipseGeometry CreateEllipseGeometry() => new CompositionEllipseGeometry(this);

	public CompositionLineGeometry CreateLineGeometry() => new CompositionLineGeometry(this);

	public CompositionPathGeometry CreatePathGeometry() => new CompositionPathGeometry(this, null);

	public CompositionPathGeometry CreatePathGeometry(CompositionPath path) => new CompositionPathGeometry(this, path);

	public CompositionRectangleGeometry CreateRectangleGeometry() => new CompositionRectangleGeometry(this);

	public CompositionRoundedRectangleGeometry CreateRoundedRectangleGeometry() =>
		new CompositionRoundedRectangleGeometry(this);

	public CompositionViewBox CreateViewBox() => new CompositionViewBox(this);
}
