using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.Graphics.DirectX;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.Core;
using Microsoft.UI.Composition.Diagnostics;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Windows.Graphics;
using Xunit;
using Color = global::Windows.UI.Color;
using Shot = Gtk4.WinUI.Tests.CompositionEffectBrushTests.Pixels;

namespace Gtk4.WinUI.Tests;

/// <summary>Drawing surfaces, the graphics device and the small platform objects of the composition layer.</summary>
public sealed class CompositionSurfaceTests : GtkTestBase
{
	readonly Compositor _c = new Compositor();

	static void Near((int A, int R, int G, int B) actual, int a, int r, int g, int b, int tolerance, string what) =>
		CompositionEffectBrushTests.Near(actual, a, r, g, b, tolerance, what);

	static void Fill(CompositionDrawingSurface surface, double r, double g, double b, RectInt32? area = null) =>
		surface.Draw(cr =>
		{
			cr.SetSourceRGBA(r, g, b, 1);
			var rect = area ?? new RectInt32(0, 0, (int)surface.Size.Width, (int)surface.Size.Height);
			cr.Rectangle(rect.X, rect.Y, rect.Width, rect.Height);
			cr.Fill();
		});

	CompositionDrawingSurface Surface(int width, int height) => _c.CreateGraphicsDevice().CreateDrawingSurface2(
		new SizeInt32(width, height), DirectXPixelFormat.B8G8R8A8UIntNormalized, DirectXAlphaMode.Premultiplied);

	// ---- drawing surfaces ------------------------------------------------------------------------------------

	[Fact]
	public void A_drawing_surface_reports_what_it_was_made_with()
	{
		Run(() =>
		{
			var device = _c.CreateGraphicsDevice();
			var surface = device.CreateDrawingSurface(new global::Windows.Foundation.Size(30.2, 20),
				DirectXPixelFormat.R16G16B16A16Float, DirectXAlphaMode.Straight);
			Assert.Equal(new SizeInt32(31, 20), surface.SizeInt32);
			Assert.Equal(31.0, surface.Size.Width);
			Assert.Equal(20.0, surface.Size.Height);
			Assert.Equal(DirectXPixelFormat.R16G16B16A16Float, surface.PixelFormat);
			Assert.Equal(DirectXAlphaMode.Straight, surface.AlphaMode);
			Assert.IsAssignableFrom<ICompositionSurface>(surface);
			Assert.Throws<ArgumentOutOfRangeException>(() => Surface(-1, 5));
		});
	}

	[Fact]
	public void A_surface_brush_draws_the_pixels_put_into_the_surface()
	{
		Run(() =>
		{
			var surface = Surface(20, 20);
			Fill(surface, 1, 0, 0);
			var sprite = _c.CreateSpriteVisual();
			sprite.Size = new Vector2(40, 40);
			sprite.Brush = _c.CreateSurfaceBrush(surface);
			var root = _c.CreateContainerVisual();
			root.Children.InsertAtTop(sprite);
			Near(new Shot(root, 40, 40).At(20, 20), 255, 255, 0, 0, 1, "red");
			Fill(surface, 0, 0, 1);
			Near(new Shot(root, 40, 40).At(20, 20), 255, 0, 0, 255, 1, "blue after drawing again");
		});
	}

	[Fact]
	public void Drawing_into_a_surface_raises_a_repaint_of_the_trees_that_show_it()
	{
		Run(() =>
		{
			var surface = Surface(10, 10);
			var brush = _c.CreateSurfaceBrush(surface);
			var sprite = _c.CreateSpriteVisual();
			sprite.Brush = brush;
			long before = CompositionChanges.Stamp;
			Fill(surface, 0, 1, 0);
			Assert.True(CompositionChanges.Stamp > before);
		});
	}

	[Fact]
	public void Resize_keeps_the_overlapping_content_and_leaves_the_new_area_transparent()
	{
		Run(() =>
		{
			var surface = Surface(10, 10);
			Fill(surface, 1, 0, 0);
			surface.Resize(new SizeInt32(20, 5));
			Assert.Equal(new SizeInt32(20, 5), surface.SizeInt32);
			Near(surface.PixelAt(5, 2).ToTuple(), 255, 255, 0, 0, 1, "kept");
			Near(surface.PixelAt(15, 2).ToTuple(), 0, 0, 0, 0, 0, "new");
			Assert.Throws<ArgumentOutOfRangeException>(() => surface.Resize(new SizeInt32(-1, 3)));
		});
	}

