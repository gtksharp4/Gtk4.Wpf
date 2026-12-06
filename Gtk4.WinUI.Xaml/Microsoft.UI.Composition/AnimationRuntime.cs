using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Threading;
using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Composition;

/// <summary>The key frames and timing of an animation as they were when it started.</summary>
sealed partial class CompositionAnimationPlan
{
	readonly List<KeyFrameAnimation.KeyFrame> _frames;
	readonly Dictionary<string, object?> _parameters;
	readonly Dictionary<KeyFrameAnimation.KeyFrame, CompiledExpression> _expressions =
		new Dictionary<KeyFrameAnimation.KeyFrame, CompiledExpression>();

	public CompositionAnimationPlan(KeyFrameAnimation source)
	{
		_frames = source.Frames.ToList();
		_parameters = source.SnapshotParameters();
		foreach (var frame in _frames)
		{
			if (frame.Expression == null
				|| frame.Expression.Equals("this.FinalValue", StringComparison.OrdinalIgnoreCase)
				|| frame.Expression.Equals("this.StartingValue", StringComparison.OrdinalIgnoreCase))
				continue;
			try
			{
				_expressions[frame] = ExpressionParser.Parse(frame.Expression);
			}
			catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
			{
				// An expression the parser does not know keeps the previous frame's value.
			}
		}
		Duration = source.Duration;
		Delay = source.DelayTime;
		DelayBehavior = source.DelayBehavior;
		Direction = source.Direction;
		Forever = source.IterationBehavior == AnimationIterationBehavior.Forever;
		IterationCount = Math.Max(1, source.IterationCount);
		StopBehavior = source.StopBehavior;
		ColorSpace = (source as ColorKeyFrameAnimation)?.InterpolationColorSpace ?? CompositionColorSpace.Auto;
		ReadInitialExpressions(source);
	}

	public bool HasExpressions => _expressions.Count > 0;

	public TimeSpan Duration { get; }

	public TimeSpan Delay { get; }

	public AnimationDelayBehavior DelayBehavior { get; }

	public AnimationDirection Direction { get; }

	public bool Forever { get; }

	public int IterationCount { get; }

	public AnimationStopBehavior StopBehavior { get; }

	public CompositionColorSpace ColorSpace { get; }

	/// <summary>The progress along the key frames (0 to 1) at a fraction of the given iteration (0-based).</summary>
	public float Position(long iteration, float fraction)
	{
		bool even = iteration % 2 == 0;
		switch (Direction)
		{
			case AnimationDirection.Reverse: return 1f - fraction;
			case AnimationDirection.Alternate: return even ? fraction : 1f - fraction;
			case AnimationDirection.AlternateReverse: return even ? 1f - fraction : fraction;
			default: return fraction;
		}
	}

	/// <summary>The value at <paramref name="position"/>; <paramref name="initial"/> stands for a missing key 0.</summary>
	public object? Evaluate(float position, object? initial, object? final)
	{
		if (_frames.Count == 0)
			return initial;
		object? ValueOf(int index)
		{
			var frame = _frames[index];
			if (frame.Expression == null)
				return frame.Value;
			if (frame.Expression.Equals("this.FinalValue", StringComparison.OrdinalIgnoreCase))
				return final ?? initial;
			if (frame.Expression.Equals("this.StartingValue", StringComparison.OrdinalIgnoreCase))
				return initial;
			if (_expressions.TryGetValue(frame, out var compiled))
			{
				try
				{
					return compiled.Evaluate(new ExpressionContext
					{
						Parameters = _parameters,
						StartingValue = initial,
						FinalValue = final ?? initial,
						CurrentValue = () => initial,
					});
				}
				catch (Exception)
				{
					// An error while evaluating keeps the previous frame's value, like an ExpressionAnimation.
				}
			}
			return index > 0 ? ValueOf(index - 1) : initial;
		}

