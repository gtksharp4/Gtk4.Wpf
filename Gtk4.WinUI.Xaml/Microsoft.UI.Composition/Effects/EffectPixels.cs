using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>Premultiplied RGBA, floats from 0 to 1 (a lighting result may exceed 1 until it is written out).</summary>
sealed class FloatImage
{
	public FloatImage(int width, int height)
	{
		Width = width;
		Height = height;
		Pixels = new float[width * height * 4];
	}

	public int Width { get; }

	public int Height { get; }

	public float[] Pixels { get; }

	public static FloatImage FromCairo(Cairo.ImageSurface surface)
	{
		surface.Flush();
		var image = new FloatImage(surface.Width, surface.Height);
		var row = new byte[surface.Width * 4];
		for (int y = 0; y < image.Height; y++)
		{
			Marshal.Copy(surface.DataPtr + y * surface.Stride, row, 0, row.Length);
			for (int x = 0; x < image.Width; x++)
			{
				int i = (y * image.Width + x) * 4;
				image.Pixels[i] = row[x * 4 + 2] / 255f;
				image.Pixels[i + 1] = row[x * 4 + 1] / 255f;
				image.Pixels[i + 2] = row[x * 4] / 255f;
				image.Pixels[i + 3] = row[x * 4 + 3] / 255f;
			}
		}
		return image;
	}

	/// <summary>Writes the pixels into a new Cairo image; the colour is clamped to its alpha.</summary>
	public Cairo.ImageSurface ToCairo()
	{
		var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, Width, Height);
		var row = new byte[Width * 4];
		for (int y = 0; y < Height; y++)
		{
			for (int x = 0; x < Width; x++)
			{
				int i = (y * Width + x) * 4;
				float a = Clamp(Pixels[i + 3]);
				row[x * 4] = Byte(Math.Min(Pixels[i + 2], a));
				row[x * 4 + 1] = Byte(Math.Min(Pixels[i + 1], a));
				row[x * 4 + 2] = Byte(Math.Min(Pixels[i], a));
				row[x * 4 + 3] = Byte(a);
			}
			Marshal.Copy(row, 0, surface.DataPtr + y * surface.Stride, row.Length);
		}
		surface.MarkDirty();
		return surface;
	}

	static float Clamp(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

	static byte Byte(float v) => (byte)Math.Round(Math.Max(0f, Math.Min(1f, v)) * 255f);

	public FloatImage Clone()
	{
		var copy = new FloatImage(Width, Height);
		Array.Copy(Pixels, copy.Pixels, Pixels.Length);
		return copy;
	}
}

/// <summary>What an effect evaluation needs from the renderer.</summary>
sealed class EffectContext
{
	public EffectContext(int width, int height)
	{
		Width = width;
		Height = height;
	}

	public int Width { get; }

	public int Height { get; }

	/// <summary>The image of a named source parameter; null when it has none.</summary>
	public Func<string, FloatImage?> Source { get; set; } = _ => null;

	/// <summary>The value an animation or the brush's property set gives a property, or null for the effect's own.</summary>
	public Func<EffectNode, string, object?> Override { get; set; } = (_, __) => null;

	/// <summary>The lights that apply to the visual being drawn.</summary>
	public IReadOnlyList<LightSnapshot> Lights { get; set; } = Array.Empty<LightSnapshot>();
}

/// <summary>Evaluates an effect graph over images the size of the painted area.</summary>
static class EffectEvaluator
{
	public static FloatImage Evaluate(EffectInput input, EffectContext context)
	{
		var cache = new Dictionary<EffectNode, FloatImage>();
		return Input(input, context, cache);
	}

	static FloatImage Input(EffectInput input, EffectContext context, Dictionary<EffectNode, FloatImage> cache)
	{
		if (input.Parameter != null)
			return context.Source(input.Parameter)?.Clone() ?? new FloatImage(context.Width, context.Height);
		var node = input.Node!;
		if (cache.TryGetValue(node, out var shared))
			return shared.Clone();
		var result = Node(node, context, cache);
		cache[node] = result;
		return result.Clone();
	}

