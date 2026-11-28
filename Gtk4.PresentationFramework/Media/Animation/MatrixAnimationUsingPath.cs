namespace System.Windows.Media.Animation;

/// <summary>
/// Animates a <see cref="Matrix"/> along a <see cref="PathGeometry"/>: a translation to the point at the clock's
/// progress, rotated to the path's tangent when <see cref="DoesRotateWithTangent"/> is set. The path is measured by
/// flattening it, so the speed is constant along its length. <see cref="IsCumulative"/> is stored but does not
/// accumulate repeats.
/// </summary>
public class MatrixAnimationUsingPath : MatrixAnimationBase
{
	/// <summary>Identifies <see cref="PathGeometry"/>.</summary>
	public static readonly DependencyProperty PathGeometryProperty = DependencyProperty.Register(
		nameof(PathGeometry), typeof(PathGeometry), typeof(MatrixAnimationUsingPath), new PropertyMetadata(null));

	/// <summary>Identifies <see cref="IsAdditive"/>.</summary>
	public static readonly DependencyProperty IsAdditiveProperty = DependencyProperty.Register(
		nameof(IsAdditive), typeof(bool), typeof(MatrixAnimationUsingPath), new PropertyMetadata(false));

	/// <summary>Identifies <see cref="IsCumulative"/>.</summary>
	public static readonly DependencyProperty IsCumulativeProperty = DependencyProperty.Register(
		nameof(IsCumulative), typeof(bool), typeof(MatrixAnimationUsingPath), new PropertyMetadata(false));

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

	/// <summary>Whether values accumulate over repeats (stored only).</summary>
	public bool IsCumulative
	{
		get => (bool)GetValue(IsCumulativeProperty)!;
		set => SetValue(IsCumulativeProperty, value);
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

	/// <inheritdoc/>
	protected override Matrix GetCurrentValueCore(
		Matrix defaultOriginValue, Matrix defaultDestinationValue, AnimationClock animationClock)
	{
		var path = PathGeometry;
		if (path == null) return defaultDestinationValue;
		path.GetPointAtFractionLength(animationClock.CurrentProgress ?? 0, out var point, out var tangent);
		var matrix = Matrix.Identity;
		if (DoesRotateWithTangent && (tangent.X != 0 || tangent.Y != 0))
			matrix.Rotate(Math.Atan2(tangent.Y, tangent.X) * 180 / Math.PI);
		matrix.Translate(point.X, point.Y);
		return IsAdditive ? defaultOriginValue * matrix : matrix;
	}
}