	[Fact]
	public void Scroll_moves_the_content_and_only_the_clipped_part_is_written()
	{
		Run(() =>
		{
			var surface = Surface(40, 10);
			Fill(surface, 1, 0, 0, new RectInt32(0, 0, 10, 10));
			surface.Scroll(new PointInt32(20, 0));
			Near(surface.PixelAt(25, 5).ToTuple(), 255, 255, 0, 0, 1, "moved");
			Near(surface.PixelAt(35, 5).ToTuple(), 0, 0, 0, 0, 0, "beyond the moved content");
			Near(surface.PixelAt(5, 5).ToTuple(), 255, 255, 0, 0, 1, "the exposed pixels keep their old value");
		});
	}

	[Fact]
	public void Scroll_of_a_rectangle_leaves_the_rest_alone()
	{
		Run(() =>
		{
			var surface = Surface(40, 10);
			Fill(surface, 1, 0, 0, new RectInt32(0, 0, 10, 10));
			Fill(surface, 0, 0, 1, new RectInt32(30, 0, 10, 10));
			surface.Scroll(new PointInt32(10, 0), new RectInt32(0, 0, 10, 10));
			Near(surface.PixelAt(15, 5).ToTuple(), 255, 255, 0, 0, 1, "the rectangle moved");
			Near(surface.PixelAt(35, 5).ToTuple(), 255, 0, 0, 255, 1, "outside it nothing changed");
		});
	}

	[Fact]
	public void Scroll_with_a_clip_writes_only_inside_the_clip()
	{
		Run(() =>
		{
			var surface = Surface(40, 10);
			Fill(surface, 1, 0, 0, new RectInt32(0, 0, 10, 10));
			surface.ScrollWithClip(new PointInt32(20, 0), new RectInt32(0, 0, 25, 10));
			Near(surface.PixelAt(22, 5).ToTuple(), 255, 255, 0, 0, 1, "inside the clip");
			Near(surface.PixelAt(28, 5).ToTuple(), 0, 0, 0, 0, 0, "outside the clip");
			surface.ScrollWithClip(new PointInt32(0, 0), new RectInt32(0, 0, 40, 10), new RectInt32(0, 0, 5, 5));
		});
	}

	[Fact]
	public void A_virtual_surface_discards_what_is_outside_the_trimmed_rectangles()
	{
		Run(() =>
		{
			var device = _c.CreateGraphicsDevice();
			var surface = device.CreateVirtualDrawingSurface(new SizeInt32(30, 10), DirectXPixelFormat.B8G8R8A8UIntNormalized,
				DirectXAlphaMode.Premultiplied);
			Fill(surface, 1, 0, 0);
			surface.Trim(new[] { new RectInt32(0, 0, 10, 10), new RectInt32(20, 0, 10, 10) });
			Near(surface.PixelAt(5, 5).ToTuple(), 255, 255, 0, 0, 1, "first kept");
			Near(surface.PixelAt(15, 5).ToTuple(), 0, 0, 0, 0, 0, "between: gone");
			Near(surface.PixelAt(25, 5).ToTuple(), 255, 255, 0, 0, 1, "second kept");
			Assert.IsAssignableFrom<CompositionDrawingSurface>(surface);
			Assert.Throws<ArgumentNullException>(() => surface.Trim(null!));
		});
	}

	[Fact]
	public void A_mipmap_surface_has_a_level_chain_down_to_one_pixel()
	{
		Run(() =>
		{
			var device = _c.CreateGraphicsDevice();
			var mipmap = device.CreateMipmapSurface(new SizeInt32(64, 16), DirectXPixelFormat.B8G8R8A8UIntNormalized,
				DirectXAlphaMode.Premultiplied);
			Assert.Equal(7u, mipmap.LevelCount);
			Assert.Equal(new SizeInt32(64, 16), mipmap.SizeInt32);
			Assert.Equal(new SizeInt32(32, 8), mipmap.GetDrawingSurfaceForLevel(1).SizeInt32);
			Assert.Equal(new SizeInt32(1, 1), mipmap.GetDrawingSurfaceForLevel(6).SizeInt32);
			Assert.Equal(new SizeInt32(4, 1), mipmap.GetDrawingSurfaceForLevel(4).SizeInt32);
			Assert.Throws<ArgumentOutOfRangeException>(() => mipmap.GetDrawingSurfaceForLevel(7));
			Assert.Equal(DirectXAlphaMode.Premultiplied, mipmap.AlphaMode);
			Assert.Equal(DirectXPixelFormat.B8G8R8A8UIntNormalized, mipmap.PixelFormat);
			Assert.IsAssignableFrom<ICompositionSurface>(mipmap);
		});
	}

