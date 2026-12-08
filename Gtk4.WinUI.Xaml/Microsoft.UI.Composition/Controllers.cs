using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using global::Windows.Foundation;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>Pauses, resumes, scales the speed of and scrubs one running animation.</summary>
public sealed class AnimationController : CompositionObject
{
	float _playbackRate = 1f;


	internal AnimationController(Compositor compositor) : base(compositor)
	{
		Define("Progress", 0f);
	}

	internal CompositionAnimationRun? Run { get; set; }

	internal bool IsPaused { get; private set; }

	/// <summary>The widest playback rate (the 2.7.0 metadata gives no number): <c>float.MaxValue</c>; nothing is clamped.</summary>
	public static float MaxPlaybackRate => float.MaxValue;

	/// <summary>The lowest playback rate (the metadata gives no number): <c>-float.MaxValue</c>; nothing is clamped.</summary>
	public static float MinPlaybackRate => -float.MaxValue;

	public float PlaybackRate
	{
		get => _playbackRate;
		set => _playbackRate = value;
	}

	public AnimationControllerProgressBehavior ProgressBehavior { get; set; }

	/// <summary>
	/// The position in the animation (0 to 1); setting it jumps there, also while paused. It is an animatable property
	/// of the controller: an expression animation can drive it (<c>controller.StartAnimation("Progress", expression)</c>),
	/// as a generated animated visual does to tie its animations to the player's progress. While an expression drives
	/// it, reading it back through an expression gives the value last written, not the running animation's position.
	/// </summary>
	public float Progress
	{
		get
		{
			var run = Run;
			if (run == null)
				return Get<float>("Progress");
			double delay = run.Plan.Delay.TotalSeconds;
			double active = run.Plan.Duration.TotalSeconds * (run.Plan.Forever ? 1 : run.Plan.IterationCount);
			bool included = ProgressBehavior == AnimationControllerProgressBehavior.IncludesDelayTime;
			double total = included ? delay + active : active;
			if (total <= 0)
				return 1f;
			double position = run.Elapsed.TotalSeconds - (included ? 0 : delay);
			return (float)Math.Max(0, Math.Min(1, position / total));
		}
		set => Assign("Progress", Math.Max(0f, Math.Min(1f, value)));
	}

	internal override void OnChanged(string name)
	{
		if (name != "Progress")
			return;
		var run = Run;
		if (run == null)
			return;
		float progress = Math.Max(0f, Math.Min(1f, Get<float>("Progress")));
		double activeSeconds = run.Plan.Duration.TotalSeconds * (run.Plan.Forever ? 1 : run.Plan.IterationCount);
		double seconds = ProgressBehavior == AnimationControllerProgressBehavior.IncludesDelayTime
			? progress * (run.Plan.Delay.TotalSeconds + activeSeconds)
			: run.Plan.Delay.TotalSeconds + progress * activeSeconds;
		run.Seek(TimeSpan.FromSeconds(seconds));
	}

	public void Pause() => IsPaused = true;

	public void Resume() => IsPaused = false;
}

public sealed class CompositionBatchCompletedEventArgs : CompositionObject
{
	internal CompositionBatchCompletedEventArgs(Compositor compositor) : base(compositor)
	{
	}
}

/// <summary>
/// Collects the animations started while it is open. <see cref="Completed"/> is raised, on the animation clock, once
/// <see cref="End"/> was called and every animation started in the scope has ended.
/// </summary>
public sealed class CompositionScopedBatch : CompositionObject
{
	readonly HashSet<object> _pending = new HashSet<object>();
	bool _raised;

	internal CompositionScopedBatch(Compositor compositor, CompositionBatchTypes types) : base(compositor)
	{
		Types = types;
	}

	internal CompositionBatchTypes Types { get; }

	public bool IsActive => !IsEnded && !Suspended;

	public bool IsEnded { get; private set; }

	bool Suspended { get; set; }

	public event TypedEventHandler<object, CompositionBatchCompletedEventArgs>? Completed;

	internal bool Accepts(CompositionAnimationRun run) => Accepts(run.Forever);

	internal bool Accepts(bool forever) =>
		IsActive && (Types & (forever ? CompositionBatchTypes.InfiniteAnimation : CompositionBatchTypes.Animation)) != 0;

	internal void Track(object run) => _pending.Add(run);

	internal void Release(object run)
	{
		_pending.Remove(run);
		Check();
	}

	public void End()
	{
		if (IsEnded)
			return;
		IsEnded = true;
		Compositor.CloseBatch(this);
		Check();
	}

	public void Resume() => Suspended = false;

	public void Suspend() => Suspended = true;

	void Check()
	{
		if (!IsEnded || _pending.Count > 0 || _raised)
			return;
		_raised = true;
		CompositionClock.QueueCompleted(this);
	}