	static float Float(EffectNode node, EffectContext context, string name) =>
		context.Override(node, name) is float f ? f : (float)node.Values[name];

	static FloatImage Node(EffectNode node, EffectContext context, Dictionary<EffectNode, FloatImage> cache)
	{
		int w = context.Width, h = context.Height;
		switch (node.Kind)
		{
			case EffectKind.ColorSource:
			{
				var color = context.Override(node, "Color") is Color c ? c : (Color)node.Values["Color"];
				var image = new FloatImage(w, h);
				float a = color.A / 255f;
				for (int i = 0; i < image.Pixels.Length; i += 4)
				{
					image.Pixels[i] = color.R / 255f * a;
					image.Pixels[i + 1] = color.G / 255f * a;
					image.Pixels[i + 2] = color.B / 255f * a;
					image.Pixels[i + 3] = a;
				}
				return image;
			}
			case EffectKind.SceneLighting:
				return Lighting(node, context, cache);
			case EffectKind.Blend:
				return Blend(Input(node.Inputs[0], context, cache), Input(node.Inputs[1], context, cache),
					(string)node.Values["Mode"]);
			case EffectKind.Composite:
			{
				string mode = context.Override(node, "Mode") as string ?? (string)node.Values["Mode"];
				if (node.Inputs.Count == 0)
					return new FloatImage(w, h);
				var result = Input(node.Inputs[0], context, cache);
				for (int i = 1; i < node.Inputs.Count; i++)
					result = PorterDuff(result, Input(node.Inputs[i], context, cache), mode);
				return result;
			}
			case EffectKind.ArithmeticComposite:
				return Arithmetic(Input(node.Inputs[0], context, cache), Input(node.Inputs[1], context, cache),
					Float(node, context, "MultiplyAmount"), Float(node, context, "Source1Amount"),
					Float(node, context, "Source2Amount"), Float(node, context, "Offset"));
		}
		var source = Input(node.Inputs[0], context, cache);
		switch (node.Kind)
		{
			case EffectKind.GaussianBlur:
				Blur(source, Float(node, context, "BlurAmount"),
					(context.Override(node, "BorderMode") as string ?? (string)node.Values["BorderMode"]) == "Hard");
				return source;
			case EffectKind.ColorMatrix:
				ApplyMatrix(source, context.Override(node, "ColorMatrix") as float[] ?? (float[])node.Values["ColorMatrix"]);
				return source;
			case EffectKind.Saturation:
				Saturate(source, Float(node, context, "Saturation"));
				return source;
			case EffectKind.Opacity:
			{
				float opacity = Float(node, context, "Opacity");
				for (int i = 0; i < source.Pixels.Length; i++)
					source.Pixels[i] *= opacity;
				return source;
			}
			case EffectKind.Tint:
			{
				var tint = context.Override(node, "Color") is Color c ? c : (Color)node.Values["Color"];
				Tint(source, tint);
				return source;
			}
			case EffectKind.Grayscale:
				ApplyMatrix(source, new float[]
				{
					0.299f, 0.299f, 0.299f, 0, 0.587f, 0.587f, 0.587f, 0, 0.114f, 0.114f, 0.114f, 0, 0, 0, 0, 1, 0, 0, 0, 0,
				});
				return source;
			case EffectKind.Sepia:
			{
				float t = Math.Max(0f, Math.Min(1f, Float(node, context, "Intensity")));
				float[] sepia =
				{
					0.393f, 0.349f, 0.272f, 0, 0.769f, 0.686f, 0.534f, 0, 0.189f, 0.168f, 0.131f, 0, 0, 0, 0, 1, 0, 0, 0, 0,
				};
				var matrix = new float[20];
				var identity = EffectGraph.Identity5x4();
				for (int i = 0; i < 20; i++)
					matrix[i] = identity[i] * (1 - t) + sepia[i] * t;
				ApplyMatrix(source, matrix);
				return source;
			}
			case EffectKind.LuminanceToAlpha:
			{
				for (int i = 0; i < source.Pixels.Length; i += 4)
				{
					float a = source.Pixels[i + 3];
					float luma = a <= 0 ? 0 : (0.2125f * source.Pixels[i] + 0.7154f * source.Pixels[i + 1]
						+ 0.0721f * source.Pixels[i + 2]) / a;
					source.Pixels[i] = source.Pixels[i + 1] = source.Pixels[i + 2] = 0;
					source.Pixels[i + 3] = luma * a;
				}
				return source;
			}
			default:
				throw new NotSupportedException("The effect " + node.Kind + " cannot be drawn.");
		}
	}

