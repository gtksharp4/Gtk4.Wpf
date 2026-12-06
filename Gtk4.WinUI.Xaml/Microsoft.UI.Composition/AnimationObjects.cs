using System;
using System.Collections.Generic;

namespace Microsoft.UI.Composition;

/// <summary>
/// An object whose properties an expression animation can refer to by name. Every <see cref="CompositionObject"/> is
/// one; <see cref="CompositionAnimation.SetExpressionReferenceParameter"/> takes it as the source.
/// </summary>
public interface IAnimationObject
{
	void PopulatePropertyInfo(string propertyName, AnimationPropertyInfo propertyInfo);
}

/// <summary>How an animation may use a property: read (as a reference) and/or written (as the target).</summary>
public enum AnimationPropertyAccessMode
{
	None = 0,
	ReadOnly = 1,
	WriteOnly = 2,
	ReadWrite = 3,
}

/// <summary>
/// What <see cref="IAnimationObject.PopulatePropertyInfo"/> reports about a property. The layer fills it for the
/// Composition objects: <see cref="AccessMode"/> is ReadWrite for a property that exists and None for one that does
/// not, and the resolved object is the object itself with the property name as given.
/// </summary>
public sealed class AnimationPropertyInfo : CompositionObject
{
	CompositionObject? _resolved;
	string _resolvedProperty = string.Empty;

	internal AnimationPropertyInfo(Compositor compositor) : base(compositor)
	{
	}

	public AnimationPropertyAccessMode AccessMode { get; set; }

	public CompositionObject GetResolvedCompositionObject() => _resolved!;

	public string GetResolvedCompositionObjectProperty() => _resolvedProperty;

	internal void Resolve(CompositionObject resolved, string property)
	{
		_resolved = resolved;
		_resolvedProperty = property;
	}
}

/// <summary>Counts the writes to Composition properties, so expressions re-evaluate only after something changed.</summary>
static class CompositionChanges
{
	public static long Stamp;
}

public sealed partial class Compositor
{
	/// <summary>An expression animation; <paramref name="expression"/> is parsed when it starts.</summary>
	public ExpressionAnimation CreateExpressionAnimation() => new ExpressionAnimation(this, string.Empty);

	public ExpressionAnimation CreateExpressionAnimation(string expression) => new ExpressionAnimation(this, expression);

	public AnimationPropertyInfo CreateAnimationPropertyInfo() => new AnimationPropertyInfo(this);

	public SpringVector3NaturalMotionAnimation CreateSpringVector3Animation() =>
		new SpringVector3NaturalMotionAnimation(this);
}

public partial class CompositionObject
{
	Dictionary<string, ICompositionRun>? _otherRuns;

	public void PopulatePropertyInfo(string propertyName, AnimationPropertyInfo propertyInfo)
	{
		if (propertyName == null)
			throw new ArgumentNullException(nameof(propertyName));
		if (propertyInfo == null)
			throw new ArgumentNullException(nameof(propertyInfo));
		propertyInfo.AccessMode = TryResolve(propertyName, out _, out _, out _)
			? AnimationPropertyAccessMode.ReadWrite : AnimationPropertyAccessMode.None;
		propertyInfo.Resolve(this, propertyName);
	}

	/// <summary>The value an expression reads for <c>object.Name</c> (a property of the object).</summary>
	internal object ReadExpressionProperty(string name)
	{
		if (name == "Properties")
			return Properties;
		if (!TryResolve(name, out var resolved, out int component, out bool degrees))
		{
			// A generated animated visual reads the Progress and t0 of its root visual's property set as "_.Progress".
			if (Properties.TryGetBoxed(name, out var inSet))
				return inSet;
			throw new InvalidOperationException("The object has no property '" + name + "'.");
		}
		return ReadChannel(resolved, component, degrees)
			?? throw new InvalidOperationException("The property '" + name + "' has no value.");
	}

	void StartOtherAnimation(string propertyName, string name, int component, bool degrees, CompositionAnimation animation)
	{
		ICompositionRun run;
		switch (animation)
		{
			case ExpressionAnimation expression:
				run = new ExpressionRun(this, propertyName, name, component, degrees, expression);
				break;
			case Vector3NaturalMotionAnimation spring:
				run = new SpringRun(this, propertyName, name, component, degrees, spring);
				break;
			default:
				throw new NotSupportedException(animation.GetType().Name + " is not supported: only key frame, expression "
					+ "and spring animations run.");
		}
		BeginOther(propertyName, run);
	}

