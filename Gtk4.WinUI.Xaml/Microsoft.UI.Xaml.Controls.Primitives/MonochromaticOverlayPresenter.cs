using System;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// A grid that draws the silhouette of <see cref="SourceElement"/> in <see cref="ReplacementColor"/>: every pixel of the
/// element's rendering takes the colour, keeping its own alpha (times the colour's), so an icon or image becomes a
/// single-colour shape. The element is drawn stretched over the presenter's area, behind the presenter's children and
/// over its <c>Background</c>. With no source, or a fully transparent colour, the presenter is a plain grid.
/// </summary>
public class MonochromaticOverlayPresenter : Grid
{
	public MonochromaticOverlayPresenter()
	{
	}

	public static DependencyProperty ReplacementColorProperty { get; } = DependencyProperty.Register(
		nameof(ReplacementColor), typeof(Color), typeof(MonochromaticOverlayPresenter), new PropertyMetadata(default(Color)));

	public static DependencyProperty SourceElementProperty { get; } = DependencyProperty.Register(
		nameof(SourceElement), typeof(UIElement), typeof(MonochromaticOverlayPresenter), new PropertyMetadata(null!));

	/// <summary>The colour that replaces the colour of every pixel of the source; its alpha scales the source's alpha.</summary>
	public Color ReplacementColor
	{
		get => (Color)GetValue(ReplacementColorProperty);
		set => SetValue(ReplacementColorProperty, value);
	}

	/// <summary>The element whose rendering is drawn in <see cref="ReplacementColor"/>.</summary>
	public UIElement SourceElement
	{
		get => (UIElement)GetValue(SourceElementProperty);
		set => SetValue(SourceElementProperty, value);
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == BackgroundProperty || dp == ReplacementColorProperty || dp == SourceElementProperty)
			UpdateOverlay();
	}

	void UpdateOverlay()
	{
		var panel = (global::System.Windows.Controls.Panel)Peer;
		var background = Background.ToWpf();
		var source = SourceElement;
		var color = ReplacementColor;
		panel.Background = source == null || color.A == 0 ? background : new OverlayBrush(background, source.Peer, color);
	}

	/// <summary>The presenter's background with the silhouette of the source drawn over it.</summary>
	// A tile brush so that the engine paints it from the snapshot of the panel (solid and gradient brushes stay on CSS).
	sealed class OverlayBrush : WpfMedia.TileBrush
	{
		readonly WpfMedia.Brush? _background;
		readonly WpfMedia.VisualBrush _source;
		readonly Color _color;

		internal OverlayBrush(WpfMedia.Brush? background, global::System.Windows.Media.Visual source, Color color)
		{
			_background = background;
			_color = color;
			_source = new WpfMedia.VisualBrush(source);
			_source.Changed += (s, e) => OnChanged();
		}

		internal override void ApplyToCairo(Cairo.Context cr, double width, double height)
		{
			int w = (int)Math.Ceiling(width), h = (int)Math.Ceiling(height);
			cr.PushGroup();
			if (_background != null)
			{
				_background.ApplyToCairo(cr, width, height);
				cr.Paint();
			}
			if (w > 0 && h > 0)
			{
				using var pixels = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
				using (var inner = new Cairo.Context(pixels))
				{
					_source.ApplyToCairo(inner, w, h);
					inner.Paint();
				}
				cr.SetSourceRGBA(_color.R / 255.0, _color.G / 255.0, _color.B / 255.0, _color.A / 255.0 * Opacity);
				cr.MaskSurface(pixels, 0, 0);
			}
			cr.PopGroupToSource();
		}
	}
}