	// ---- blur ------------------------------------------------------------------------------------------------

	/// <summary>
	/// A Gaussian of the given standard deviation; the area outside the image counts as transparent (the image is padded
	/// by three deviations, blurred and cropped, so the edge is the half of its value a true Gaussian gives).
	/// </summary>
	public static void Blur(FloatImage image, double sigma, bool hardBorder = false)
	{
		if (sigma <= 0)
			return;
		int pad = (int)Math.Ceiling(sigma * 3) + 1;
		long pw = (long)image.Width + 2 * pad, ph = (long)image.Height + 2 * pad;
		if (pw > 8192 || ph > 8192)
			pad = 0;
		int w = image.Width + 2 * pad, h = image.Height + 2 * pad;
		var channel = new float[w * h];
		for (int c = 0; c < 4; c++)
		{
			Array.Clear(channel, 0, channel.Length);
			for (int y = 0; y < image.Height; y++)
				for (int x = 0; x < image.Width; x++)
					channel[(y + pad) * w + x + pad] = image.Pixels[(y * image.Width + x) * 4 + c];
			if (hardBorder)
				ExtendEdges(channel, image.Width, image.Height, pad);
			ShadowBlur.Gaussian(channel, w, h, sigma);
			for (int y = 0; y < image.Height; y++)
				for (int x = 0; x < image.Width; x++)
					image.Pixels[(y * image.Width + x) * 4 + c] = channel[(y + pad) * w + x + pad];
		}
	}

	/// <summary>Fills the padding around the image with the nearest edge pixel (the hard border mode).</summary>
	static void ExtendEdges(float[] channel, int width, int height, int pad)
	{
		if (pad <= 0 || width <= 0 || height <= 0)
			return;
		int w = width + 2 * pad;
		for (int y = 0; y < height + 2 * pad; y++)
		{
			int sy = Math.Max(0, Math.Min(height - 1, y - pad)) + pad;
			for (int x = 0; x < w; x++)
			{
				int sx = Math.Max(0, Math.Min(width - 1, x - pad)) + pad;
				if (sy != y || sx != x)
					channel[y * w + x] = channel[sy * w + sx];
			}
		}
	}

	// ---- colour ----------------------------------------------------------------------------------------------

	static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

	/// <summary>
	/// A 5x4 colour matrix, row vector convention as in Direct2D: the straight colour (r g b a 1) times the matrix.
	/// </summary>
	public static void ApplyMatrix(FloatImage image, float[] m)
	{
		var p = image.Pixels;
		for (int i = 0; i < p.Length; i += 4)
		{
			float a = p[i + 3];
			float r = 0, g = 0, b = 0;
			if (a > 0)
			{
				r = p[i] / a;
				g = p[i + 1] / a;
				b = p[i + 2] / a;
			}
			float nr = r * m[0] + g * m[4] + b * m[8] + a * m[12] + m[16];
			float ng = r * m[1] + g * m[5] + b * m[9] + a * m[13] + m[17];
			float nb = r * m[2] + g * m[6] + b * m[10] + a * m[14] + m[18];
			float na = Clamp01(r * m[3] + g * m[7] + b * m[11] + a * m[15] + m[19]);
			p[i] = Clamp01(nr) * na;
			p[i + 1] = Clamp01(ng) * na;
			p[i + 2] = Clamp01(nb) * na;
			p[i + 3] = na;
		}
	}

