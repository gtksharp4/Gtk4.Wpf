using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Dispatching;

namespace Microsoft.UI.Composition;

/// <summary>
/// Base of the Composition objects. The properties are kept in a name-keyed bag so animations, implicit animations
/// and property sets reach them by the names the real API uses ("Offset", "Offset.X", "Opacity", ...). A change
/// invalidates the visual tree the object belongs to, which repaints on the host widget.
/// </summary>
public partial class CompositionObject : IDisposable, IAnimationObject
{
	readonly Dictionary<string, object?> _values = new Dictionary<string, object?>();
	readonly Dictionary<string, object?> _defaults = new Dictionary<string, object?>();
	readonly List<CompositionObject> _renderParents = new List<CompositionObject>();
	Dictionary<string, CompositionAnimationRun>? _runs;
	ImplicitAnimationCollection? _implicit;
	CompositionPropertySet? _properties;
	bool _disposed;

	internal CompositionObject(Compositor compositor)
	{
		Compositor = compositor;
	}

	/// <summary>The compositor that created the object.</summary>
	public Compositor Compositor { get; }

	public string Comment { get; set; } = string.Empty;

	public DispatcherQueue DispatcherQueue => Compositor.DispatcherQueue;

	/// <summary>The animations that start when a property of the object is set (by property name).</summary>
	public ImplicitAnimationCollection ImplicitAnimations
	{
		get => _implicit ??= new ImplicitAnimationCollection(Compositor);
		set => _implicit = value;
	}

	/// <summary>A property set tied to the object; its scalar, vector and colour values can be animated by name.</summary>
	public CompositionPropertySet Properties => _properties ??= new CompositionPropertySet(Compositor);

	// ---- the property bag ------------------------------------------------------------------------------------

	internal void Define(string name, object? defaultValue)
	{
		_defaults[name] = defaultValue;
	}

	internal bool IsDefined(string name) => _defaults.ContainsKey(name);

	internal T Get<T>(string name)
	{
		if (_values.TryGetValue(name, out var value))
			return (T)value!;
		return (T)_defaults[name]!;
	}

	internal object? GetBoxed(string name) => _values.TryGetValue(name, out var value) ? value : _defaults[name];

	/// <summary>The setter path of the public properties: an implicit animation of the property takes over.</summary>
	internal void Set(string name, object? value)
	{
		var old = GetBoxed(name);
		if (Equals(old, value))
			return;
		if (_implicit != null && _implicit.TryGetValue(name, out var implicitAnimation)
			&& StartImplicit(name, old, value, implicitAnimation))
			return;
		Assign(name, value);
	}

	/// <summary>Stores a value without implicit animations (animations write through here).</summary>
	internal void Assign(string name, object? value)
	{
		var old = GetBoxed(name);
		if (old is CompositionObject previous)
			previous.RemoveRenderParent(this);
		_values[name] = value;
		CompositionChanges.Stamp++;
		Compositor.OnObjectChanged();
		if (value is CompositionObject next)
			next.AddRenderParent(this);
		OnChanged(name);
		Invalidate();
	}

	internal virtual void OnChanged(string name)
	{
	}

	internal void AddRenderParent(CompositionObject parent)
	{
		if (!_renderParents.Contains(parent))
			_renderParents.Add(parent);
	}

	internal void RemoveRenderParent(CompositionObject parent) => _renderParents.Remove(parent);

	/// <summary>Schedules a repaint of every visual tree the object is part of.</summary>
	bool _invalidating;

	internal virtual void Invalidate()
	{
		// A surface brush of a visual surface whose source holds the same brush makes the parents a cycle.
		if (_invalidating)
			return;
		_invalidating = true;
		try
		{
			foreach (var parent in _renderParents.ToArray())
				parent.Invalidate();
		}
		finally
		{
			_invalidating = false;
		}
	}

	// ---- animation -------------------------------------------------------------------------------------------

	/// <summary>
	/// Splits "Offset.X" into the property and a component index (-1 for the whole value) and checks the property
	/// exists. "RotationAngleInDegrees" is the degrees view of "RotationAngle".
	/// </summary>
	bool TryResolve(string propertyName, out string name, out int component, out bool degrees)
	{
		name = propertyName;
		component = -1;
		degrees = false;
		// A name defined as a whole wins over the "Property.Component" reading ("Blur.BlurAmount" of an effect brush).
		if (IsDefined(propertyName))
			return true;
		int dot = propertyName.IndexOf('.');
		if (dot >= 0)
		{
			name = propertyName.Substring(0, dot);
			switch (propertyName.Substring(dot + 1))
			{
				case "X": component = 0; break;
				case "Y": component = 1; break;
				case "Z": component = 2; break;
				case "W": component = 3; break;
				default: return false;
			}
		}
		bool alias = name == "RotationAngleInDegrees" || name == "Rotation" && AcceptsRotationAlias;
		if (alias && IsDefined("RotationAngle"))
		{
			name = "RotationAngle";
			degrees = true;
		}
		return IsDefined(name);
	}

	/// <summary>True for the visual of an element: <c>UIElement.Rotation</c> (degrees) is an alias of its RotationAngle.</summary>
	internal virtual bool AcceptsRotationAlias => false;