		var first = _frames[0];
		if (position <= first.Key)
		{
			if (first.Key <= 0f || initial == null)
				return ValueOf(0);
			float t = Ease(first, position / first.Key);
			return VectorMath.Lerp(initial, ValueOf(0)!, t, ColorSpace);
		}
		for (int i = 1; i < _frames.Count; i++)
		{
			var next = _frames[i];
			if (position <= next.Key)
			{
				var previous = _frames[i - 1];
				float t = Ease(next, (position - previous.Key) / (next.Key - previous.Key));
				return VectorMath.Lerp(ValueOf(i - 1)!, ValueOf(i)!, t, ColorSpace);
			}
		}
		return ValueOf(_frames.Count - 1);
	}

	static float Ease(KeyFrameAnimation.KeyFrame frame, float t) =>
		frame.Easing == null ? t : frame.Easing.Ease(Math.Max(0f, Math.Min(1f, t)));
}

/// <summary>One started animation: it writes the property from the clock until it ends or is stopped.</summary>
sealed class CompositionAnimationRun
{
	readonly CompositionObject _target;
	readonly string _key;
	readonly string _name;
	readonly int _component;
	readonly bool _degrees;
	readonly CompositionAnimationPlan _plan;
	readonly List<CompositionScopedBatch> _batches = new List<CompositionScopedBatch>();
	AnimationController? _controller;
	object? _initial;
	TimeSpan _elapsed;
	bool _done;
	bool _delayApplied;

	public CompositionAnimationRun(CompositionObject target, string key, string name, int component, bool degrees,
		CompositionAnimationPlan plan, AnimationController? controller)
	{
		_target = target;
		_key = key;
		_name = name;
		_component = component;
		_degrees = degrees;
		_plan = plan;
		_controller = controller;
	}

	/// <summary>An implicit animation: the value before the change and the one the change set.</summary>
	public object? ImplicitStart { get; set; }

	public object? ImplicitFinal { get; set; }

	bool IsImplicit => ImplicitFinal != null;

	public bool Forever => _plan.Forever;

	public TimeSpan Elapsed => _elapsed;

	public CompositionAnimationPlan Plan => _plan;

	public void Start()
	{
		_initial = IsImplicit ? ImplicitStart : _target.ReadChannel(_name, _component, _degrees);
		if (!IsImplicit)
			_initial = _plan.EvaluateInitial(_key, _target, _initial);
		if (_controller != null)
			_controller.Run = this;
		foreach (var batch in _target.Compositor.OpenBatchesFor(this))
		{
			batch.Track(this);
			_batches.Add(batch);
		}
		CompositionClock.Add(this);
		Apply();
	}

	public AnimationController EnsureController()
	{
		if (_controller == null)
		{
			_controller = new AnimationController(_target.Compositor);
			_controller.Run = this;
		}
		return _controller;
	}

	public void Tick(TimeSpan delta)
	{
		if (_done)
			return;
		if (_controller != null)
		{
			if (_controller.IsPaused)
			{
				// A frame that reads a property set follows it while the animation is held at its progress.
				if (_plan.HasExpressions)
					Apply();
				return;
			}
			delta = TimeSpan.FromTicks((long)(delta.Ticks * _controller.PlaybackRate));
		}
		delta = TimeSpan.FromTicks((long)(delta.Ticks * _target.Compositor.GlobalPlaybackRate));
		_elapsed += delta;
		if (_elapsed < TimeSpan.Zero)
			_elapsed = TimeSpan.Zero;
		Apply();
	}

	/// <summary>Moves the run to an elapsed time (the controller's Progress) and writes the value there.</summary>
	public void Seek(TimeSpan elapsed)
	{
		if (_done)
			return;
		_elapsed = elapsed < TimeSpan.Zero ? TimeSpan.Zero : elapsed;
		Apply();
	}