	/// <summary>0 is the luminance grey of the image, 1 the image itself; the values between are the mix of both.</summary>
	static void Saturate(FloatImage image, float saturation)
	{
		float s = Clamp01(saturation);
		var p = image.Pixels;
		for (int i = 0; i < p.Length; i += 4)
		{
			float luma = 0.2126f * p[i] + 0.7152f * p[i + 1] + 0.0722f * p[i + 2];
			p[i] = luma + (p[i] - luma) * s;
			p[i + 1] = luma + (p[i + 1] - luma) * s;
			p[i + 2] = luma + (p[i + 2] - luma) * s;
		}
	}

	static void Tint(FloatImage image, Color tint)
	{
		float tr = tint.R / 255f, tg = tint.G / 255f, tb = tint.B / 255f, ta = tint.A / 255f;
		var p = image.Pixels;
		for (int i = 0; i < p.Length; i += 4)
		{
			p[i] *= tr * ta;
			p[i + 1] *= tg * ta;
			p[i + 2] *= tb * ta;
			p[i + 3] *= ta;
		}
	}

	// ---- two inputs ------------------------------------------------------------------------------------------

	static FloatImage Arithmetic(FloatImage s1, FloatImage s2, float multiply, float amount1, float amount2, float offset)
	{
		var result = new FloatImage(s1.Width, s1.Height);
		var a = s1.Pixels;
		var b = s2.Pixels;
		for (int i = 0; i < a.Length; i++)
			result.Pixels[i] = multiply * a[i] * b[i] + amount1 * a[i] + amount2 * b[i] + offset;
		// The offset adds to every channel; the colour is premultiplied by an alpha it cannot exceed.
		for (int i = 0; i < a.Length; i += 4)
		{
			float alpha = Clamp01(result.Pixels[i + 3]);
			result.Pixels[i + 3] = alpha;
			for (int c = 0; c < 3; c++)
				result.Pixels[i + c] = Math.Max(0f, Math.Min(result.Pixels[i + c], alpha));
		}
		return result;
	}

	static FloatImage PorterDuff(FloatImage destination, FloatImage source, string mode)
	{
		var result = new FloatImage(destination.Width, destination.Height);
		var d = destination.Pixels;
		var s = source.Pixels;
		for (int i = 0; i < d.Length; i += 4)
		{
			float da = d[i + 3], sa = s[i + 3];
			for (int c = 0; c < 4; c++)
			{
				float dc = d[i + c], sc = s[i + c];
				float v;
				switch (mode)
				{
					case "DestinationOver": v = dc + sc * (1 - da); break;
					case "SourceIn": v = sc * da; break;
					case "DestinationIn": v = dc * sa; break;
					case "SourceOut": v = sc * (1 - da); break;
					case "DestinationOut": v = dc * (1 - sa); break;
					case "SourceAtop": v = sc * da + dc * (1 - sa); break;
					case "DestinationAtop": v = dc * sa + sc * (1 - da); break;
					case "Xor": v = sc * (1 - da) + dc * (1 - sa); break;
					case "Add": v = Math.Min(1f, sc + dc); break;
					case "Copy":
					case "BoundedCopy": v = sc; break;
					default: v = sc + dc * (1 - sa); break;
				}
				result.Pixels[i + c] = v;
			}
		}
		return result;
	}

	static FloatImage Blend(FloatImage background, FloatImage foreground, string mode)
	{
		var result = new FloatImage(background.Width, background.Height);
		var b = background.Pixels;
		var f = foreground.Pixels;
		bool whole = EffectGraph.IsWholeColorBlend(mode);
		for (int i = 0; i < b.Length; i += 4)
		{
			float ab = b[i + 3], af = f[i + 3];
			float[]? together = whole ? BlendColor(mode, Straight(b, i, ab), Straight(f, i, af)) : null;
			for (int c = 0; c < 3; c++)
			{
				float cb = ab > 0 ? Math.Min(1f, b[i + c] / ab) : 0f;
				float cs = af > 0 ? Math.Min(1f, f[i + c] / af) : 0f;
				float mixed = together != null ? together[c] : BlendChannel(mode, cb, cs);
				result.Pixels[i + c] = f[i + c] * (1 - ab) + b[i + c] * (1 - af) + af * ab * mixed;
			}
			result.Pixels[i + 3] = af + ab - af * ab;
		}
		return result;
	}

