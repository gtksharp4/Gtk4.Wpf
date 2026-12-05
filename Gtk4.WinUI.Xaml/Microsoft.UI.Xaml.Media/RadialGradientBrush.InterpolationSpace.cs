using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Composition;
using Color = global::Windows.UI.Color;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

public partial class RadialGradientBrush
{
	/// <summary>Sub-stops per gradient segment when the colours blend in a space other than sRGB.</summary>
	const int StepsPerSegment = 16;

	public static DependencyProperty InterpolationSpaceProperty { get; } = DependencyProperty.Register(
		nameof(InterpolationSpace), typeof(CompositionColorSpace), typeof(RadialGradientBrush),
		new PropertyMetadata(CompositionColorSpace.Auto));

	/// <summary>
	/// The colour space the stops blend in. Auto and Rgb blend in sRGB; Hsl, HslLinear and RgbLinear are drawn by
	/// blending each gradient segment in that space into 16 sRGB sub-stops (a close approximation, not exact).
	/// </summary>
	public CompositionColorSpace InterpolationSpace
	{
		get => (CompositionColorSpace)GetValue(InterpolationSpaceProperty);
		set => SetValue(InterpolationSpaceProperty, value);
	}

	void CopyStopsInSpace(WpfMedia.RadialGradientBrush peer)
	{
		var space = InterpolationSpace;
		if (space == CompositionColorSpace.Auto || space == CompositionColorSpace.Rgb || _stops.Count < 2)
		{
			GradientBrush.CopyStops(_stops, peer);
			return;
		}
		var ordered = _stops.OrderBy(s => s.Offset).ToList();
		peer.GradientStops.Clear();
		for (int i = 0; i < ordered.Count; i++)
		{
			peer.GradientStops.Add(new WpfMedia.GradientStop(ordered[i].Color.ToWpf(), ordered[i].Offset));
			if (i + 1 == ordered.Count)
				break;
			var from = ordered[i];
			var to = ordered[i + 1];
			for (int step = 1; step < StepsPerSegment; step++)
			{
				float t = step / (float)StepsPerSegment;
				var color = (Color)VectorMath.Lerp(from.Color, to.Color, t, space);
				peer.GradientStops.Add(new WpfMedia.GradientStop(color.ToWpf(),
					from.Offset + (to.Offset - from.Offset) * t));
			}
		}
	}
}
