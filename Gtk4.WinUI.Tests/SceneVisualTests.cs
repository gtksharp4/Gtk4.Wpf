using System;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.Scenes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Windows.Foundation;
using Microsoft.Graphics.DirectX;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>The 3D scene model and its software rasterizer, read back from the rendered pixels.</summary>
public class SceneVisualTests : GtkTestBase
{
	readonly Compositor _compositor = new Compositor();

	static MemoryBuffer Floats(params float[] values)
	{
		var buffer = new MemoryBuffer((uint)(values.Length * 4));
		using var reference = buffer.CreateReference();
		var bytes = MemoryBuffer.GetBytes(reference);
		Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
		return buffer;
	}

	static MemoryBuffer Bytes(params byte[] values)
	{
		var buffer = new MemoryBuffer((uint)values.Length);
		using var reference = buffer.CreateReference();
		Buffer.BlockCopy(values, 0, MemoryBuffer.GetBytes(reference), 0, values.Length);
		return buffer;
	}

	static MemoryBuffer Shorts(params ushort[] values)
	{
		var buffer = new MemoryBuffer((uint)(values.Length * 2));
		using var reference = buffer.CreateReference();
		Buffer.BlockCopy(values, 0, MemoryBuffer.GetBytes(reference), 0, values.Length * 2);
		return buffer;
	}

	/// <summary>A mesh of the positions (x, y, z each) as a triangle list or strip.</summary>
	SceneMesh Mesh(DirectXPrimitiveTopology topology, params float[] positions)
	{
		var mesh = SceneMesh.Create(_compositor);
		mesh.PrimitiveTopology = topology;
		mesh.FillMeshAttribute(SceneAttributeSemantic.Vertex, DirectXPixelFormat.R32G32B32Float, Floats(positions));
		return mesh;
	}

	SceneMetallicRoughnessMaterial Material(float r, float g, float b, float a = 1f)
	{
		var material = SceneMetallicRoughnessMaterial.Create(_compositor);
		material.BaseColorFactor = new Vector4(r, g, b, a);
		return material;
	}

	SceneNode Node(SceneMesh mesh, SceneMaterial material, SceneNode? parent = null)
	{
		var node = SceneNode.Create(_compositor);
		var renderer = SceneMeshRendererComponent.Create(_compositor);
		renderer.Mesh = mesh;
		renderer.Material = material;
		node.Components.Add(renderer);
		parent?.Children.Add(node);
		return node;
	}

	SceneVisual Scene(out SceneNode root)
	{
		var visual = SceneVisual.Create(_compositor);
		root = SceneNode.Create(_compositor);
		visual.Root = root;
		visual.Size = new Vector2(100, 100);
		return visual;
	}

	/// <summary>The (A, R, G, B) of a pixel of a 100 x 100 rendering.</summary>
	static (int A, int R, int G, int B) Pixel(byte[] bgra, int x, int y)
	{
		int i = (y * 100 + x) * 4;
		return (bgra[i + 3], bgra[i + 2], bgra[i + 1], bgra[i]);
	}

	static byte[] Render(SceneVisual visual) => SceneRasterizer.Render(visual, 100, 100);

	// A triangle of half a unit around the origin: apex at the top, counter-clockwise from the viewer.
	static readonly float[] Triangle = { -0.5f, -0.5f, 0, 0.5f, -0.5f, 0, 0, 0.5f, 0 };

	[Fact]
	public void A_triangle_is_drawn_where_its_vertices_project_with_the_color_and_light_of_the_material()
	{
		var visual = Scene(out var root);
		Node(Mesh(DirectXPrimitiveTopology.TriangleList, Triangle), Material(1, 0, 0), root);
		var pixels = Render(visual);
		var inside = Pixel(pixels, 50, 55);
		Assert.Equal(255, inside.A);
		// Lambert: 0.3 + 0.7 * n.l, with n = +z and l = (-0.35, 0.5, 1) normalized: about 0.87 of 255.
		Assert.InRange(inside.R, 215, 230);
		Assert.Equal(0, inside.G);
		Assert.Equal(0, inside.B);
		Assert.Equal(0, Pixel(pixels, 5, 5).A);
		Assert.Equal(0, Pixel(pixels, 50, 80).A);   // below the base (y = 75)
		Assert.Equal(0, Pixel(pixels, 20, 30).A);   // left of the apex edge
		Assert.Equal(255, Pixel(pixels, 50, 73).A); // near the base
		Assert.Equal(255, Pixel(pixels, 50, 28).A); // near the apex (y = 25)
		Assert.Equal(0, Pixel(pixels, 50, 22).A);   // above the apex
	}

