using System.Collections.Generic;
using Windows.Graphics.Effects;

// Stand-ins for the Win2D effect classes (Microsoft.Graphics.Canvas.Effects): the layer reads an effect graph by type
// name and property, so a class of the same shape works as the real one does.
namespace Microsoft.Graphics.Canvas.Effects
{
	public struct Matrix5x4
	{
		public float M11, M12, M13, M14, M21, M22, M23, M24, M31, M32, M33, M34, M41, M42, M43, M44, M51, M52, M53, M54;
	}

	public enum BlendEffectMode
	{
		Multiply, Screen, Darken, Lighten, Dissolve, ColorBurn, LinearBurn, DarkerColor, LighterColor, ColorDodge,
		LinearDodge, Overlay, SoftLight, HardLight, VividLight, LinearLight, PinLight, HardMix, Difference, Exclusion,
		Hue, Saturation, Color, Luminosity, Subtract, Division,
	}

	public enum CanvasComposite
	{
		SourceOver, DestinationOver, SourceIn, DestinationIn, SourceOut, DestinationOut, SourceAtop, DestinationAtop,
		Xor, Add, Copy, BoundedCopy, MaskInvert,
	}

	public enum EffectBorderMode
	{
		Soft, Hard,
	}

	public sealed class GaussianBlurEffect : IGraphicsEffect
	{
		public string Name { get; set; } = string.Empty;

		public IGraphicsEffectSource Source { get; set; } = null!;

		public float BlurAmount { get; set; } = 3f;

		public EffectBorderMode BorderMode { get; set; }
	}

	public sealed class ColorMatrixEffect : IGraphicsEffect
	{
		public string Name { get; set; } = string.Empty;

		public IGraphicsEffectSource Source { get; set; } = null!;

		public Matrix5x4 ColorMatrix { get; set; } = new Matrix5x4 { M11 = 1, M22 = 1, M33 = 1, M44 = 1 };
	}

	public sealed class SaturationEffect : IGraphicsEffect
	{
		public string Name { get; set; } = string.Empty;

		public IGraphicsEffectSource Source { get; set; } = null!;

		public float Saturation { get; set; } = 0.5f;
	}

	public sealed class OpacityEffect : IGraphicsEffect
	{
		public string Name { get; set; } = string.Empty;

		public IGraphicsEffectSource Source { get; set; } = null!;

		public float Opacity { get; set; } = 1f;
	}

	public sealed class TintEffect : IGraphicsEffect
	{
		public string Name { get; set; } = string.Empty;

		public IGraphicsEffectSource Source { get; set; } = null!;

		public global::Windows.UI.Color Color { get; set; } = global::Windows.UI.Color.FromArgb(255, 255, 255, 255);
	}

	public sealed class BlendEffect : IGraphicsEffect
	{
		public string Name { get; set; } = string.Empty;

		public IGraphicsEffectSource Background { get; set; } = null!;

		public IGraphicsEffectSource Foreground { get; set; } = null!;

		public BlendEffectMode Mode { get; set; }
	}

	public sealed class CompositeEffect : IGraphicsEffect
	{
		public string Name { get; set; } = string.Empty;

		public IList<IGraphicsEffectSource> Sources { get; } = new List<IGraphicsEffectSource>();

		public CanvasComposite Mode { get; set; }
	}

	public sealed class ArithmeticCompositeEffect : IGraphicsEffect
	{
		public string Name { get; set; } = string.Empty;

		public IGraphicsEffectSource Source1 { get; set; } = null!;

		public IGraphicsEffectSource Source2 { get; set; } = null!;

		public float MultiplyAmount { get; set; } = 1f;

		public float Source1Amount { get; set; }

		public float Source2Amount { get; set; }

		public float Offset { get; set; }
	}

	public sealed class ColorSourceEffect : IGraphicsEffect
	{
		public string Name { get; set; } = string.Empty;

		public global::Windows.UI.Color Color { get; set; } = global::Windows.UI.Color.FromArgb(255, 255, 255, 255);
	}

	public sealed class GrayscaleEffect : IGraphicsEffect
	{
		public string Name { get; set; } = string.Empty;

		public IGraphicsEffectSource Source { get; set; } = null!;
	}

	public sealed class EmbossEffect : IGraphicsEffect
	{
		public string Name { get; set; } = string.Empty;

		public IGraphicsEffectSource Source { get; set; } = null!;
	}
}
