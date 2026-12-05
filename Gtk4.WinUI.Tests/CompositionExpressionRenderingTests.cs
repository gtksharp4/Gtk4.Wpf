using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>Expression-driven composition drawn in real windows, read back from the rendered pixels.</summary>
public class CompositionExpressionRenderingTests : GtkTestBase, IDisposable
{
	static readonly Color Red = Color.FromArgb(255, 255, 0, 0);

	public CompositionExpressionRenderingTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static void Step(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	static bool IsRed((byte A, byte R, byte G, byte B) c) => c.R > 200 && c.G < 60 && c.B < 60;

	static bool IsBackground((byte A, byte R, byte G, byte B) c) => c.R > 200 && c.G > 200 && c.B > 200
		|| c.R < 60 && c.G < 60 && c.B < 60;

	static (WidgetPixels Pixels, int X, int Y) Snap(Window window, FrameworkElement element)
	{
		Pump(() => false, 400);
		var pixels = WidgetPixels.Capture(window.Peer.Widget);
		Assert.True(element.Peer.Widget.ComputeBounds(window.Peer.Widget, out var bounds), "no bounds");
		return (pixels, (int)Math.Round(bounds.X), (int)Math.Round(bounds.Y));
	}

	static Window Show(FrameworkElement element)
	{
		element.HorizontalAlignment = HorizontalAlignment.Left;
		element.VerticalAlignment = VerticalAlignment.Top;
		var window = new Window { NoActivate = true, Content = element };
		window.Activate();
		Assert.True(Pump(() => element.Peer.Widget.IsMapped && element.Peer.Widget.Width > 0), "not laid out");
		return window;
	}

	[Fact]
	public void A_sprite_follows_an_expression_that_reads_a_property_set()
	{
		Run(() =>
		{
			var element = new Border { Width = 200, Height = 100 };
			var window = Show(element);
			try
			{
				var compositor = window.Compositor;
				var set = compositor.CreatePropertySet();
				set.InsertScalar("X", 10f);
				var sprite = compositor.CreateSpriteVisual();
				sprite.Brush = compositor.CreateColorBrush(Red);
				sprite.Size = new Vector2(30, 30);
				var expression = compositor.CreateExpressionAnimation("Vector3(s.X, 20, 0)");
				expression.SetReferenceParameter("s", set);
				sprite.StartAnimation("Offset", expression);
				ElementCompositionPreview.SetElementChildVisual(element, sprite);
				var (pixels, x, y) = Snap(window, element);
				Assert.True(IsRed(pixels.At(x + 20, y + 30)), "at the start");
				Assert.True(IsBackground(pixels.At(x + 120, y + 30)), "not yet there");
				set.InsertScalar("X", 120f);
				Step(16);
				(pixels, x, y) = Snap(window, element);
				Assert.True(IsBackground(pixels.At(x + 20, y + 30)), "left the start");
				Assert.True(IsRed(pixels.At(x + 130, y + 30)), "arrived");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_spring_moves_a_sprite_to_its_final_position()
	{
		Run(() =>
		{
			var element = new Border { Width = 200, Height = 100 };
			var window = Show(element);
			try
			{
				var compositor = window.Compositor;
				var sprite = compositor.CreateSpriteVisual();
				sprite.Brush = compositor.CreateColorBrush(Red);
				sprite.Size = new Vector2(30, 30);
				ElementCompositionPreview.SetElementChildVisual(element, sprite);
				var spring = compositor.CreateSpringVector3Animation();
				spring.DampingRatio = 1f;
				spring.Period = TimeSpan.FromMilliseconds(200);
				spring.FinalValue = new Vector3(150, 40, 0);
				sprite.StartAnimation("Offset", spring);
				for (int i = 0; i < 100; i++)
					Step(16);
				var (pixels, x, y) = Snap(window, element);
				Assert.True(IsRed(pixels.At(x + 165, y + 55)), "at the final position");
				Assert.True(IsBackground(pixels.At(x + 15, y + 15)), "not at the start");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void An_animated_visual_player_draws_its_visual_and_moves_it_with_the_progress()
	{
		Run(() =>
		{
			var source = new FakeSource();
			var player = new AnimatedVisualPlayer { Width = 100, Height = 100, AutoPlay = false, Source = source };
			var window = Show(player);
			try
			{
				player.SetProgress(0);
				Step(16);
				var (pixels, x, y) = Snap(window, player);
				Assert.True(IsRed(pixels.At(x + 10, y + 10)), "sprite at progress 0");
				Assert.True(IsBackground(pixels.At(x + 50, y + 10)), "nothing in the middle yet");
				player.SetProgress(0.5);
				Step(16);
				(pixels, x, y) = Snap(window, player);
				Assert.True(IsBackground(pixels.At(x + 10, y + 10)), "sprite left");
				Assert.True(IsRed(pixels.At(x + 50, y + 10)), "sprite at progress 0.5");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void An_animated_visual_player_scales_its_visual_to_the_stretch()
	{
		Run(() =>
		{
			var source = new FakeSource();
			var player = new AnimatedVisualPlayer { Width = 200, Height = 200, AutoPlay = false, Source = source };
			var window = Show(player);
			try
			{
				player.SetProgress(0);
				Step(16);
				var (pixels, x, y) = Snap(window, player);
				// The 20 x 20 sprite is 40 x 40 when the 100 x 100 visual is scaled to 200 x 200.
				Assert.True(IsRed(pixels.At(x + 30, y + 30)), "inside the scaled sprite");
				Assert.True(IsBackground(pixels.At(x + 50, y + 30)), "beyond the scaled sprite");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_scroll_viewers_manipulation_property_set_follows_the_scroll_offset_and_feeds_expressions()
	{
		Run(() =>
		{
			var viewer = new ScrollViewer { Width = 200, Height = 100, Content = new Border { Height = 1000, Width = 100 } };
			var window = Show(viewer);
			try
			{
				var set = ElementCompositionPreview.GetScrollViewerManipulationPropertySet(viewer);
				Assert.Same(set, ElementCompositionPreview.GetScrollViewerManipulationPropertySet(viewer));
				set.TryGetVector3("Translation", out var start);
				Assert.Equal(Vector3.Zero, start);
				set.TryGetVector3("Scale", out var scale);
				Assert.Equal(new Vector3(1, 1, 1), scale);
				set.TryGetVector3("Pan", out var pan);
				Assert.Equal(Vector3.Zero, pan);
				set.TryGetVector3("CenterPoint", out var center);
				Assert.Equal(Vector3.Zero, center);
				set.TryGetMatrix4x4("Matrix", out var matrix);
				Assert.Equal(Matrix4x4.Identity, matrix);
				var follower = window.Compositor.CreateSpriteVisual();
				var expression = window.Compositor.CreateExpressionAnimation("-scroll.Translation.Y / 10");
				expression.SetReferenceParameter("scroll", set);
				follower.StartAnimation("Opacity", expression);
				Assert.Equal(0f, follower.Opacity);
				viewer.ScrollToVerticalOffset(120);
				Assert.True(Pump(() => viewer.VerticalOffset >= 120), "did not scroll");
				Assert.True(Pump(() =>
				{
					set.TryGetVector3("Translation", out var t);
					return t.Y == -120;
				}), "the property set did not follow");
				Step(16);
				Assert.Equal(12f, follower.Opacity, 3);
				set.TryGetVector3("Pan", out var panned);
				Assert.Equal(-120f, panned.Y);
				set.TryGetMatrix4x4("Matrix", out var scrolled);
				Assert.Equal(-120f, scrolled.M42);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void The_manipulation_property_set_needs_a_scroll_viewer()
	{
		Run(() => Assert.Throws<ArgumentNullException>(
			() => ElementCompositionPreview.GetScrollViewerManipulationPropertySet(null!)));
	}
}