	[Fact]
	public void The_nearer_triangle_wins_whatever_the_order_of_the_nodes()
	{
		foreach (bool nearFirst in new[] { true, false })
		{
			var visual = Scene(out var root);
			float[] near = Triangle.Select((v, i) => i % 3 == 2 ? 0.5f : v).ToArray();
			float[] far = Triangle.Select((v, i) => i % 3 == 2 ? -0.5f : v * 1.5f).ToArray();
			var green = Material(0, 1, 0);
			var red = Material(1, 0, 0);
			if (nearFirst)
			{
				Node(Mesh(DirectXPrimitiveTopology.TriangleList, near), green, root);
				Node(Mesh(DirectXPrimitiveTopology.TriangleList, far), red, root);
			}
			else
			{
				Node(Mesh(DirectXPrimitiveTopology.TriangleList, far), red, root);
				Node(Mesh(DirectXPrimitiveTopology.TriangleList, near), green, root);
			}
			var pixels = Render(visual);
			var overlap = Pixel(pixels, 50, 55);
			Assert.True(overlap.G > 150 && overlap.R == 0, $"nearFirst={nearFirst}: the near triangle should cover the far one: {overlap}");
			// The far triangle is larger, so it shows beside the near one.
			var side = Pixel(pixels, 50, 81);
			Assert.True(side.R > 150 && side.G == 0, $"nearFirst={nearFirst}: the far triangle should show: {side}");
		}
	}

	[Fact]
	public void A_back_face_is_culled_unless_the_material_is_double_sided()
	{
		var visual = Scene(out var root);
		// The same triangle with the winding reversed.
		float[] backwards = { 0.5f, -0.5f, 0, -0.5f, -0.5f, 0, 0, 0.5f, 0 };
		var material = Material(1, 0, 0);
		Node(Mesh(DirectXPrimitiveTopology.TriangleList, backwards), material, root);
		Assert.Equal(0, Pixel(Render(visual), 50, 55).A);
		material.IsDoubleSided = true;
		var drawn = Pixel(Render(visual), 50, 55);
		Assert.Equal(255, drawn.A);
		Assert.InRange(drawn.R, 215, 230);
	}

	[Fact]
	public void The_model_transform_moves_scales_and_turns_the_node_and_its_children()
	{
		var visual = Scene(out var root);
		var node = Node(Mesh(DirectXPrimitiveTopology.TriangleList, Triangle), Material(1, 0, 0), root);
		node.Transform.Translation = new Vector3(0.4f, 0, 0);
		var moved = Render(visual);
		Assert.Equal(0, Pixel(moved, 25, 55).A);
		Assert.Equal(255, Pixel(moved, 70, 55).A);

		node.Transform.Translation = Vector3.Zero;
		node.Transform.Scale = new Vector3(2, 1, 1);
		var wide = Render(visual);
		Assert.Equal(255, Pixel(wide, 20, 72).A);   // x = -0.9 near the base corner
		Assert.Equal(0, Pixel(wide, 1, 72).A);

		// Half a turn about y shows the back of the triangle, which is culled.
		node.Transform.Scale = Vector3.One;
		node.Transform.RotationAxis = new Vector3(0, 1, 0);
		node.Transform.RotationAngleInDegrees = 180;
		Assert.Equal(0, Pixel(Render(visual), 50, 55).A);

		// A child follows its parent.
		node.Transform.RotationAngle = 0;
		var child = Node(Mesh(DirectXPrimitiveTopology.TriangleList, Triangle), Material(0, 0, 1), node);
		node.Transform.Translation = new Vector3(0, 0.3f, 0);
		child.Transform.Scale = new Vector3(0.2f, 0.2f, 1);
		child.Transform.Translation = new Vector3(0, -0.2f, 0.1f);
		var pixels = Render(visual);
		// The child's small triangle is at y = 0.1 (y = 45 in pixels) in front of its parent.
		var childPixel = Pixel(pixels, 50, 45);
		Assert.True(childPixel.B > 150 && childPixel.R == 0, $"the child should be drawn in front: {childPixel}");
	}