	internal void RaiseCompleted() => Completed?.Invoke(this, new CompositionBatchCompletedEventArgs(Compositor));
}

/// <summary>Named values (scalar, vector, colour, matrix, boolean) an animation can drive.</summary>
public sealed partial class CompositionPropertySet : CompositionObject
{
	internal CompositionPropertySet(Compositor compositor) : base(compositor)
	{
	}

	void Insert(string propertyName, object value)
	{
		if (propertyName == null)
			throw new ArgumentNullException(nameof(propertyName));
		Define(propertyName, value);
		Assign(propertyName, value);
	}

	CompositionGetValueStatus TryGet<T>(string propertyName, out T value)
	{
		value = default!;
		if (propertyName == null || !IsDefined(propertyName))
			return CompositionGetValueStatus.NotFound;
		if (GetBoxed(propertyName) is not T typed)
			return CompositionGetValueStatus.TypeMismatch;
		value = typed;
		return CompositionGetValueStatus.Succeeded;
	}

	public void InsertColor(string propertyName, Color value) => Insert(propertyName, value);

	public void InsertMatrix3x2(string propertyName, Matrix3x2 value) => Insert(propertyName, value);

	public void InsertMatrix4x4(string propertyName, Matrix4x4 value) => Insert(propertyName, value);

	public void InsertQuaternion(string propertyName, Quaternion value) => Insert(propertyName, value);

	public void InsertScalar(string propertyName, float value) => Insert(propertyName, value);

	public void InsertVector2(string propertyName, Vector2 value) => Insert(propertyName, value);

	public void InsertVector3(string propertyName, Vector3 value) => Insert(propertyName, value);

	public void InsertVector4(string propertyName, Vector4 value) => Insert(propertyName, value);

	public void InsertBoolean(string propertyName, bool value) => Insert(propertyName, value);

	public CompositionGetValueStatus TryGetColor(string propertyName, out Color value) => TryGet(propertyName, out value);

	public CompositionGetValueStatus TryGetMatrix3x2(string propertyName, out Matrix3x2 value) =>
		TryGet(propertyName, out value);

	public CompositionGetValueStatus TryGetMatrix4x4(string propertyName, out Matrix4x4 value) =>
		TryGet(propertyName, out value);

	public CompositionGetValueStatus TryGetQuaternion(string propertyName, out Quaternion value) =>
		TryGet(propertyName, out value);

	public CompositionGetValueStatus TryGetScalar(string propertyName, out float value) => TryGet(propertyName, out value);

	public CompositionGetValueStatus TryGetVector2(string propertyName, out Vector2 value) =>
		TryGet(propertyName, out value);

	public CompositionGetValueStatus TryGetVector3(string propertyName, out Vector3 value) =>
		TryGet(propertyName, out value);

	public CompositionGetValueStatus TryGetVector4(string propertyName, out Vector4 value) =>
		TryGet(propertyName, out value);

	public CompositionGetValueStatus TryGetBoolean(string propertyName, out bool value) => TryGet(propertyName, out value);
}

/// <summary>The animations that start when a property changes, by property name.</summary>
public sealed class ImplicitAnimationCollection : CompositionObject,
	IDictionary<string, ICompositionAnimationBase>
{
	readonly Dictionary<string, ICompositionAnimationBase> _items = new Dictionary<string, ICompositionAnimationBase>();

	internal ImplicitAnimationCollection(Compositor compositor) : base(compositor)
	{
	}

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	public ICollection<string> Keys => _items.Keys;

	public ICollection<ICompositionAnimationBase> Values => _items.Values;

	public ICompositionAnimationBase this[string key]
	{
		get => _items[key];
		set => _items[key] = value;
	}

	public void Add(string key, ICompositionAnimationBase value) => _items.Add(key, value);

	public bool ContainsKey(string key) => _items.ContainsKey(key);

	public bool Remove(string key) => _items.Remove(key);

	public bool TryGetValue(string key, out ICompositionAnimationBase value) => _items.TryGetValue(key, out value!);

	public void Add(KeyValuePair<string, ICompositionAnimationBase> item) => _items.Add(item.Key, item.Value);

	public void Clear() => _items.Clear();

	public bool Contains(KeyValuePair<string, ICompositionAnimationBase> item) =>
		_items.TryGetValue(item.Key, out var value) && ReferenceEquals(value, item.Value);

	public void CopyTo(KeyValuePair<string, ICompositionAnimationBase>[] array, int arrayIndex) =>
		((ICollection<KeyValuePair<string, ICompositionAnimationBase>>)_items).CopyTo(array, arrayIndex);

	bool ICollection<KeyValuePair<string, ICompositionAnimationBase>>.Remove(
		KeyValuePair<string, ICompositionAnimationBase> item) => Contains(item) && _items.Remove(item.Key);

	public IEnumerator<KeyValuePair<string, ICompositionAnimationBase>> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