	[Fact]
	public void A_surface_brush_draws_level_zero_of_a_mipmap_surface()
	{
		Run(() =>
		{
			var device = _c.CreateGraphicsDevice();
			var mipmap = device.CreateMipmapSurface(new SizeInt32(8, 8), DirectXPixelFormat.B8G8R8A8UIntNormalized,
				DirectXAlphaMode.Premultiplied);
			Fill(mipmap.GetDrawingSurfaceForLevel(0), 0, 1, 0);
			var sprite = _c.CreateSpriteVisual();
			sprite.Size = new Vector2(16, 16);
			sprite.Brush = _c.CreateSurfaceBrush(mipmap);
			var root = _c.CreateContainerVisual();
			root.Children.InsertAtTop(sprite);
			Near(new Shot(root, 16, 16).At(8, 8), 255, 0, 255, 0, 1, "green");
		});
	}

	sealed class Facade : ICompositionSurface, ICompositionSurfaceFacade
	{
		public ICompositionSurface? Real { get; set; }

		public ICompositionSurface GetRealSurface() => Real!;
	}

	[Fact]
	public void A_facade_stands_for_the_surface_it_returns()
	{
		Run(() =>
		{
			var surface = Surface(10, 10);
			Fill(surface, 1, 1, 0);
			var sprite = _c.CreateSpriteVisual();
			sprite.Size = new Vector2(10, 10);
			sprite.Brush = _c.CreateSurfaceBrush(new Facade { Real = surface });
			var root = _c.CreateContainerVisual();
			root.Children.InsertAtTop(sprite);
			Near(new Shot(root, 10, 10).At(5, 5), 255, 255, 255, 0, 1, "yellow");
		});
	}

	[Fact]
	public void The_device_captures_a_visual_into_a_new_surface()
	{
		Run(() =>
		{
			var device = _c.CreateGraphicsDevice();
			var sprite = _c.CreateSpriteVisual();
			sprite.Offset = new Vector3(50, 50, 0);
			sprite.Size = new Vector2(20, 20);
			sprite.Brush = _c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
			var captured = device.CaptureAsync(sprite, new SizeInt32(30, 30), DirectXPixelFormat.B8G8R8A8UIntNormalized,
				DirectXAlphaMode.Premultiplied, 1f);
			var surface = Assert.IsType<CompositionDrawingSurface>(captured.GetResults());
			Assert.Equal(new SizeInt32(30, 30), surface.SizeInt32);
			Near(surface.PixelAt(10, 10).ToTuple(), 255, 0, 0, 255, 1, "inside the visual");
			Near(surface.PixelAt(25, 25).ToTuple(), 0, 0, 0, 0, 0, "outside the visual");
			Assert.Throws<ArgumentNullException>(() => device.CaptureAsync(null!, new SizeInt32(1, 1),
				DirectXPixelFormat.B8G8R8A8UIntNormalized, DirectXAlphaMode.Premultiplied, 1f));
		});
	}

	[Fact]
	public void The_rendering_device_replaced_event_carries_the_device()
	{
		Run(() =>
		{
			var device = _c.CreateGraphicsDevice();
			CompositionGraphicsDevice? sender = null;
			RenderingDeviceReplacedEventArgs? args = null;
			device.RenderingDeviceReplaced += (s, e) =>
			{
				sender = s;
				args = e;
			};
			device.RaiseRenderingDeviceReplaced();
			Assert.Same(device, sender);
			Assert.Same(device, args!.GraphicsDevice);
			device.Trim();
		});
	}

	// ---- the platform objects --------------------------------------------------------------------------------

	[Fact]
	public void The_api_information_and_the_engine_answer_for_the_in_process_engine()
	{
		Assert.True(CompositionApiInformation.ApiVersion > 0);
		Assert.True(CompositionEngine.TrySetProcessEngine(CompositionEngineType.InProcess));
		Assert.False(CompositionEngine.TrySetProcessEngine(CompositionEngineType.System));
		var visual = _c.CreateContainerVisual();
		Assert.Same(visual, CompositionEngine.GetForInProcessEngine(visual));
		Assert.Throws<NotSupportedException>(() => CompositionEngine.GetForSystemEngine(visual));
		Assert.Throws<ArgumentNullException>(() => CompositionEngine.GetForInProcessEngine(null!));
	}

	[Fact]
	public void The_compositor_controller_asks_for_one_commit_after_a_change()
	{
		using var controller = new CompositorController();
		int needed = 0;
		controller.CommitNeeded += (s, e) => needed++;
		var compositor = controller.Compositor;
		Assert.NotNull(compositor);
		var visual = compositor.CreateSpriteVisual();
		Assert.Equal(0, needed);
		visual.Opacity = 0.5f;
		visual.Opacity = 0.25f;
		Assert.Equal(1, needed);
		controller.Commit();
		visual.Opacity = 0.75f;
		Assert.Equal(2, needed);
		Assert.Equal(global::Windows.Foundation.AsyncStatus.Completed, controller.EnsurePreviousCommitCompletedAsync().Status);
		Assert.Equal(global::Windows.Foundation.AsyncStatus.Completed, compositor.RequestCommitAsync().Status);
		new Compositor().CreateSpriteVisual().Opacity = 0.1f;
		Assert.Equal(2, needed);
	}

