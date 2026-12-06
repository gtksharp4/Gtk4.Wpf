using System;
using System.Collections.Generic;
using System.Numerics;

namespace Microsoft.UI.Composition.Interactions;

/// <summary>
/// A condition and a value expression: the first one whose condition is true gives the value (the source delta
/// modifiers and the center point modifiers choose among them). The expressions read the parameters they were given,
/// like those of an <see cref="ExpressionAnimation"/>.
/// </summary>
public sealed class CompositionConditionalValue : CompositionObject
{
	internal CompositionConditionalValue(Compositor compositor) : base(compositor)
	{
	}

	public static CompositionConditionalValue Create(Compositor compositor)
	{
		if (compositor == null)
			throw new ArgumentNullException(nameof(compositor));
		return new CompositionConditionalValue(compositor);
	}

	public ExpressionAnimation Condition { get; set; } = null!;

	public ExpressionAnimation Value { get; set; } = null!;

	/// <summary>The value of the first conditional value whose condition holds; false when none does.</summary>
	internal static bool TryChoose(IEnumerable<CompositionConditionalValue> values, CompositionObject? target,
		out float value)
	{
		value = 0;
		foreach (var candidate in values)
		{
			if (candidate.Condition == null || candidate.Value == null)
				continue;
			if (InteractionExpressions.EvaluateBool(candidate.Condition, target)
				&& InteractionExpressions.EvaluateScalar(candidate.Value, target, out value))
				return true;
		}
		return false;
	}
}

/// <summary>Evaluates the expressions the interaction objects hold, on the layer's expression engine.</summary>
static class InteractionExpressions
{
	public static object? Evaluate(ExpressionAnimation animation, CompositionObject? target, object? starting = null,
		global::System.Func<object?>? current = null)
	{
		if (animation == null || string.IsNullOrWhiteSpace(animation.Expression))
			return null;
		try
		{
			var compiled = ExpressionParser.Parse(animation.Expression);
			return compiled.Evaluate(new ExpressionContext
			{
				Parameters = animation.SnapshotParameters(),
				Target = target,
				StartingValue = starting,
				CurrentValue = current,
			});
		}
		catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
		{
			// An expression that does not evaluate does not apply, like an expression animation frame that fails.
			return null;
		}
	}

	public static bool EvaluateBool(ExpressionAnimation animation, CompositionObject? target) =>
		Evaluate(animation, target) is bool b && b;

	public static bool EvaluateScalar(ExpressionAnimation animation, CompositionObject? target, out float value)
	{
		if (Evaluate(animation, target) is float f && !float.IsNaN(f))
		{
			value = f;
			return true;
		}
		value = 0;
		return false;
	}
}

/// <summary>
/// Changes where inertia of one axis goes. The modifiers of an axis are tried in order when inertia starts; the first
/// whose condition is true applies. The conditions read the tracker as <c>this.Target</c> (for example
/// <c>this.Target.NaturalRestingPosition.Y</c>) and any parameter they were given.
/// </summary>
public class InteractionTrackerInertiaModifier : CompositionObject
{
	internal InteractionTrackerInertiaModifier(Compositor compositor) : base(compositor)
	{
	}

	internal virtual ExpressionAnimation? ConditionOf => null;

	internal bool Applies(InteractionTracker tracker) =>
		ConditionOf != null && InteractionExpressions.EvaluateBool(ConditionOf, tracker);
}

/// <summary>Inertia of the axis ends at <see cref="RestingValue"/>: the velocity is scaled so it comes to rest there.</summary>
public sealed class InteractionTrackerInertiaRestingValue : InteractionTrackerInertiaModifier
{
	internal InteractionTrackerInertiaRestingValue(Compositor compositor) : base(compositor)
	{
	}

	public static InteractionTrackerInertiaRestingValue Create(Compositor compositor)
	{
		if (compositor == null)
			throw new ArgumentNullException(nameof(compositor));
		return new InteractionTrackerInertiaRestingValue(compositor);
	}

	public ExpressionAnimation Condition { get; set; } = null!;

	public ExpressionAnimation RestingValue { get; set; } = null!;

	internal override ExpressionAnimation? ConditionOf => Condition;
}

/// <summary>
/// Inertia of the axis follows <see cref="Motion"/>, evaluated every frame while the inertia lasts: its value is the
/// position of the axis (<c>this.StartingValue</c> is the position when inertia started, <c>this.CurrentValue</c> the
/// present one, <c>this.Target</c> the tracker). The inertia still ends when the natural decay would end.
/// </summary>
public sealed class InteractionTrackerInertiaMotion : InteractionTrackerInertiaModifier
{
	internal InteractionTrackerInertiaMotion(Compositor compositor) : base(compositor)
	{
	}

	public static InteractionTrackerInertiaMotion Create(Compositor compositor)
	{
		if (compositor == null)
			throw new ArgumentNullException(nameof(compositor));
		return new InteractionTrackerInertiaMotion(compositor);
	}

	public ExpressionAnimation Condition { get; set; } = null!;

	public ExpressionAnimation Motion { get; set; } = null!;

	internal override ExpressionAnimation? ConditionOf => Condition;
}

/// <summary>
/// Inertia of the axis follows a spring or a bounce (<see cref="NaturalMotion"/>) from the position and velocity the
/// tracker has when inertia starts, toward the animation's final value (the natural resting position when it has
/// none). The animation's InitialValue and InitialVelocity are not used: the tracker's own are.
/// </summary>
public sealed class InteractionTrackerInertiaNaturalMotion : InteractionTrackerInertiaModifier
{
	internal InteractionTrackerInertiaNaturalMotion(Compositor compositor) : base(compositor)
	{
	}

	public static InteractionTrackerInertiaNaturalMotion Create(Compositor compositor)
	{
		if (compositor == null)
			throw new ArgumentNullException(nameof(compositor));
		return new InteractionTrackerInertiaNaturalMotion(compositor);
	}

	public ExpressionAnimation Condition { get; set; } = null!;

	public ScalarNaturalMotionAnimation NaturalMotion { get; set; } = null!;

	internal override ExpressionAnimation? ConditionOf => Condition;
}

/// <summary>The same for the two position axes together; see <see cref="InteractionTrackerInertiaModifier"/>.</summary>
public class InteractionTrackerVector2InertiaModifier : CompositionObject
{
	internal InteractionTrackerVector2InertiaModifier(Compositor compositor) : base(compositor)
	{
	}

	internal virtual ExpressionAnimation? ConditionOf => null;

	internal bool Applies(InteractionTracker tracker) =>
		ConditionOf != null && InteractionExpressions.EvaluateBool(ConditionOf, tracker);
}

/// <summary>A spring or bounce for the position X and Y at once; each axis runs the animation's motion on its own.</summary>
public sealed class InteractionTrackerVector2InertiaNaturalMotion : InteractionTrackerVector2InertiaModifier
{
	internal InteractionTrackerVector2InertiaNaturalMotion(Compositor compositor) : base(compositor)
	{
	}

	public static InteractionTrackerVector2InertiaNaturalMotion Create(Compositor compositor)
	{
		if (compositor == null)
			throw new ArgumentNullException(nameof(compositor));
		return new InteractionTrackerVector2InertiaNaturalMotion(compositor);
	}

	public ExpressionAnimation Condition { get; set; } = null!;

	public Vector2NaturalMotionAnimation NaturalMotion { get; set; } = null!;

	internal override ExpressionAnimation? ConditionOf => Condition;
}