	[Fact]
	public void A_nearer_plane_projects_larger_by_the_perspective()
	{
		var visual = Scene(out var root);
		var node = Node(Mesh(DirectXPrimitiveTopology.TriangleList, -0.4f, -0.4f, 0, 0.4f, -0.4f, 0, 0, 0.4f, 0),
			Material(1, 1, 1), root);
		int Width(byte[] pixels)
		{
			int widest = 0;
			for (int y = 0; y < 100; y++)
				widest = Math.Max(widest, Enumerable.Range(0, 100).Count(x => Pixel(pixels, x, y).A > 0));
			return widest;
		}
		int flat = Width(Render(visual));
		Assert.InRange(flat, 38, 42);   // the base of 0.8 units is 40 px wide
		node.Transform.Translation = new Vector3(0, 0, 1);
		int near = Width(Render(visual));
		// 3 / (3 - 1) = 1.5 times larger: 60 px at the base row, which is clipped to the 100 px view only at 0.5 units
		Assert.InRange(near, 58, 63);
		node.Transform.Translation = new Vector3(0, 0, -3);
		int far = Width(Render(visual));
		Assert.InRange(far, 18, 22);    // 3 / 6 = half
	}

	[Fact]
	public void The_alpha_modes_drop_or_blend_the_pixels()
	{
		var visual = Scene(out var root);
		var material = Material(1, 0, 0, 0.3f);
		Node(Mesh(DirectXPrimitiveTopology.TriangleList, Triangle), material, root);
		// Opaque ignores the alpha.
		Assert.Equal(255, Pixel(Render(visual), 50, 55).A);

		material.AlphaMode = SceneAlphaMode.AlphaTest;
		material.AlphaCutoff = 0.5f;
		Assert.Equal(0, Pixel(Render(visual), 50, 55).A);
		material.BaseColorFactor = new Vector4(1, 0, 0, 0.8f);
		Assert.Equal(255, Pixel(Render(visual), 50, 55).A);

		material.AlphaMode = SceneAlphaMode.Blend;
		material.BaseColorFactor = new Vector4(1, 0, 0, 0.5f);
		var blended = Pixel(Render(visual), 50, 55);
		Assert.InRange(blended.A, 126, 130);
		Assert.InRange(blended.R, 105, 117);  // premultiplied: half of the lit 222
	}

	[Fact]
	public void A_blended_triangle_mixes_with_the_opaque_one_behind_it()
	{
		var visual = Scene(out var root);
		float[] behind = Triangle.Select((v, i) => i % 3 == 2 ? -0.5f : v * 1.5f).ToArray();
		Node(Mesh(DirectXPrimitiveTopology.TriangleList, behind), Material(1, 0, 0), root);
		var glass = Material(0, 0, 1, 0.5f);
		glass.AlphaMode = SceneAlphaMode.Blend;
		Node(Mesh(DirectXPrimitiveTopology.TriangleList, Triangle), glass, root);
		var mixed = Pixel(Render(visual), 50, 55);
		Assert.Equal(255, mixed.A);
		Assert.True(mixed.R > 80 && mixed.B > 80, $"red behind and blue in front should mix: {mixed}");
		// A blended triangle behind an opaque one is hidden by it.
		var visual2 = Scene(out var root2);
		var back = Material(0, 0, 1, 0.5f);
		back.AlphaMode = SceneAlphaMode.Blend;
		Node(Mesh(DirectXPrimitiveTopology.TriangleList, behind), back, root2);
		Node(Mesh(DirectXPrimitiveTopology.TriangleList, Triangle.Select((v, i) => i % 3 == 2 ? 0.5f : v).ToArray()),
			Material(0, 1, 0), root2);
		var hidden = Pixel(Render(visual2), 50, 55);
		Assert.True(hidden.G > 150 && hidden.B == 0, $"the opaque triangle should hide it: {hidden}");
	}

