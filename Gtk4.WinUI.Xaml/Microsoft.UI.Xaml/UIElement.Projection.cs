using System;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Media3D;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	Projection? _projection;
	Action? _unwatchProjection;

	public static DependencyProperty ProjectionProperty { get; } = DependencyProperty.Register(
		nameof(Projection), typeof(Projection), typeof(UIElement), new PropertyMetadata(null!));

	public static DependencyProperty CacheModeProperty { get; } = DependencyProperty.Register(
		nameof(CacheMode), typeof(CacheMode), typeof(UIElement), new PropertyMetadata(null!));

	/// <summary>A 3D projection drawn on the element. See <see cref="Media.Projection"/> for how it is drawn.</summary>
	public Projection Projection
	{
		get => (Projection)GetValue(ProjectionProperty);
		set => SetValue(ProjectionProperty, value);
	}

	/// <summary>A caching hint; stored, the drawing does not change (see <see cref="BitmapCache"/>).</summary>
	public CacheMode CacheMode
	{
		get => (CacheMode)GetValue(CacheModeProperty);
		set => SetValue(CacheModeProperty, value);
	}

	void ApplyProjectionToPeer(DependencyProperty dp, object? value)
	{
		if (dp != ProjectionProperty)
			return;
		_unwatchProjection?.Invoke();
		_unwatchProjection = null;
		_projection = (Projection?)value;
		if (_projection != null)
			_unwatchProjection = _projection.WatchWeak(this);
		RefreshProjection();
	}

	internal void RefreshProjection()
	{
		if (_transform3D is CompositeTransform3D)
		{
			var (combined3D, combined2D, combinedOrigin) = BuildTransform3D();
			Peer.SetProjection(combined3D, combined2D, combinedOrigin, RenderShiftOf3D());
			return;
		}
		if (_projection == null)
		{
			Peer.SetProjection(null, null, null);
			return;
		}
		var (transform3D, transform2D, origin) = _projection.ToCss();
		Peer.SetProjection(transform3D, transform2D, origin);
	}
}
