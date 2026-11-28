namespace System.Windows.Media.Animation;

/// <summary>
/// Animates a <see cref="Matrix"/> along a <see cref="PathGeometry"/>: a translation to the point at the clock's
/// progress, rotated to the path's tangent when <see cref="DoesRotateWithTangent"/> is set. The path is measured by
/// flattening it, so the speed is constant along its length. With <see cref="IsOffsetCumulative"/> and
/// <see cref="IsAngleCumulative"/> each repeat starts where the previous one ended: the offset grows by the path's
/// end-minus-start point and the angle by its end-minus-start tangent angle, per completed iteration.
/// </summary>
public class MatrixAnimationUsingPath : MatrixAnimationBase
{
	/// <summary>Identifies <see cref="PathGeometry"/>.</summary>
	public static readonly DependencyProperty PathGeometryProperty = DependencyProperty.Register(
		nameof(PathGeometry), typeof(PathGeometry), typeof(MatrixAnimationUsingPath), new PropertyMetadata(null));

	/// <summary>Identifies <see cref="IsAdditive"/>.</summary>
	public static readonly DependencyProperty IsAdditiveProperty = DependencyProperty.Register(
		nameof(IsAdditive), typeof(bool), typeof(MatrixAnimationUsingPath), new PropertyMetadata(false));

	/// <summary>Identifies <see cref="IsAngleCumulative"/>.</summary>
	public static readonly DependencyProperty IsAngleCumulativeProperty = DependencyProperty.Register(
		nameof(IsAngleCumulative), typeof(bool), typeof(MatrixAnimationUsingPath), new PropertyMetadata(false));

	/// <summary>Identifies <see cref="IsOffsetCumulative"/>.</summary>
	public static readonly DependencyProperty IsOffsetCumulativeProperty = DependencyProperty.Register(
		nameof(IsOffsetCumulative), typeof(bool), typeof(MatrixAnimationUsingPath), new PropertyMetadata(false));

	/// <summary>Identifies <see cref="DoesRotateWithTangent"/>.</summary>
	public static readonly DependencyProperty DoesRotateWithTangentProperty = DependencyProperty.Register(
		nameof(DoesRotateWithTangent), typeof(bool), typeof(MatrixAnimationUsingPath), new PropertyMetadata(false));

	/// <summary>The path to follow.</summary>
	public PathGeometry? PathGeometry
	{
		get => (PathGeometry?)GetValue(PathGeometryProperty);
		set => SetValue(PathGeometryProperty, value);
	}

	/// <summary>Whether the result is applied on top of the property's base matrix.</summary>
	public bool IsAdditive
	{
		get => (bool)GetValue(IsAdditiveProperty)!;
		set => SetValue(IsAdditiveProperty, value);
	}

	/// <summary>Whether the rotation accumulates over repeats.</summary>
	public bool IsAngleCumulative
	{
		get => (bool)GetValue(IsAngleCumulativeProperty)!;
		set => SetValue(IsAngleCumulativeProperty, value);
	}

	/// <summary>Whether the offset accumulates over repeats.</summary>
	public bool IsOffsetCumulative
	{
		get => (bool)GetValue(IsOffsetCumulativeProperty)!;
		set => SetValue(IsOffsetCumulativeProperty, value);
	}

	/// <summary>Whether the matrix rotates to follow the path's direction.</summary>
	public bool DoesRotateWithTangent
	{
		get => (bool)GetValue(DoesRotateWithTangentProperty)!;
		set => SetValue(DoesRotateWithTangentProperty, value);
	}

	/// <summary>Creates an animation with no path.</summary>
	public MatrixAnimationUsingPath() { }

	/// <inheritdoc/>
	public override bool IsDestinationDefault => false;

	/// <inheritdoc/>
	protected override Freezable CreateInstanceCore() => new MatrixAnimationUsingPath();

	static double AngleOf(Point tangent) =>
		tangent.X != 0 || tangent.Y != 0 ? Math.Atan2(tangent.Y, tangent.X) * 180 / Math.PI : 0;

	/// <inheritdoc/>
	protected override Matrix GetCurrentValueCore(
		Matrix defaultOriginValue, Matrix defaultDestinationValue, AnimationClock animationClock)
	{
		var path = PathGeometry;
		if (path == null) return defaultDestinationValue;
		path.GetPointAtFractionLength(animationClock.CurrentProgress ?? 0, out var point, out var tangent);
		double angle = DoesRotateWithTangent ? AngleOf(tangent) : 0;
		double x = point.X, y = point.Y;
		int completed = Math.Max((animationClock.CurrentIteration ?? 1) - 1, 0);
		if (completed > 0 && (IsOffsetCumulative || IsAngleCumulative))
		{
			path.GetPointAtFractionLength(0, out var startPoint, out var startTangent);
			path.GetPointAtFractionLength(1, out var endPoint, out var endTangent);
			if (IsOffsetCumulative)
			{
				x += (endPoint.X - startPoint.X) * completed;
				y += (endPoint.Y - startPoint.Y) * completed;
			}
			if (IsAngleCumulative && DoesRotateWithTangent)
				angle += (AngleOf(endTangent) - AngleOf(startTangent)) * completed;
		}
		var matrix = Matrix.Identity;
		if (angle != 0) matrix.Rotate(angle);
		matrix.Translate(x, y);
		return IsAdditive ? defaultOriginValue * matrix : matrix;
	}
}