	/// <summary>The separable blend functions of the compositing specification; cb is the backdrop, cs the source.</summary>
	static float BlendChannel(string mode, float cb, float cs)
	{
		switch (mode)
		{
			case "Screen": return cb + cs - cb * cs;
			case "Darken": return Math.Min(cb, cs);
			case "Lighten": return Math.Max(cb, cs);
			case "ColorDodge": return cb == 0 ? 0 : cs >= 1 ? 1 : Math.Min(1f, cb / (1 - cs));
			case "ColorBurn": return cb >= 1 ? 1 : cs <= 0 ? 0 : 1 - Math.Min(1f, (1 - cb) / cs);
			case "LinearBurn": return Math.Max(0f, cb + cs - 1);
			case "LinearDodge": return Math.Min(1f, cb + cs);
			case "HardLight": return cs <= 0.5f ? cb * 2 * cs : cb + (2 * cs - 1) - cb * (2 * cs - 1);
			case "Overlay": return BlendChannel("HardLight", cs, cb);
			case "LinearLight": return Math.Max(0f, Math.Min(1f, cb + 2 * cs - 1));
			case "SoftLight":
			{
				if (cs <= 0.5f)
					return cb - (1 - 2 * cs) * cb * (1 - cb);
				float d = cb <= 0.25f ? ((16 * cb - 12) * cb + 4) * cb : (float)Math.Sqrt(cb);
				return cb + (2 * cs - 1) * (d - cb);
			}
			case "Difference": return Math.Abs(cb - cs);
			case "Exclusion": return cb + cs - 2 * cb * cs;
			case "Subtract": return Math.Max(0f, cb - cs);
			case "Division": return cs <= 0 ? 1f : Math.Min(1f, cb / cs);
			case "VividLight":
				return cs < 0.5f ? BlendChannel("ColorBurn", cb, 2 * cs) : BlendChannel("ColorDodge", cb, 2 * cs - 1);
			case "PinLight": return cs < 0.5f ? Math.Min(cb, 2 * cs) : Math.Max(cb, 2 * cs - 1);
			case "HardMix": return cb + cs >= 1f ? 1f : 0f;
			default: return cb * cs;
		}
	}

	static float[] Straight(float[] p, int i, float alpha) => alpha > 0
		? new[] { Math.Min(1f, p[i] / alpha), Math.Min(1f, p[i + 1] / alpha), Math.Min(1f, p[i + 2] / alpha) }
		: new float[3];

	static float Luma(float[] c) => 0.3f * c[0] + 0.59f * c[1] + 0.11f * c[2];

	static float[] ClipColor(float[] c)
	{
		float l = Luma(c);
		float n = Math.Min(c[0], Math.Min(c[1], c[2]));
		float x = Math.Max(c[0], Math.Max(c[1], c[2]));
		var r = (float[])c.Clone();
		if (n < 0)
			for (int k = 0; k < 3; k++)
				r[k] = l + (r[k] - l) * l / (l - n);
		if (x > 1)
			for (int k = 0; k < 3; k++)
				r[k] = l + (r[k] - l) * (1 - l) / (x - l);
		return r;
	}

	static float[] SetLuma(float[] c, float l)
	{
		float d = l - Luma(c);
		return ClipColor(new[] { c[0] + d, c[1] + d, c[2] + d });
	}

	static float Spread(float[] c) => Math.Max(c[0], Math.Max(c[1], c[2])) - Math.Min(c[0], Math.Min(c[1], c[2]));

	static float[] SetSpread(float[] c, float s)
	{
		int max = c[0] >= c[1] ? (c[0] >= c[2] ? 0 : 2) : (c[1] >= c[2] ? 1 : 2);
		int min = c[0] <= c[1] ? (c[0] <= c[2] ? 0 : 2) : (c[1] <= c[2] ? 1 : 2);
		var r = new float[3];
		if (max == min)
			return r;
		int mid = 3 - max - min;
		r[mid] = (c[mid] - c[min]) * s / (c[max] - c[min]);
		r[max] = s;
		return r;
	}