	void Apply()
	{
		var local = _elapsed - _plan.Delay;
		if (local < TimeSpan.Zero)
		{
			if (_plan.DelayBehavior == AnimationDelayBehavior.SetInitialValueBeforeDelay && !_delayApplied)
			{
				_delayApplied = true;
				Write(_plan.Evaluate(_plan.Position(0, 0f), _initial, ImplicitFinal));
			}
			return;
		}
		double length = _plan.Duration.TotalSeconds;
		double seconds = local.TotalSeconds;
		bool finished = length <= 0 || (!_plan.Forever && seconds >= length * _plan.IterationCount);
		long iteration;
		float fraction;
		if (finished)
		{
			iteration = _plan.Forever ? 0 : _plan.IterationCount - 1;
			fraction = 1f;
		}
		else
		{
			iteration = (long)Math.Floor(seconds / length);
			fraction = (float)(seconds / length - iteration);
		}
		Write(_plan.Evaluate(_plan.Position(iteration, fraction), _initial, ImplicitFinal));
		if (finished)
			End(true);
	}

	void Write(object? value)
	{
		if (value == null)
			return;
		_target.WriteChannel(_name, _component, _degrees, value);
	}

	/// <summary>Stops the animation and applies its StopBehavior.</summary>
	public void Stop()
	{
		if (_done)
			return;
		switch (_plan.StopBehavior)
		{
			case AnimationStopBehavior.SetToInitialValue:
				Write(_plan.Evaluate(_plan.Position(0, 0f), _initial, ImplicitFinal));
				break;
			case AnimationStopBehavior.SetToFinalValue:
				Write(_plan.Evaluate(_plan.Position(_plan.Forever ? 0 : _plan.IterationCount - 1, 1f), _initial,
					ImplicitFinal));
				break;
		}
		End(false);
	}

	/// <summary>Another animation took the property over: the value stays where it is.</summary>
	public void Cancel() => End(false);

	void End(bool completed)
	{
		if (_done)
			return;
		_done = true;
		if (completed && IsImplicit)
			_target.WriteChannel(_name, _component, _degrees, ImplicitFinal!);
		CompositionClock.Remove(this);
		_target.RunFinished(_key, this);
		foreach (var batch in _batches)
			batch.Release(this);
		_batches.Clear();
		if (_controller != null && ReferenceEquals(_controller.Run, this))
			_controller.Run = null;
	}
}

/// <summary>Drives the running animations from a dispatcher timer, or by hand in tests (see AnimationClock.Manual).</summary>
static partial class CompositionClock
{
	static readonly List<CompositionAnimationRun> _runs = new List<CompositionAnimationRun>();
	static readonly List<CompositionScopedBatch> _completing = new List<CompositionScopedBatch>();
	static readonly Stopwatch _watch = new Stopwatch();
	static DispatcherTimer? _timer;
	static TimeSpan _last;

	public static void Add(CompositionAnimationRun run)
	{
		if (!_runs.Contains(run))
			_runs.Add(run);
		EnsureTimer();
	}

	public static void Remove(CompositionAnimationRun run) => _runs.Remove(run);

	public static void QueueCompleted(CompositionScopedBatch batch)
	{
		_completing.Add(batch);
		EnsureTimer();
	}

	static void EnsureTimer()
	{
		if (AnimationClock.Manual || _timer != null)
			return;
		_watch.Restart();
		_last = TimeSpan.Zero;
		_timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
		_timer.Tick += (s, e) =>
		{
			if (AnimationClock.Manual)
			{
				_timer?.Stop();
				_timer = null;
				return;
			}
			var now = _watch.Elapsed;
			var delta = now - _last;
			_last = now;
			Advance(delta);
			if (_runs.Count == 0 && _completing.Count == 0 && !HasTickers && !HasCommits)
			{
				_timer?.Stop();
				_timer = null;
			}
		};
		_timer.Start();
	}

	/// <summary>Moves every running animation forward and raises the batches that completed.</summary>
	public static void Advance(TimeSpan delta)
	{
		RunCommits();
		foreach (var run in _runs.ToArray())
			run.Tick(delta);
		AdvanceTickers(delta);
		while (_completing.Count > 0)
		{
			var batch = _completing[0];
			_completing.RemoveAt(0);
			batch.RaiseCompleted();
		}
	}
}
