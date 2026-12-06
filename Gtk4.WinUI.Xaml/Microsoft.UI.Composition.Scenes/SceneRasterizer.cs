using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Microsoft.Graphics.DirectX;

namespace Microsoft.UI.Composition.Scenes;

/// <summary>
/// The software renderer of a <see cref="SceneVisual"/>: it rasterizes the triangles of the meshes of a scene graph into
/// a premultiplied BGRA image. The renderer of Composition is not documented, so the choices below are this layer's:
/// <list type="bullet">
/// <item>Scene space is right-handed with y up and +z toward the viewer. The viewer is 3 units in front of the plane
/// z = 0 on the axis through the center of the visual; the plane z = 0 is drawn at a scale where one unit is half
/// of the smaller side of the visual, so the view is a perspective projection (45 degrees about) fitted to the
/// visual's size. A triangle with a vertex at or behind the viewer is dropped (no clipping against the view).</item>
/// <item>A node's matrix is scale, rotation, translation of its <see cref="SceneModelTransform"/>, below its parent's.</item>
/// <item>Counter-clockwise triangles seen from the viewer are front faces; back faces are drawn only for a
/// double-sided material. A depth buffer orders the triangles.</item>
/// <item>The shading is a diffuse Lambert term from one fixed directional light (toward the viewer, a little above and to
/// the left) plus a constant ambient term: color = base * (0.3 + 0.7 * max(0, n.l)) + emissive. Metallic, roughness,
/// normal and occlusion inputs of the PBR material are not evaluated, nor are specular highlights or shadows. Normals
/// are interpolated when the mesh has them and are the face normals otherwise.</item>
/// <item>Alpha modes: opaque ignores the alpha; alpha test drops pixels below the cutoff; blend draws after the opaque
/// triangles, back to front by triangle, against the depth of the opaque ones, without writing depth.</item>
/// <item>Pixels are sampled at their centers with no antialiasing.</item>
/// </list>
/// </summary>
static class SceneRasterizer
{
	const float ViewerDistance = 3f;
	const float Near = 0.05f;
	static readonly Vector3 LightDirection = Vector3.Normalize(new Vector3(-0.35f, 0.5f, 1f));

	/// <summary>The scene as premultiplied BGRA (4 bytes a pixel, rows from the top, no padding).</summary>
	public static byte[] Render(SceneVisual visual, int width, int height)
	{
		var target = new Target(width, height);
		if (visual.Root != null && width > 0 && height > 0)
		{
			var draws = new List<Draw>();
			Collect(visual.Root, Matrix4x4.Identity, draws, 0);
			var blended = new List<Triangle>();
			foreach (var draw in draws)
				draw.Rasterize(target, blended);
			blended.Sort((a, b) => a.Depth.CompareTo(b.Depth));
			foreach (var triangle in blended)
				triangle.Draw.Fill(target, triangle, true);
		}
		return target.Pixels;
	}

	static void Collect(SceneNode node, Matrix4x4 parent, List<Draw> draws, int level)
	{
		if (level > 256)
			return;
		var world = node.Transform.ToMatrix() * parent;
		if (node.FindFirstComponentOfType(SceneComponentType.MeshRendererComponent) is SceneMeshRendererComponent renderer
			&& renderer.Mesh != null)
		{
			var draw = Draw.Create(renderer, world);
			if (draw != null)
				draws.Add(draw);
		}
		foreach (var child in node.Children.Items)
			Collect(child, world, draws, level + 1);
	}

	sealed class Target
	{
		public Target(int width, int height)
		{
			Width = width;
			Height = height;
			Pixels = new byte[Math.Max(0, width) * Math.Max(0, height) * 4];
			Depth = new float[Math.Max(0, width) * Math.Max(0, height)];
		}

		public int Width { get; }

		public int Height { get; }

		public byte[] Pixels { get; }

		/// <summary>The reciprocal of the distance from the viewer; larger is nearer, 0 is empty.</summary>
		public float[] Depth { get; }
	}

	/// <summary>A projected triangle.</summary>
	sealed class Triangle
	{
		public Draw Draw = null!;
		public Vector2 P0, P1, P2;
		public float InvW0, InvW1, InvW2;
		public int I0, I1, I2;
		public Vector3 FaceNormal;
		public bool Front;
		public float Depth;
	}