	[Fact]
	public void A_disposed_compositor_controller_refuses_further_commits()
	{
		var controller = new CompositorController();
		controller.Dispose();
		controller.Dispose();
		Assert.Throws<ObjectDisposedException>(() => controller.Commit());
		Assert.Throws<ObjectDisposedException>(() => controller.EnsurePreviousCommitCompletedAsync());
	}

	[Fact]
	public void The_debug_settings_are_one_per_compositor_and_record_the_heat_maps_asked_for()
	{
		var settings = CompositionDebugSettings.TryGetSettings(_c);
		Assert.Same(settings, CompositionDebugSettings.TryGetSettings(_c));
		Assert.NotSame(settings, CompositionDebugSettings.TryGetSettings(new Compositor()));
		var visual = _c.CreateContainerVisual();
		settings.HeatMaps.ShowRedraw(visual);
		settings.HeatMaps.ShowOverdraw(visual, CompositionDebugOverdrawContentKinds.Effects | CompositionDebugOverdrawContentKinds.Shadows);
		settings.HeatMaps.ShowMemoryUsage(visual);
		settings.HeatMaps.Hide(visual);
		Assert.Throws<ArgumentNullException>(() => settings.HeatMaps.ShowRedraw(null!));
		Assert.Throws<ArgumentNullException>(() => CompositionDebugSettings.TryGetSettings(null!));
		Assert.Equal(4294967295u, (uint)CompositionDebugOverdrawContentKinds.All);
	}

	[Fact]
	public void An_element_is_a_visual_element_and_gives_its_visual()
	{
		Run(() =>
		{
			var element = new Grid();
			Assert.IsAssignableFrom<IVisualElement>(element);
			var two = Assert.IsAssignableFrom<IVisualElement2>(element);
			Assert.Same(ElementCompositionPreview.GetElementVisual(element), two.GetVisualInternal());
			Assert.Same(ElementCompositionPreview.GetElementVisual(element), element.GetVisualInternal());
		});
	}

	[Fact]
	public void A_surface_beyond_the_size_cap_is_refused_without_a_large_allocation()
	{
		Run(() =>
		{
			var device = _c.CreateGraphicsDevice();
			const DirectXPixelFormat format = DirectXPixelFormat.B8G8R8A8UIntNormalized;
			const DirectXAlphaMode alpha = DirectXAlphaMode.Premultiplied;
			Assert.Throws<ArgumentOutOfRangeException>(() =>
				device.CreateDrawingSurface2(new SizeInt32(20000, 20000), format, alpha));
			Assert.Throws<ArgumentOutOfRangeException>(() =>
				device.CreateDrawingSurface2(new SizeInt32(40000, 1), format, alpha));
			Assert.Throws<ArgumentOutOfRangeException>(() =>
				device.CreateVirtualDrawingSurface(new SizeInt32(100000, 100000), format, alpha));
			Assert.Throws<ArgumentOutOfRangeException>(() =>
				device.CreateMipmapSurface(new SizeInt32(20000, 20000), format, alpha));
			var visual = _c.CreateSpriteVisual();
			Assert.Throws<ArgumentOutOfRangeException>(() =>
				device.CaptureAsync(visual, new SizeInt32(20000, 20000), format, alpha, 1f));
			var surface = Surface(10, 10);
			Assert.Throws<ArgumentOutOfRangeException>(() => surface.Resize(new SizeInt32(20000, 20000)));
			Assert.Equal(new SizeInt32(10, 10), surface.SizeInt32);
			var largest = Surface(4096, 3000);
			Assert.Equal(new SizeInt32(4096, 3000), largest.SizeInt32);
		});
	}

	[Fact]
	public void A_brush_reads_the_pixels_a_surface_draws_after_they_change_without_a_copy_per_paint()
	{
		Run(() =>
		{
			var surface = Surface(10, 10);
			Fill(surface, 1, 0, 0);
			var brush = _c.CreateSurfaceBrush(surface);
			var sprite = _c.CreateSpriteVisual();
			sprite.Size = new Vector2(10, 10);
			sprite.Brush = brush;
			var root = _c.CreateContainerVisual();
			root.Children.InsertAtTop(sprite);
			Near(new Shot(root, 10, 10).At(5, 5), 255, 255, 0, 0, 1, "first paint");
			Fill(surface, 0, 0, 1);
			Near(new Shot(root, 10, 10).At(5, 5), 255, 0, 0, 255, 1, "after the surface changed");
		});
	}
}

static class PixelTupleExtensions
{
	public static (int A, int R, int G, int B) ToTuple(this (byte A, byte R, byte G, byte B) p) => (p.A, p.R, p.G, p.B);
}
