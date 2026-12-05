using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>An animation a visual can start: a single animation or a group of them.</summary>
public interface ICompositionAnimationBase
{
}

/// <summary>Base of the animations. The parameters are stored for expression key frames.</summary>
public partial class CompositionAnimation : CompositionObject, ICompositionAnimationBase
{
	readonly Dictionary<string, object?> _parameters = new Dictionary<string, object?>();

	internal CompositionAnimation(Compositor compositor) : base(compositor)
	{
	}

	/// <summary>The property the animation drives when it starts through an implicit animation or a group.</summary>
	public string Target { get; set; } = string.Empty;

	internal object? Parameter(string key) => _parameters.TryGetValue(key, out var value) ? value : null;

	public void ClearAllParameters() => _parameters.Clear();

	public void ClearParameter(string key) => _parameters.Remove(key);

	public void SetColorParameter(string key, Color value) => _parameters[key] = value;

	public void SetMatrix3x2Parameter(string key, Matrix3x2 value) => _parameters[key] = value;

	public void SetMatrix4x4Parameter(string key, Matrix4x4 value) => _parameters[key] = value;

	public void SetQuaternionParameter(string key, Quaternion value) => _parameters[key] = value;

	public void SetReferenceParameter(string key, CompositionObject compositionObject) => _parameters[key] = compositionObject;

	public void SetScalarParameter(string key, float value) => _parameters[key] = value;

	public void SetVector2Parameter(string key, Vector2 value) => _parameters[key] = value;

	public void SetVector3Parameter(string key, Vector3 value) => _parameters[key] = value;

	public void SetVector4Parameter(string key, Vector4 value) => _parameters[key] = value;

	public void SetBooleanParameter(string key, bool value) => _parameters[key] = value;
}

/// <summary>Animations started together; each one names its property in <see cref="CompositionAnimation.Target"/>.</summary>
public sealed class CompositionAnimationGroup : CompositionObject, ICompositionAnimationBase,
	IEnumerable<CompositionAnimation>
{
	readonly List<CompositionAnimation> _animations = new List<CompositionAnimation>();

	internal CompositionAnimationGroup(Compositor compositor) : base(compositor)
	{
	}

	internal IReadOnlyList<CompositionAnimation> Animations => _animations;

	public int Count => _animations.Count;

	public void Add(CompositionAnimation value)
	{
		if (value == null)
			throw new ArgumentNullException(nameof(value));
		_animations.Add(value);
	}

	public void Remove(CompositionAnimation value) => _animations.Remove(value);

	public void RemoveAll() => _animations.Clear();

	public IEnumerator<CompositionAnimation> GetEnumerator() => _animations.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Animates a property through key frames at normalized progress keys (0 to 1). The animation is read when it
/// starts: later edits do not reach a running animation. Expression key frames understand
/// <c>this.StartingValue</c> and <c>this.FinalValue</c> only (the value of an implicit animation's property before
/// and after the change); any other expression holds the value of the key frame before it.
/// </summary>
public class KeyFrameAnimation : CompositionAnimation
{
	internal readonly List<KeyFrame> Frames = new List<KeyFrame>();

	internal KeyFrameAnimation(Compositor compositor) : base(compositor)
	{
	}

	internal sealed class KeyFrame
	{
		public float Key;
		public object? Value;
		public string? Expression;
		public CompositionEasingFunction? Easing;
	}

	public AnimationDelayBehavior DelayBehavior { get; set; }

	public TimeSpan DelayTime { get; set; }

	public AnimationDirection Direction { get; set; }

	public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(1);

	public AnimationIterationBehavior IterationBehavior { get; set; }

	public int IterationCount { get; set; } = 1;

	public int KeyFrameCount => Frames.Count;

	public AnimationStopBehavior StopBehavior { get; set; }

	public void InsertExpressionKeyFrame(float normalizedProgressKey, string value) =>
		InsertExpressionKeyFrame(normalizedProgressKey, value, null!);

	public void InsertExpressionKeyFrame(float normalizedProgressKey, string value, CompositionEasingFunction easingFunction)
	{
		if (value == null)
			throw new ArgumentNullException(nameof(value));
		Insert(new KeyFrame { Key = normalizedProgressKey, Expression = value.Trim(), Easing = easingFunction });
	}

	internal void InsertValue(float key, object value, CompositionEasingFunction? easing)
	{
		if (key < 0f || key > 1f)
			throw new ArgumentOutOfRangeException(nameof(key), "A key frame key lies between 0 and 1.");
		Insert(new KeyFrame { Key = key, Value = value, Easing = easing });
	}

	void Insert(KeyFrame frame)
	{
		// A key frame at an existing key replaces it; the others stay ordered by key.
		int index = Frames.FindIndex(f => f.Key == frame.Key);
		if (index >= 0)
		{
			Frames[index] = frame;
			return;
		}
		index = Frames.FindIndex(f => f.Key > frame.Key);
		if (index < 0)
			Frames.Add(frame);
		else
			Frames.Insert(index, frame);
	}

	internal CompositionAnimationPlan CreatePlan() => new CompositionAnimationPlan(this);

	/// <summary>The type of the values the animation produces.</summary>
	internal virtual Type ValueType => typeof(object);
}

public sealed class ScalarKeyFrameAnimation : KeyFrameAnimation
{
	internal override Type ValueType => typeof(float);

	internal ScalarKeyFrameAnimation(Compositor compositor) : base(compositor)
	{
	}

	public void InsertKeyFrame(float normalizedProgressKey, float value) =>
		InsertValue(normalizedProgressKey, value, null);

	public void InsertKeyFrame(float normalizedProgressKey, float value, CompositionEasingFunction easingFunction) =>
		InsertValue(normalizedProgressKey, value, easingFunction);
}

public sealed class Vector2KeyFrameAnimation : KeyFrameAnimation
{
	internal override Type ValueType => typeof(Vector2);

	internal Vector2KeyFrameAnimation(Compositor compositor) : base(compositor)
	{
	}

	public void InsertKeyFrame(float normalizedProgressKey, Vector2 value) =>
		InsertValue(normalizedProgressKey, value, null);

	public void InsertKeyFrame(float normalizedProgressKey, Vector2 value, CompositionEasingFunction easingFunction) =>
		InsertValue(normalizedProgressKey, value, easingFunction);
}

public sealed class Vector3KeyFrameAnimation : KeyFrameAnimation
{
	internal override Type ValueType => typeof(Vector3);

	internal Vector3KeyFrameAnimation(Compositor compositor) : base(compositor)
	{
	}

	public void InsertKeyFrame(float normalizedProgressKey, Vector3 value) =>
		InsertValue(normalizedProgressKey, value, null);

	public void InsertKeyFrame(float normalizedProgressKey, Vector3 value, CompositionEasingFunction easingFunction) =>
		InsertValue(normalizedProgressKey, value, easingFunction);
}

public sealed class ColorKeyFrameAnimation : KeyFrameAnimation
{
	internal override Type ValueType => typeof(Color);

	internal ColorKeyFrameAnimation(Compositor compositor) : base(compositor)
	{
	}

	public CompositionColorSpace InterpolationColorSpace { get; set; }

	public void InsertKeyFrame(float normalizedProgressKey, Color value) =>
		InsertValue(normalizedProgressKey, value, null);

	public void InsertKeyFrame(float normalizedProgressKey, Color value, CompositionEasingFunction easingFunction) =>
		InsertValue(normalizedProgressKey, value, easingFunction);
}