	[Fact]
	public void An_index_stream_and_a_triangle_strip_draw_a_quad()
	{
		float[] quad = { -0.5f, -0.5f, 0, 0.5f, -0.5f, 0, -0.5f, 0.5f, 0, 0.5f, 0.5f, 0 };
		var strip = Mesh(DirectXPrimitiveTopology.TriangleStrip, quad);
		var visual = Scene(out var root);
		Node(strip, Material(1, 1, 1), root);
		var pixels = Render(visual);
		Assert.Equal(255, Pixel(pixels, 30, 70).A);
		Assert.Equal(255, Pixel(pixels, 70, 30).A);
		Assert.Equal(255, Pixel(pixels, 70, 70).A);
		Assert.Equal(255, Pixel(pixels, 30, 30).A);
		Assert.Equal(0, Pixel(pixels, 20, 50).A);

		var list = Mesh(DirectXPrimitiveTopology.TriangleList, quad);
		list.FillMeshAttribute(SceneAttributeSemantic.Index, DirectXPixelFormat.R16UInt, Shorts(0, 1, 2, 2, 1, 3));
		var visual2 = Scene(out var root2);
		Node(list, Material(1, 1, 1), root2);
		var indexed = Render(visual2);
		Assert.Equal(255, Pixel(indexed, 30, 30).A);
		Assert.Equal(255, Pixel(indexed, 70, 70).A);
		// Only the first triangle of the index stream.
		list.FillMeshAttribute(SceneAttributeSemantic.Index, DirectXPixelFormat.R16UInt, Shorts(0, 1, 2));
		var half = Render(visual2);
		Assert.Equal(255, Pixel(half, 30, 70).A);
		Assert.Equal(0, Pixel(half, 70, 30).A);
	}

	[Fact]
	public void Undefined_and_non_triangle_topologies_draw_nothing()
	{
		foreach (var topology in new[]
		{
			DirectXPrimitiveTopology.Undefined, DirectXPrimitiveTopology.PointList, DirectXPrimitiveTopology.LineList,
			DirectXPrimitiveTopology.LineStrip,
		})
		{
			var visual = Scene(out var root);
			Node(Mesh(topology, Triangle), Material(1, 0, 0), root);
			Assert.Equal(0, Pixel(Render(visual), 50, 55).A);
		}
	}

	[Fact]
	public void Vertex_colors_and_emissive_light_change_the_drawn_color()
	{
		var visual = Scene(out var root);
		var mesh = Mesh(DirectXPrimitiveTopology.TriangleList, Triangle);
		mesh.FillMeshAttribute(SceneAttributeSemantic.Color, DirectXPixelFormat.R8G8B8A8UIntNormalized,
			Bytes(0, 0, 255, 255, 0, 0, 255, 255, 0, 0, 255, 255));
		var material = Material(1, 1, 1);
		Node(mesh, material, root);
		var blue = Pixel(Render(visual), 50, 55);
		Assert.True(blue.B > 200 && blue.R == 0 && blue.G == 0, $"vertex colors multiply the base color: {blue}");
		material.EmissiveFactor = new Vector3(1, 0, 0);
		var lit = Pixel(Render(visual), 50, 55);
		Assert.Equal(255, lit.R);
		Assert.True(lit.B > 200);
	}

	[Fact]
	public void Normals_are_interpolated_and_lit_against_the_fixed_light()
	{
		// A triangle facing right (+x) is dark, one facing the light is bright.
		var visual = Scene(out var root);
		var mesh = Mesh(DirectXPrimitiveTopology.TriangleList, Triangle);
		mesh.FillMeshAttribute(SceneAttributeSemantic.Normal, DirectXPixelFormat.R32G32B32Float,
			Floats(1, 0, 0, 1, 0, 0, 1, 0, 0));
		Node(mesh, Material(1, 1, 1), root);
		var dark = Pixel(Render(visual), 50, 55);
		// n.l is negative, so only the ambient 0.3 remains: 76.
		Assert.InRange(dark.R, 72, 80);
		var visual2 = Scene(out var root2);
		var mesh2 = Mesh(DirectXPrimitiveTopology.TriangleList, Triangle);
		mesh2.FillMeshAttribute(SceneAttributeSemantic.Normal, DirectXPixelFormat.R32G32B32Float,
			Floats(0, 0, 1, 0, 0, 1, 0, 0, 1));
		Node(mesh2, Material(1, 1, 1), root2);
		Assert.True(Pixel(Render(visual2), 50, 55).R > 200);
	}

