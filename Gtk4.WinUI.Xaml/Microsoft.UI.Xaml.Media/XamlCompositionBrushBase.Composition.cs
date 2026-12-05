using System;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

/// <summary>
/// A XAML brush backed by a composition brush: a subclass sets <see cref="CompositionBrush"/> (typically in
/// <c>OnConnected</c>) and the engine paints the shape or element with it, the colour, gradient, surface and mask
/// brushes of <c>Microsoft.UI.Composition</c>. Until one is set, and when it paints nothing, the brush is
/// <see cref="FallbackColor"/>. <c>OnConnected</c> runs when the brush is first used by an element. Fallback:
/// <c>OnDisconnected</c> is never called, as elements do not tell their brush they dropped it, and an element
/// shows a later change of the composition brush at its next repaint (the engine does not watch brushes).
/// </summary>
public partial class XamlCompositionBrushBase
{
	CompositionBrush? _compositionBrush;
	bool _connected;

	/// <summary>The composition brush the engine paints with.</summary>
	protected CompositionBrush CompositionBrush
	{
		get => _compositionBrush!;
		set
		{
			if (ReferenceEquals(_compositionBrush, value))
				return;
			_compositionBrush = value;
			RefreshPeerBrush();
		}
	}

	internal override WpfMedia.Brush? CreatePeerBrush()
	{
		var peer = new CompositionBrushPeer();
		if (!_connected)
		{
			_connected = true;
			UpdatePeerBrush(peer);
			OnConnected();
		}
		return peer;
	}

	internal override void UpdatePeerBrush(WpfMedia.Brush peer) =>
		((CompositionBrushPeer)peer).Set(_compositionBrush, FallbackColor);
}

/// <summary>The engine brush that draws a composition brush into the Cairo context of an element.</summary>
sealed class CompositionBrushPeer : WpfMedia.Brush
{
	CompositionBrush? _brush;
	global::Windows.UI.Color _fallback;

	internal void Set(CompositionBrush? brush, global::Windows.UI.Color fallback)
	{
		_brush = brush;
		_fallback = fallback;
	}

	internal override void ApplyToCairo(Cairo.Context cr, double width, double height)
	{
		if (_brush != null)
		{
			if (Opacity >= 1.0)
			{
				if (CompositionRenderer.TryApplyBrush(cr, _brush, width, height))
					return;
			}
			else
			{
				cr.PushGroup();
				bool applied = CompositionRenderer.TryApplyBrush(cr, _brush, width, height);
				if (applied)
					cr.PaintWithAlpha(Math.Max(0.0, Opacity));
				cr.PopGroupToSource();
				if (applied)
					return;
			}
		}
		cr.SetSourceRGBA(_fallback.R / 255.0, _fallback.G / 255.0, _fallback.B / 255.0,
			_fallback.A / 255.0 * Opacity);
	}
}
