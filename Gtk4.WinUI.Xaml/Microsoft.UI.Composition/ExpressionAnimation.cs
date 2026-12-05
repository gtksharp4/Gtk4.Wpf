using System;
using System.Collections.Generic;
using System.Numerics;

namespace Microsoft.UI.Composition;

public partial class CompositionAnimation
{
	/// <summary>
	/// Makes the properties of <paramref name="source"/> readable by name from the expression. Only Composition
	/// objects (visuals, property sets, ...) are supported sources. Like the other parameters it is read when the
	/// animation starts.
	/// </summary>
	public void SetExpressionReferenceParameter(string parameterName, IAnimationObject source)
	{
		if (parameterName == null)
			throw new ArgumentNullException(nameof(parameterName));
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		_parameters[parameterName] = source;
	}

	/// <summary>The parameters as they are when the animation starts: later changes do not reach a running one.</summary>
	internal Dictionary<string, object?> SnapshotParameters() => new Dictionary<string, object?>(_parameters);
}

/// <summary>
/// An animation whose value is an expression of the Composition expression language, evaluated again every frame
/// of the layer's animation clock after something it reads changed (another visual's Offset, a property set value, a
/// scroll position). The parameters (<c>SetScalarParameter</c>, <c>SetReferenceParameter</c>, ...) are read when the
/// animation starts; the properties they refer to are read live. <c>this.Target</c>, <c>this.StartingValue</c> and
/// <c>this.CurrentValue</c> are available. An invalid expression, an unknown parameter or a result whose type is not
/// the property's makes <c>StartAnimation</c> throw <see cref="ArgumentException"/>; an error while evaluating a
/// later frame keeps the last value. The animation runs until it is stopped or replaced.
/// </summary>
public sealed class ExpressionAnimation : CompositionAnimation
{
	internal ExpressionAnimation(Compositor compositor, string expression) : base(compositor)
	{
		Expression = expression;
	}

	public string Expression { get; set; }
}

sealed class ExpressionRun : ICompositionRun, ICompositionTicker
{
	readonly CompositionObject _target;
	readonly string _key;
	readonly string _name;
	readonly int _component;
	readonly bool _degrees;
	readonly ExpressionAnimation _animation;
	CompiledExpression? _compiled;
	ExpressionContext? _context;
	bool _done;

	public ExpressionRun(CompositionObject target, string key, string name, int component, bool degrees,
		ExpressionAnimation animation)
	{
		_target = target;
		_key = key;
		_name = name;
		_component = component;
		_degrees = degrees;
		_animation = animation;
	}

	public bool IsExpression => true;

	public void Validate()
	{
		try
		{
			_compiled = ExpressionParser.Parse(_animation.Expression);
			var parameters = _animation.SnapshotParameters();
			foreach (var name in _compiled.Parameters)
				if (!parameters.TryGetValue(name, out var value) || value == null)
					throw new ArgumentException("The expression '" + _animation.Expression + "' uses the parameter '"
						+ name + "', which is not set.");
			foreach (var pair in parameters)
				if (pair.Value is IAnimationObject && pair.Value is not CompositionObject)
					throw new ArgumentException("The reference parameter '" + pair.Key
						+ "' is not a Composition object: only those can be read by an expression.");
			_context = new ExpressionContext
			{
				Parameters = parameters,
				Target = _target,
				StartingValue = _target.ReadChannel(_name, _component, _degrees),
				CurrentValue = () => _target.ReadChannel(_name, _component, _degrees),
			};
			var first = Evaluate();
			var current = _target.ReadChannel(_name, _component, _degrees);
			if (current != null && first.GetType() != current.GetType())
				throw new ArgumentException("The property '" + _key + "' takes " + current.GetType().Name
					+ " values, not the " + first.GetType().Name + " the expression gives.");
		}
		catch (InvalidOperationException e)
		{
			throw new ArgumentException(e.Message, e);
		}
	}

	object Evaluate() => _compiled!.Evaluate(_context!);

	public void Start()
	{
		CompositionClock.AddTicker(this);
		Apply(true);
	}

	public void Tick(TimeSpan delta) => Apply(false);

	void Apply(bool throwOnError)
	{
		if (_done)
			return;
		object value;
		try
		{
			value = Evaluate();
		}
		catch (Exception) when (!throwOnError)
		{
			return;
		}
		if (HasNaN(value))
			return;
		var current = _target.ReadChannel(_name, _component, _degrees);
		if (!Equals(current, value) && (current == null || current.GetType() == value.GetType()))
			_target.WriteChannel(_name, _component, _degrees, value);
	}

	// A NaN result keeps the previously calculated value.
	static bool HasNaN(object value) => value switch
	{
		float f => float.IsNaN(f),
		Vector2 v => float.IsNaN(v.X) || float.IsNaN(v.Y),
		Vector3 v => float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z),
		Vector4 v => float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z) || float.IsNaN(v.W),
		Quaternion q => float.IsNaN(q.X) || float.IsNaN(q.Y) || float.IsNaN(q.Z) || float.IsNaN(q.W),
		_ => false,
	};

	public void Stop() => End();

	public void Cancel() => End();

	void End()
	{
		if (_done)
			return;
		_done = true;
		CompositionClock.RemoveTicker(this);
		_target.OtherRunFinished(_key, this);
	}
}