	/// <summary>One mesh with its material, world matrix and decoded attributes.</summary>
	sealed class Draw
	{
		Vector3[] _positions = null!;
		Vector3[]? _normals;
		Vector4[]? _colors;
		Vector2[]? _uv;
		int[] _indices = null!;
		Matrix4x4 _world;
		Matrix4x4 _normalMatrix;
		Vector4 _baseColor = Vector4.One;
		Vector3 _emissive;
		SceneAlphaMode _alphaMode;
		float _cutoff;
		bool _doubleSided;
		Texture? _baseTexture;
		Texture? _emissiveTexture;
		Vector2[]? _emissiveUv;
		bool _strip;

		public static Draw? Create(SceneMeshRendererComponent renderer, Matrix4x4 world)
		{
			var mesh = renderer.Mesh;
			var topology = mesh.PrimitiveTopology;
			if (topology != DirectXPrimitiveTopology.TriangleList && topology != DirectXPrimitiveTopology.TriangleStrip)
				return null;
			var positions = MeshData.ReadVec3(mesh, SceneAttributeSemantic.Vertex);
			if (positions == null || positions.Length < 3)
				return null;
			var draw = new Draw
			{
				_positions = positions,
				_normals = MeshData.ReadVec3(mesh, SceneAttributeSemantic.Normal),
				_colors = MeshData.ReadColors(mesh),
				_indices = MeshData.ReadIndices(mesh) ?? SequentialIndices(positions.Length),
				_world = world,
				_strip = topology == DirectXPrimitiveTopology.TriangleStrip,
			};
			if (!Matrix4x4.Invert(world, out var inverse))
				return null;
			draw._normalMatrix = Matrix4x4.Transpose(inverse);
			var material = renderer.Material;
			if (material is ScenePbrMaterial pbr)
			{
				draw._alphaMode = pbr.AlphaMode;
				draw._cutoff = pbr.AlphaCutoff;
				draw._doubleSided = pbr.IsDoubleSided;
				draw._emissive = pbr.EmissiveFactor;
				if (pbr.EmissiveInput is SceneSurfaceMaterialInput emissiveInput)
				{
					draw._emissiveTexture = Texture.From(emissiveInput);
					draw._emissiveUv = UvFor(renderer, mesh, "EmissiveInput");
				}
				if (pbr is SceneMetallicRoughnessMaterial metallic)
				{
					draw._baseColor = metallic.BaseColorFactor;
					if (metallic.BaseColorInput is SceneSurfaceMaterialInput input)
					{
						draw._baseTexture = Texture.From(input);
						draw._uv = UvFor(renderer, mesh, "BaseColorInput");
					}
				}
			}
			return draw;
		}

		static Vector2[]? UvFor(SceneMeshRendererComponent renderer, SceneMesh mesh, string input)
		{
			var semantic = renderer.UVMappings.TryGet(input, out var mapped) ? mapped : SceneAttributeSemantic.TexCoord0;
			return MeshData.ReadVec2(mesh, semantic == SceneAttributeSemantic.TexCoord1
				? SceneAttributeSemantic.TexCoord1 : SceneAttributeSemantic.TexCoord0);
		}

		static int[] SequentialIndices(int count)
		{
			var result = new int[count];
			for (int i = 0; i < count; i++)
				result[i] = i;
			return result;
		}

		/// <summary>Projects the triangles; opaque and alpha-tested ones are drawn now, blended ones are queued.</summary>
		public void Rasterize(Target target, List<Triangle> blended)
		{
			float scale = Math.Min(target.Width, target.Height) / 2f;
			float cx = target.Width / 2f, cy = target.Height / 2f;
			int count = _strip ? _indices.Length - 2 : _indices.Length / 3;
			var world = new Vector3[_positions.Length];
			var view = new float[_positions.Length];
			for (int i = 0; i < world.Length; i++)
			{
				world[i] = Vector3.Transform(_positions[i], _world);
				view[i] = ViewerDistance - world[i].Z;
			}
			var screen = new Vector2[_positions.Length];
			for (int i = 0; i < screen.Length; i++)
				if (view[i] > Near)
					screen[i] = new Vector2(cx + world[i].X * ViewerDistance / view[i] * scale,
						cy - world[i].Y * ViewerDistance / view[i] * scale);
			for (int t = 0; t < count; t++)
			{
				int a, b, c;
				if (_strip)
				{
					a = _indices[t];
					b = _indices[t + 1 + (t & 1)];
					c = _indices[t + 2 - (t & 1)];
				}
				else
				{
					a = _indices[t * 3];
					b = _indices[t * 3 + 1];
					c = _indices[t * 3 + 2];
				}
				if (a < 0 || b < 0 || c < 0 || a >= world.Length || b >= world.Length || c >= world.Length)
					continue;
				if (view[a] <= Near || view[b] <= Near || view[c] <= Near)
					continue;
				var normal = Vector3.Cross(world[b] - world[a], world[c] - world[a]);
				if (normal.LengthSquared() < 1e-14f)
					continue;
				normal = Vector3.Normalize(normal);
				var eye = new Vector3(0, 0, ViewerDistance);
				bool front = Vector3.Dot(normal, eye - world[a]) > 0;
				if (!front && !_doubleSided)
					continue;
				var triangle = new Triangle
				{
					Draw = this, P0 = screen[a], P1 = screen[b], P2 = screen[c],
					InvW0 = 1 / view[a], InvW1 = 1 / view[b], InvW2 = 1 / view[c],
					I0 = a, I1 = b, I2 = c, FaceNormal = front ? normal : -normal, Front = front,
					Depth = (view[a] + view[b] + view[c]) / 3,
				};
				if (_alphaMode == SceneAlphaMode.Blend)
					blended.Add(triangle);
				else
					Fill(target, triangle, false);
			}
		}

