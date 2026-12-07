using System;
using global::Microsoft.UI.Composition;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

/// <summary>
/// The Transform and RelativeTransform of a brush. They reach the engine's brush; its painter applies
/// RelativeTransform to an <see cref="ImageBrush"/> (the tile brushes) and ignores both on the other brushes.
/// </summary>
public partial class Brush
{
	public static DependencyProperty TransformProperty { get; } = DependencyProperty.Register(
		nameof(Transform), typeof(Transform), typeof(Brush), new PropertyMetadata(null!));

	public static DependencyProperty RelativeTransformProperty { get; } = DependencyProperty.Register(
		nameof(RelativeTransform), typeof(Transform), typeof(Brush), new PropertyMetadata(null!));

	Transform? _watchedTransform;
	Transform? _watchedRelative;

	public Transform Transform
	{
		get => (Transform)GetValue(TransformProperty);
		set => SetValue(TransformProperty, value);
	}

	public Transform RelativeTransform
	{
		get => (Transform)GetValue(RelativeTransformProperty);
		set => SetValue(RelativeTransformProperty, value);
	}

	/// <summary>
	/// A brush has no composition object in the layer, so none of its properties can be animated through composition:
	/// the access mode is None.
	/// </summary>
	public void PopulatePropertyInfo(string propertyName, AnimationPropertyInfo propertyInfo)
	{
		if (propertyName == null) throw new ArgumentNullException(nameof(propertyName));
		if (propertyInfo == null) throw new ArgumentNullException(nameof(propertyInfo));
		propertyInfo.AccessMode = AnimationPropertyAccessMode.None;
	}

	void ApplyTransforms(WpfMedia.Brush peer)
	{
		Follow(ref _watchedTransform, Transform);
		Follow(ref _watchedRelative, RelativeTransform);
		if (peer.IsFrozen)
			return;
		peer.Transform = Transform?.Peer ?? WpfMedia.Transform.Identity;
		peer.RelativeTransform = RelativeTransform?.Peer ?? WpfMedia.Transform.Identity;
	}

	void Follow(ref Transform? watched, Transform? current)
	{
		if (ReferenceEquals(watched, current))
			return;
		if (watched != null)
			watched.Changed -= RefreshPeerBrush;
		watched = current;
		if (current != null)
			current.Changed += RefreshPeerBrush;
	}
}