	internal object? ReadChannel(string name, int component, bool degrees)
	{
		var value = GetBoxed(name);
		if (degrees && value is float radians)
			return radians * 180f / (float)Math.PI;
		return component < 0 ? value : VectorMath.GetComponent(value, component);
	}

	internal void WriteChannel(string name, int component, bool degrees, object value)
	{
		if (degrees && value is float degreeValue)
			value = degreeValue * (float)Math.PI / 180f;
		if (component >= 0)
			value = VectorMath.WithComponent(GetBoxed(name), component, (float)value);
		Assign(name, value);
	}

	public void StartAnimation(string propertyName, CompositionAnimation animation) =>
		StartAnimation(propertyName, animation, null!);

	public void StartAnimation(string propertyName, CompositionAnimation animation,
		AnimationController animationController)
	{
		if (propertyName == null)
			throw new ArgumentNullException(nameof(propertyName));
		if (animation == null)
			throw new ArgumentNullException(nameof(animation));
		if (!TryResolve(propertyName, out var name, out int component, out bool degrees))
			throw new ArgumentException("The object has no animatable property '" + propertyName + "'.", nameof(propertyName));
		if (animation is not KeyFrameAnimation keyFrames)
		{
			StartOtherAnimation(propertyName, name, component, degrees, animation);
			return;
		}
		CheckValueType(propertyName, name, component, degrees, keyFrames);
		var run = new CompositionAnimationRun(this, propertyName, name, component, degrees, keyFrames.CreatePlan(),
			animationController);
		Begin(run, propertyName);
	}

	/// <summary>Like Composition, rejects an animation whose value type is not the one of the property.</summary>
	void CheckValueType(string propertyName, string name, int component, bool degrees, KeyFrameAnimation animation)
	{
		var expected = component >= 0 || degrees ? typeof(float) : GetBoxed(name)?.GetType();
		if (expected == null || expected == animation.ValueType)
			return;
		throw new ArgumentException("The property '" + propertyName + "' takes " + expected.Name + " values, not the "
			+ animation.ValueType.Name + " values of " + animation.GetType().Name + ".", nameof(propertyName));
	}

	internal void Begin(CompositionAnimationRun run, string key)
	{
		CancelOtherRun(key);
		_runs ??= new Dictionary<string, CompositionAnimationRun>();
		if (_runs.TryGetValue(key, out var previous))
			previous.Cancel();
		_runs[key] = run;
		run.Start();
	}

	internal void RunFinished(string key, CompositionAnimationRun run)
	{
		if (_runs != null && _runs.TryGetValue(key, out var current) && ReferenceEquals(current, run))
			_runs.Remove(key);
	}

	public void StopAnimation(string propertyName)
	{
		if (propertyName == null)
			throw new ArgumentNullException(nameof(propertyName));
		if (_runs != null && _runs.TryGetValue(propertyName, out var run))
			run.Stop();
		StopOtherRun(propertyName);
	}

	public void StartAnimationGroup(ICompositionAnimationBase value)
	{
		if (value is CompositionAnimationGroup group)
		{
			foreach (var animation in group.Animations)
				if (!string.IsNullOrEmpty(animation.Target))
					StartAnimation(animation.Target, animation);
		}
		else if (value is CompositionAnimation single && !string.IsNullOrEmpty(single.Target))
		{
			StartAnimation(single.Target, single);
		}
	}

	public void StopAnimationGroup(ICompositionAnimationBase value)
	{
		if (value is CompositionAnimationGroup group)
		{
			foreach (var animation in group.Animations)
				if (!string.IsNullOrEmpty(animation.Target))
					StopAnimation(animation.Target);
		}
		else if (value is CompositionAnimation single && !string.IsNullOrEmpty(single.Target))
		{
			StopAnimation(single.Target);
		}
	}

	/// <summary>The controller of the animation running on the property, or null when none runs.</summary>
	public AnimationController TryGetAnimationController(string propertyName)
	{
		if (propertyName == null)
			throw new ArgumentNullException(nameof(propertyName));
		if (_runs != null && _runs.TryGetValue(propertyName, out var run))
			return run.EnsureController();
		return null!;
	}

	bool StartImplicit(string name, object? old, object? value, ICompositionAnimationBase animation)
	{
		var started = false;
		var animations = animation is CompositionAnimationGroup group
			? (IEnumerable<CompositionAnimation>)group.Animations
			: animation is CompositionAnimation single ? new[] { single } : Array.Empty<CompositionAnimation>();
		foreach (var item in animations)
		{
			if (item is NaturalMotionAnimation motion)
			{
				started |= StartNaturalMotionImplicit(name, old, value, motion);
				continue;
			}
			if (item is not KeyFrameAnimation keyFrames)
				continue;
			string target = string.IsNullOrEmpty(item.Target) ? name : item.Target;
			if (target != name)
				continue;
			CheckValueType(name, name, -1, false, keyFrames);
			var run = new CompositionAnimationRun(this, name, name, -1, false, keyFrames.CreatePlan(), null!)
			{
				ImplicitStart = old,
				ImplicitFinal = value,
			};
			Begin(run, name);
			started = true;
		}
		return started;
	}

	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		if (_runs != null)
			foreach (var run in new List<CompositionAnimationRun>(_runs.Values))
				run.Stop();
		StopOtherRuns();
	}
}