		public void Fill(Target target, Triangle t, bool blend)
		{
			float area = Edge(t.P0, t.P1, t.P2);
			if (Math.Abs(area) < 1e-6f)
				return;
			int minX = Math.Max(0, (int)Math.Floor(Math.Min(t.P0.X, Math.Min(t.P1.X, t.P2.X))));
			int maxX = Math.Min(target.Width - 1, (int)Math.Ceiling(Math.Max(t.P0.X, Math.Max(t.P1.X, t.P2.X))));
			int minY = Math.Max(0, (int)Math.Floor(Math.Min(t.P0.Y, Math.Min(t.P1.Y, t.P2.Y))));
			int maxY = Math.Min(target.Height - 1, (int)Math.Ceiling(Math.Max(t.P0.Y, Math.Max(t.P1.Y, t.P2.Y))));
			for (int y = minY; y <= maxY; y++)
			{
				for (int x = minX; x <= maxX; x++)
				{
					var p = new Vector2(x + 0.5f, y + 0.5f);
					float w0 = Edge(t.P1, t.P2, p) / area, w1 = Edge(t.P2, t.P0, p) / area, w2 = Edge(t.P0, t.P1, p) / area;
					if (w0 < 0 || w1 < 0 || w2 < 0)
						continue;
					float invW = w0 * t.InvW0 + w1 * t.InvW1 + w2 * t.InvW2;
					int offset = y * target.Width + x;
					if (invW <= target.Depth[offset])
						continue;
					// Perspective-correct weights.
					float b0 = w0 * t.InvW0 / invW, b1 = w1 * t.InvW1 / invW, b2 = w2 * t.InvW2 / invW;
					var color = Shade(t, b0, b1, b2);
					if (_alphaMode == SceneAlphaMode.AlphaTest)
					{
						if (color.W < _cutoff)
							continue;
						color.W = 1f;
					}
					else if (_alphaMode == SceneAlphaMode.Opaque)
					{
						color.W = 1f;
					}
					if (blend)
					{
						Blend(target.Pixels, offset * 4, color);
					}
					else
					{
						Store(target.Pixels, offset * 4, color);
						target.Depth[offset] = invW;
					}
				}
			}
		}

		static float Edge(Vector2 a, Vector2 b, Vector2 c) => (c.X - a.X) * (b.Y - a.Y) - (c.Y - a.Y) * (b.X - a.X);

		Vector4 Shade(Triangle t, float b0, float b1, float b2)
		{
			Vector3 normal;
			if (_normals != null && t.I0 < _normals.Length && t.I1 < _normals.Length && t.I2 < _normals.Length)
			{
				var n = _normals[t.I0] * b0 + _normals[t.I1] * b1 + _normals[t.I2] * b2;
				n = Vector3.TransformNormal(n, _normalMatrix);
				normal = n.LengthSquared() > 1e-12f ? Vector3.Normalize(n) : t.FaceNormal;
				if (!t.Front)
					normal = -normal;
			}
			else
			{
				normal = t.FaceNormal;
			}
			var color = _baseColor;
			if (_colors != null && t.I0 < _colors.Length && t.I1 < _colors.Length && t.I2 < _colors.Length)
				color *= _colors[t.I0] * b0 + _colors[t.I1] * b1 + _colors[t.I2] * b2;
			if (_baseTexture != null && _uv != null && t.I0 < _uv.Length && t.I1 < _uv.Length && t.I2 < _uv.Length)
				color *= _baseTexture.Sample(_uv[t.I0] * b0 + _uv[t.I1] * b1 + _uv[t.I2] * b2);
			float light = 0.3f + 0.7f * Math.Max(0f, Vector3.Dot(normal, LightDirection));
			var rgb = new Vector3(color.X, color.Y, color.Z) * light + _emissive;
			if (_emissiveTexture != null && _emissiveUv != null && t.I0 < _emissiveUv.Length && t.I1 < _emissiveUv.Length
				&& t.I2 < _emissiveUv.Length)
			{
				var e = _emissiveTexture.Sample(_emissiveUv[t.I0] * b0 + _emissiveUv[t.I1] * b1 + _emissiveUv[t.I2] * b2);
				rgb += new Vector3(e.X, e.Y, e.Z) * e.W;
			}
			return new Vector4(Clamp(rgb.X), Clamp(rgb.Y), Clamp(rgb.Z), Clamp(color.W));
		}