	[Fact]
	public void A_surface_input_textures_the_triangle_through_the_uv_mapping()
	{
		var source = _compositor.CreateSpriteVisual();
		source.Size = new Vector2(8, 8);
		source.Brush = _compositor.CreateColorBrush(Color.FromArgb(255, 0, 255, 0));
		var surface = _compositor.CreateVisualSurface();
		surface.SourceVisual = source;
		surface.SourceSize = new Vector2(8, 8);
		var input = SceneSurfaceMaterialInput.Create(_compositor);
		input.Surface = surface;
		var material = Material(1, 1, 1);
		material.BaseColorInput = input;
		var mesh = Mesh(DirectXPrimitiveTopology.TriangleList, Triangle);
		mesh.FillMeshAttribute(SceneAttributeSemantic.TexCoord0, DirectXPixelFormat.R32G32Float,
			Floats(0, 1, 1, 1, 0.5f, 0));
		var visual = Scene(out var root);
		var node = Node(mesh, material, root);
		var green = Pixel(Render(visual), 50, 55);
		Assert.True(green.G > 200 && green.R < 8 && green.B < 8, $"the texture color should reach the triangle: {green}");

		// A mapping to the second set, which the mesh lacks, leaves the base color alone.
		((SceneMeshRendererComponent)node.Components[0]).UVMappings["BaseColorInput"] = SceneAttributeSemantic.TexCoord1;
		var plain = Pixel(Render(visual), 50, 55);
		Assert.True(plain.R > 200 && plain.G > 200 && plain.B > 200, $"without that set the texture is skipped: {plain}");
	}

	[Fact]
	public void The_mesh_bounds_follow_the_vertices()
	{
		var mesh = Mesh(DirectXPrimitiveTopology.TriangleList, -1, 0, 2, 3, 4, -2, 0, 1, 1);
		var bounds = mesh.Bounds;
		Assert.Equal(new Vector3(-1, 0, -2), bounds.Min);
		Assert.Equal(new Vector3(3, 4, 2), bounds.Max);
		Assert.Equal(new Vector3(1, 2, 0), bounds.Center);
		Assert.Equal(new Vector3(2, 2, 2), bounds.Extents);
		Assert.Equal(new Vector3(4, 4, 4), bounds.Size);
		Assert.Equal(Vector3.Zero, SceneMesh.Create(_compositor).Bounds.Size);
	}

	[Fact]
	public void The_scene_graph_keeps_its_parents_and_finds_components()
	{
		var parent = SceneNode.Create(_compositor);
		var child = SceneNode.Create(_compositor);
		parent.Children.Add(child);
		Assert.Same(parent, child.Parent);
		Assert.Equal(1, parent.Children.Count);
		Assert.Same(child, parent.Children[0]);
		var other = SceneNode.Create(_compositor);
		other.Children.Add(child);
		Assert.Null(child.Parent == other ? null : child.Parent);
		Assert.Empty(parent.Children);
		other.Children.Remove(child);
		Assert.Null(child.Parent);
		Assert.Throws<ArgumentException>(() => child.Children.Add(child));
		Assert.Throws<ArgumentException>(() => { parent.Children.Add(child); child.Children.Add(parent); });

		Assert.Null(parent.FindFirstComponentOfType(SceneComponentType.MeshRendererComponent));
		var renderer = SceneMeshRendererComponent.Create(_compositor);
		parent.Components.Add(renderer);
		Assert.Same(renderer, parent.FindFirstComponentOfType(SceneComponentType.MeshRendererComponent));
		Assert.Equal(SceneComponentType.MeshRendererComponent, renderer.ComponentType);
		Assert.IsAssignableFrom<SceneRendererComponent>(renderer);
	}

