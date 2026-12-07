using System;

namespace Microsoft.UI.Composition;

public partial class CompositionObject
{
	/// <summary>
	/// Starts <paramref name="animation"/> on the property <paramref name="propertyName"/> of any
	/// <see cref="IAnimationObject"/>: the object says through <see cref="IAnimationObject.PopulatePropertyInfo"/> which
	/// Composition object and property it resolves to, and that one is animated. Throws <see cref="ArgumentException"/>
	/// for a property the object cannot be written through.
	/// </summary>
	public static void StartAnimationWithIAnimationObject(IAnimationObject target, string propertyName,
		CompositionAnimation animation)
	{
		if (target == null)
			throw new ArgumentNullException(nameof(target));
		if (propertyName == null)
			throw new ArgumentNullException(nameof(propertyName));
		if (animation == null)
			throw new ArgumentNullException(nameof(animation));
		var info = animation.Compositor.CreateAnimationPropertyInfo();
		target.PopulatePropertyInfo(propertyName, info);
		var resolved = info.GetResolvedCompositionObject();
		if (resolved == null || (info.AccessMode & AnimationPropertyAccessMode.WriteOnly) == 0)
			throw new ArgumentException("The property '" + propertyName + "' cannot be animated.", nameof(propertyName));
		resolved.StartAnimation(info.GetResolvedCompositionObjectProperty(), animation);
	}

	/// <summary>Starts every animation of the group on the property its <c>Target</c> names, as above.</summary>
	public static void StartAnimationGroupWithIAnimationObject(IAnimationObject target, ICompositionAnimationBase animation)
	{
		if (target == null)
			throw new ArgumentNullException(nameof(target));
		if (animation == null)
			throw new ArgumentNullException(nameof(animation));
		if (animation is CompositionAnimationGroup group)
		{
			foreach (var member in group.Animations)
				if (!string.IsNullOrEmpty(member.Target))
					StartAnimationWithIAnimationObject(target, member.Target, member);
		}
		else if (animation is CompositionAnimation single && !string.IsNullOrEmpty(single.Target))
		{
			StartAnimationWithIAnimationObject(target, single.Target, single);
		}
	}
}