		static float Clamp(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

		static void Store(byte[] pixels, int i, Vector4 c)
		{
			pixels[i] = (byte)Math.Round(c.Z * c.W * 255);
			pixels[i + 1] = (byte)Math.Round(c.Y * c.W * 255);
			pixels[i + 2] = (byte)Math.Round(c.X * c.W * 255);
			pixels[i + 3] = (byte)Math.Round(c.W * 255);
		}

		static void Blend(byte[] pixels, int i, Vector4 c)
		{
			float a = c.W, inv = 1 - a;
			pixels[i] = (byte)Math.Round(c.Z * a * 255 + pixels[i] * inv);
			pixels[i + 1] = (byte)Math.Round(c.Y * a * 255 + pixels[i + 1] * inv);
			pixels[i + 2] = (byte)Math.Round(c.X * a * 255 + pixels[i + 2] * inv);
			pixels[i + 3] = (byte)Math.Round(a * 255 + pixels[i + 3] * inv);
		}
	}

	/// <summary>The pixels of a <see cref="SceneSurfaceMaterialInput"/>, read as straight RGBA.</summary>
	sealed class Texture
	{
		readonly Vector4[] _texels;
		readonly int _width, _height;
		readonly SceneWrappingMode _u, _v;
		readonly bool _linear;

		Texture(Vector4[] texels, int width, int height, SceneSurfaceMaterialInput input)
		{
			_texels = texels;
			_width = width;
			_height = height;
			_u = input.WrappingUMode;
			_v = input.WrappingVMode;
			_linear = input.BitmapInterpolationMode != CompositionBitmapInterpolationMode.NearestNeighbor;
		}

		public static Texture? From(SceneSurfaceMaterialInput input)
		{
			using var lease = SurfacePixels.Acquire(input.Surface);
			if (lease == null || lease.Width <= 0 || lease.Height <= 0)
				return null;
			Cairo.ImageSurface image = lease;
			image.Flush();
			int w = image.Width, h = image.Height, stride = image.Stride;
			var raw = new byte[stride * h];
			Marshal.Copy(image.DataPtr, raw, 0, raw.Length);
			var texels = new Vector4[w * h];
			for (int y = 0; y < h; y++)
			{
				for (int x = 0; x < w; x++)
				{
					int i = y * stride + x * 4;
					float a = raw[i + 3] / 255f;
					float inv = a > 0 ? 1f / (a * 255f) : 0;
					texels[y * w + x] = new Vector4(raw[i + 2] * inv, raw[i + 1] * inv, raw[i] * inv, a);
				}
			}
			return new Texture(texels, w, h, input);
		}

		public Vector4 Sample(Vector2 uv)
		{
			float fx = uv.X * _width - 0.5f, fy = uv.Y * _height - 0.5f;
			if (!_linear)
				return Texel((int)Math.Floor(fx + 0.5f), (int)Math.Floor(fy + 0.5f));
			int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
			float tx = fx - x0, ty = fy - y0;
			var top = Vector4.Lerp(Texel(x0, y0), Texel(x0 + 1, y0), tx);
			var bottom = Vector4.Lerp(Texel(x0, y0 + 1), Texel(x0 + 1, y0 + 1), tx);
			return Vector4.Lerp(top, bottom, ty);
		}

		Vector4 Texel(int x, int y) => _texels[Wrap(y, _height, _v) * _width + Wrap(x, _width, _u)];

		static int Wrap(int i, int size, SceneWrappingMode mode)
		{
			switch (mode)
			{
				case SceneWrappingMode.Repeat:
					return ((i % size) + size) % size;
				case SceneWrappingMode.MirroredRepeat:
					int period = ((i % (2 * size)) + 2 * size) % (2 * size);
					return period < size ? period : 2 * size - 1 - period;
				default:
					return i < 0 ? 0 : i >= size ? size - 1 : i;
			}
		}
	}
}