	[Fact]
	public void The_orientation_and_the_axis_angle_of_a_model_transform_follow_each_other()
	{
		var transform = SceneNode.Create(_compositor).Transform;
		Assert.Equal(Vector3.One, transform.Scale);
		Assert.Equal(Quaternion.Identity, transform.Orientation);
		transform.RotationAxis = new Vector3(0, 2, 0);
		transform.RotationAngleInDegrees = 90;
		var q = transform.Orientation;
		Assert.Equal(Math.Sin(Math.PI / 4), q.Y, 4);
		Assert.Equal(Math.Cos(Math.PI / 4), q.W, 4);
		transform.Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, (float)Math.PI / 2);
		Assert.Equal(Math.PI / 2, transform.RotationAngle, 4);
		Assert.Equal(1, transform.RotationAxis.X, 4);
	}

	[Fact]
	public void The_material_and_mapping_collections_have_the_documented_defaults_and_behave_as_collections()
	{
		var material = SceneMetallicRoughnessMaterial.Create(_compositor);
		Assert.Equal(Vector4.One, material.BaseColorFactor);
		Assert.Equal(SceneAlphaMode.Opaque, material.AlphaMode);
		Assert.Equal(0.5f, material.AlphaCutoff);
		Assert.False(material.IsDoubleSided);
		Assert.Equal(SceneWrappingMode.ClampToEdge, SceneSurfaceMaterialInput.Create(_compositor).WrappingUMode);
		var map = SceneMeshRendererComponent.Create(_compositor).UVMappings;
		map.Add("BaseColorInput", SceneAttributeSemantic.TexCoord1);
		Assert.True(map.ContainsKey("BaseColorInput"));
		Assert.True(map.TryGetValue("BaseColorInput", out var semantic));
		Assert.Equal(SceneAttributeSemantic.TexCoord1, semantic);
		Assert.Equal(1, map.Count);
		Assert.True(map.Remove("BaseColorInput"));
		Assert.Empty(map);
		Assert.Throws<ArgumentNullException>(() => SceneVisual.Create(null!));
	}

	[Fact]
	public void A_scene_visual_on_an_element_is_drawn_in_the_window_and_follows_edits()
	{
		Run(() =>
		{
			var element = new Border
			{
				Width = 200, Height = 200, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
			};
			var window = new Window { NoActivate = true, Content = element };
			try
			{
				window.Activate();
				Assert.True(Pump(() => element.Peer.Widget.IsMapped && element.Peer.Widget.Width > 0), "not laid out");
				var compositor = window.Compositor;
				var mesh = SceneMesh.Create(compositor);
				mesh.PrimitiveTopology = DirectXPrimitiveTopology.TriangleList;
				mesh.FillMeshAttribute(SceneAttributeSemantic.Vertex, DirectXPixelFormat.R32G32B32Float, Floats(Triangle));
				var material = SceneMetallicRoughnessMaterial.Create(compositor);
				material.BaseColorFactor = new Vector4(1, 0, 0, 1);
				var visual = SceneVisual.Create(compositor);
				visual.Size = new Vector2(200, 200);
				visual.Root = SceneNode.Create(compositor);
				var node = SceneNode.Create(compositor);
				var renderer = SceneMeshRendererComponent.Create(compositor);
				renderer.Mesh = mesh;
				renderer.Material = material;
				node.Components.Add(renderer);
				visual.Root.Children.Add(node);
				ElementCompositionPreview.SetElementChildVisual(element, visual);

				bool Red(WidgetPixels p, int x, int y)
				{
					Assert.True(element.Peer.Widget.ComputeBounds(window.Peer.Widget, out var b), "no bounds");
					int px = (int)Math.Round(b.X) + x, py = (int)Math.Round(b.Y) + y;
					if (px < 0 || py < 0 || px >= p.Width || py >= p.Height)
						return false;
					var c = p.At(px, py);
					return c.A > 200 && c.R > 180 && c.G < 40 && c.B < 40;
				}

				// The apex of the 200 px scene is 100 px up from the center; the point (100, 110) is inside.
				Assert.True(Pump(() => Red(WidgetPixels.Capture(window.Peer.Widget), 100, 110)), "the scene was not drawn");
				Assert.False(Red(WidgetPixels.Capture(window.Peer.Widget), 20, 20));

				node.Transform.Translation = new Vector3(0.6f, 0, 0);
				Assert.True(Pump(() => Red(WidgetPixels.Capture(window.Peer.Widget), 160, 110)),
					"moving the node did not repaint the scene");
				Assert.False(Red(WidgetPixels.Capture(window.Peer.Widget), 100, 110));
			}
			finally
			{
				window.Close();
			}
		});
	}
}
