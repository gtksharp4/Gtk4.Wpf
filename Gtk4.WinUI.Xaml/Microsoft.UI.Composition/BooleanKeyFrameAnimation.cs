using System;

namespace Microsoft.UI.Composition;

/// <summary>
/// Animates a bool property (such as <c>Visual.IsVisible</c>) through key frames. A bool does not blend: the value
/// of a key frame holds until the next key frame is reached.
/// </summary>
public sealed class BooleanKeyFrameAnimation : KeyFrameAnimation
{
	internal override Type ValueType => typeof(bool);

	internal BooleanKeyFrameAnimation(Compositor compositor) : base(compositor)
	{
	}

	public void InsertKeyFrame(float normalizedProgressKey, bool value) =>
		InsertValue(normalizedProgressKey, value, null);
}

public sealed partial class Compositor
{
	public BooleanKeyFrameAnimation CreateBooleanKeyFrameAnimation() => new BooleanKeyFrameAnimation(this);
}

public sealed partial class CompositionPropertySet
{
	/// <summary>The value of an inserted property, whatever its type; false when there is none.</summary>
	internal bool TryGetBoxed(string propertyName, out object value)
	{
		value = null!;
		if (!IsDefined(propertyName))
			return false;
		value = GetBoxed(propertyName)!;
		return value != null;
	}
}
