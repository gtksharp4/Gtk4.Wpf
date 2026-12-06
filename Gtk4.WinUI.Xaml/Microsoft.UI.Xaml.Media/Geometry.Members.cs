using System;
using System.Collections.Generic;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

public partial class Geometry
{

	public static DependencyProperty TransformProperty { get; } = DependencyProperty.Register(
		nameof(Transform), typeof(Transform), typeof(Geometry), new PropertyMetadata(null!));

	/// <summary>The geometry that draws nothing.</summary>
	public static Geometry Empty { get; } = new Geometry();

	/// <summary>The tolerance used when a curve is flattened into lines.</summary>
	public static double StandardFlatteningTolerance => 0.25;

	/// <summary>A transform applied to the shape (about the origin of the geometry's own coordinates).</summary>
	public Transform Transform
	{
		get => (Transform)GetValue(TransformProperty);
		set => SetValue(TransformProperty, value);
	}

	internal void RaiseChanged() => ChangeRelay.Raise(this);

	/// <summary>The WPF geometry that draws this one, with <see cref="Transform"/> applied. A snapshot.</summary>
	internal WpfMedia.Geometry CreatePeerGeometry()
	{
		var geometry = CreateCore();
		var transform = Transform;
		if (transform == null || transform.MatrixCore.IsIdentity)
			return geometry;
		geometry = (WpfMedia.Geometry)geometry.Clone();
		geometry.Transform = transform.Peer;
		return geometry;
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == TransformProperty)
		{
			if (oldValue is Transform old) old.Changed -= ChangeRelay.Notifier(this);
			if (newValue is Transform now) now.Changed += ChangeRelay.Notifier(this);
		}
		RaiseChanged();
	}
}