	void BeginOther(string key, ICompositionRun run)
	{
		run.Validate();
		if (_runs != null && _runs.TryGetValue(key, out var keyFrameRun))
			keyFrameRun.Cancel();
		CancelOtherRun(key);
		_otherRuns ??= new Dictionary<string, ICompositionRun>();
		_otherRuns[key] = run;
		run.Start();
	}

	bool StartNaturalMotionImplicit(string name, object? old, object? value, NaturalMotionAnimation animation)
	{
		if (animation is not Vector3NaturalMotionAnimation spring || old is not global::System.Numerics.Vector3
			|| value is not global::System.Numerics.Vector3)
			return false;
		string target = string.IsNullOrEmpty(animation.Target) ? name : animation.Target;
		if (target != name)
			return false;
		BeginOther(name, new SpringRun(this, name, name, -1, false, spring) { ImplicitStart = old, ImplicitFinal = value });
		return true;
	}

	internal void CancelOtherRun(string key)
	{
		if (_otherRuns != null && _otherRuns.TryGetValue(key, out var run))
		{
			_otherRuns.Remove(key);
			run.Cancel();
		}
	}

	internal void StopOtherRun(string key)
	{
		if (_otherRuns != null && _otherRuns.TryGetValue(key, out var run))
			run.Stop();
	}

	internal void StopOtherRuns()
	{
		if (_otherRuns != null)
			foreach (var run in new List<ICompositionRun>(_otherRuns.Values))
				run.Stop();
	}

	internal void OtherRunFinished(string key, ICompositionRun run)
	{
		if (_otherRuns != null && _otherRuns.TryGetValue(key, out var current) && ReferenceEquals(current, run))
			_otherRuns.Remove(key);
	}
}

/// <summary>A started expression or spring animation.</summary>
interface ICompositionRun
{
	/// <summary>Checks the animation can run (throws <see cref="ArgumentException"/>) before it replaces another.</summary>
	void Validate();

	void Start();

	/// <summary>Stops the animation (its StopBehavior applies).</summary>
	void Stop();

	/// <summary>Another animation took the property: the value stays.</summary>
	void Cancel();
}

/// <summary>Driven by the clock on every frame; an expression is evaluated after the other animations moved.</summary>
interface ICompositionTicker
{
	bool IsExpression { get; }

	void Tick(TimeSpan delta);
}

static partial class CompositionClock
{
	// Weak: the animated object owns its run (CompositionObject._otherRuns), so an object nobody references any more
	// takes its expression with it and the timer can stop.
	static readonly List<WeakReference<ICompositionTicker>> _tickers = new List<WeakReference<ICompositionTicker>>();
	static long _expressionStamp = -1;

	static bool HasTickers => Live().Count > 0;

	/// <summary>The running animations the clock holds, copied (for tests).</summary>
	internal static object[] Runs => _runs.ToArray();

	/// <summary>The number of running tickers that are still alive (for tests).</summary>
	internal static int TickerCount => Live().Count;

	/// <summary>The running tickers that are still alive, copied (for tests).</summary>
	internal static object[] Tickers => Live().ToArray();

	static List<ICompositionTicker> Live()
	{
		var live = new List<ICompositionTicker>(_tickers.Count);
		_tickers.RemoveAll(w =>
		{
			if (w.TryGetTarget(out var ticker))
			{
				live.Add(ticker);
				return false;
			}
			return true;
		});
		return live;
	}

	public static void AddTicker(ICompositionTicker ticker)
	{
		if (!Live().Contains(ticker))
			_tickers.Add(new WeakReference<ICompositionTicker>(ticker));
		_expressionStamp = -1;
		EnsureTimer();
	}

	public static void RemoveTicker(ICompositionTicker ticker) =>
		_tickers.RemoveAll(w => !w.TryGetTarget(out var t) || ReferenceEquals(t, ticker));

	static void AdvanceTickers(TimeSpan delta)
	{
		if (_tickers.Count == 0)
			return;
		var all = Live();
		foreach (var ticker in all)
			if (!ticker.IsExpression)
				ticker.Tick(delta);
		if (CompositionChanges.Stamp == _expressionStamp)
			return;
		// An expression may read another expression: evaluate until nothing changes (bounded: a cycle never ends).
		for (int pass = 0; pass < 8; pass++)
		{
			long before = CompositionChanges.Stamp;
			foreach (var ticker in all)
				if (ticker.IsExpression && IsRunning(ticker))
					ticker.Tick(delta);
			if (CompositionChanges.Stamp == before)
				break;
		}
		_expressionStamp = CompositionChanges.Stamp;
	}

	static bool IsRunning(ICompositionTicker ticker)
	{
		foreach (var w in _tickers)
			if (w.TryGetTarget(out var t) && ReferenceEquals(t, ticker))
				return true;
		return false;
	}
}
