using System.Windows.Media;

namespace System.Windows;

public abstract partial class UIElement
{
	string? _projection3D;
	string? _projection2D;
	string? _projectionOrigin;
	Point _projectionRenderShift;
	bool _projectionRealizeHooked;

	/// <summary>
	/// Sets a 3D projection as two CSS <c>transform</c> function lists and the <c>transform-origin</c> the widget draws
	/// with: <paramref name="transform3D"/> (GTK's <c>perspective()</c>, <c>rotateX/Y/Z()</c>, <c>translate3d()</c>,
	/// <c>matrix3d()</c>) and <paramref name="transform2D"/>, the same projection without perspective, which is what a
	/// window with the Cairo renderer draws (it skips 3D nodes). The projection is applied after the 2D
	/// <see cref="RenderTransform"/>, about its own origin, which then also is the origin of the render transform.
	/// Null clears it. <paramref name="renderShift"/> moves the pivot of the 2D render transform from the projection
	/// origin to another point (the offset in pixels, from the projection origin to the render origin).
	/// </summary>
	internal void SetProjection(string? transform3D, string? transform2D, string? origin, Point renderShift = default)
	{
		if (_projection3D == transform3D && _projection2D == transform2D && _projectionOrigin == origin
			&& _projectionRenderShift == renderShift)
			return;
		_projection3D = transform3D;
		_projection2D = transform2D;
		_projectionOrigin = origin;
		_projectionRenderShift = renderShift;
		if (IsWidgetCreated)
		{
			ApplyRenderTransform(_widget!);
			// A changed CSS transform takes effect at the next allocation; an idle widget would keep the old one.
			_widget!.QueueAllocate();
		}
	}

	/// <summary>The CSS rule that draws the projection after the 2D transform; null when there is no projection.</summary>
	string? BuildProjectionCss(Gtk.Widget widget, string selector, Transform? transform)
	{
		if (_projection3D == null)
			return null;
		if (!_projectionRealizeHooked)
		{
			_projectionRealizeHooked = true;
			widget.Realized += (s, e) => ApplyRenderTransform(widget);
		}
		string projection = RendererCapabilities.DrawsThreeD(widget) == true ? _projection3D : _projection2D ?? "none";
		var m = transform?.Value ?? Matrix.Identity;
		string render = m.IsIdentity ? "none" : AffineCss.Functions(m.M11, m.M12, m.M21, m.M22, m.OffsetX, m.OffsetY);
		if (render != "none" && (_projectionRenderShift.X != 0 || _projectionRenderShift.Y != 0))
		{
			var d = _projectionRenderShift;
			render = $"translate({AffineCss.N(d.X)}px, {AffineCss.N(d.Y)}px) {render} "
				+ $"translate({AffineCss.N(-d.X)}px, {AffineCss.N(-d.Y)}px)";
		}
		string list = render == "none" ? projection : projection == "none" ? render : projection + " " + render;
		return $"{selector} {{ transform: {list}; transform-origin: {_projectionOrigin ?? "50% 50%"}; }}";
	}

}