	/// <summary>The blend modes that mix the three colour channels together (the non-separable ones, and the two colour picks).</summary>
	static float[] BlendColor(string mode, float[] cb, float[] cs)
	{
		switch (mode)
		{
			case "Hue": return SetLuma(SetSpread(cs, Spread(cb)), Luma(cb));
			case "Saturation": return SetLuma(SetSpread(cb, Spread(cs)), Luma(cb));
			case "Color": return SetLuma(cs, Luma(cb));
			case "Luminosity": return SetLuma(cb, Luma(cs));
			case "DarkerColor": return Luma(cs) < Luma(cb) ? cs : cb;
			default: return Luma(cs) > Luma(cb) ? cs : cb;
		}
	}

	// ---- lighting --------------------------------------------------------------------------------------------

	/// <summary>
	/// The light the lights of the visual cast on a surface that faces the viewer (or follows the normal map): the
	/// colour is the ambient, diffuse and specular terms summed, with alpha 1. An arithmetic composite multiplies it
	/// with the lit image.
	/// </summary>
	static FloatImage Lighting(EffectNode node, EffectContext context, Dictionary<EffectNode, FloatImage> cache)
	{
		int w = context.Width, h = context.Height;
		float ambientAmount = Float(node, context, "AmbientAmount");
		float diffuseAmount = Float(node, context, "DiffuseAmount");
		float specularAmount = Float(node, context, "SpecularAmount");
		float shine = Math.Max(1f, Float(node, context, "SpecularShine"));
		FloatImage? normals = node.NormalMap != null ? Input(node.NormalMap, context, cache) : null;
		return Light(w, h, context.Lights, ambientAmount, diffuseAmount, specularAmount, shine, normals);
	}

	/// <summary>The light of a visual that has no scene lighting effect: ambient and diffuse, no specular.</summary>
	public static FloatImage DefaultLight(int w, int h, IReadOnlyList<LightSnapshot> lights) =>
		Light(w, h, lights, 1f, 1f, 0f, 16f, null);

	static FloatImage Light(int w, int h, IReadOnlyList<LightSnapshot> lights, float ambientAmount,
		float diffuseAmount, float specularAmount, float shine, FloatImage? normals)
	{
		var image = new FloatImage(w, h);
		for (int y = 0; y < h; y++)
		{
			for (int x = 0; x < w; x++)
			{
				int i = (y * w + x) * 4;
				var normal = new Vector3(0, 0, 1);
				if (normals != null)
				{
					float a = normals.Pixels[i + 3];
					if (a > 0)
					{
						var n = new Vector3(normals.Pixels[i] / a * 2 - 1, normals.Pixels[i + 1] / a * 2 - 1,
							normals.Pixels[i + 2] / a * 2 - 1);
						if (n.LengthSquared() > 1e-6f)
							normal = Vector3.Normalize(n);
					}
				}
				float r = 0, g = 0, b = 0;
				var position = new Vector3(x + 0.5f, y + 0.5f, 0);
				foreach (var light in lights)
				{
					var (color, direction) = light.Sample(position);
					if (light.Kind == LightKind.Ambient)
					{
						r += color.X * ambientAmount;
						g += color.Y * ambientAmount;
						b += color.Z * ambientAmount;
						continue;
					}
					float diffuse = Vector3.Dot(normal, direction);
					if (diffuse <= 0)
						continue;
					float lit = diffuse * diffuseAmount;
					var half = direction + new Vector3(0, 0, 1);
					float specular = 0;
					if (specularAmount > 0 && half.LengthSquared() > 1e-6f)
						specular = specularAmount * (float)Math.Pow(Math.Max(0f,
							Vector3.Dot(normal, Vector3.Normalize(half))), shine);
					r += color.X * (lit + specular);
					g += color.Y * (lit + specular);
					b += color.Z * (lit + specular);
				}
				image.Pixels[i] = r;
				image.Pixels[i + 1] = g;
				image.Pixels[i + 2] = b;
				image.Pixels[i + 3] = 1f;
			}
		}
		return image;
	}
}
