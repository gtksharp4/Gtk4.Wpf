using System;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Composition;
using Xunit;
using Color = global::Windows.UI.Color;
using Shot = Gtk4.WinUI.Tests.CompositionEffectBrushTests.Pixels;

namespace Gtk4.WinUI.Tests;

/// <summary>Projected shadows: casters, receivers and the light, read back from the pixels on the receiver.</summary>
public sealed class CompositionProjectedShadowTests : GtkTestBase
{
	static readonly Color White = Color.FromArgb(255, 255, 255, 255);
	static readonly Color Red = Color.FromArgb(255, 255, 0, 0);

	readonly Compositor _c = new Compositor();

	static void Near((int A, int R, int G, int B) actual, int a, int r, int g, int b, int tolerance, string what) =>
		CompositionEffectBrushTests.Near(actual, a, r, g, b, tolerance, what);

	/// <summary>A 100 by 100 white receiver and a 20 by 20 red caster 20 above it at (40, 40).</summary>
	sealed class Scene
	{
		public ContainerVisual Root = null!;
		public SpriteVisual Receiver = null!;
		public SpriteVisual Casting = null!;
		public CompositionProjectedShadow Shadow = null!;
		public CompositionProjectedShadowCaster Caster = null!;
		public CompositionProjectedShadowReceiver ReceiverEntry = null!;
	}

	Scene Build(CompositionLight light, float height = 20f)
	{
		var scene = new Scene { Root = _c.CreateContainerVisual() };
		scene.Receiver = _c.CreateSpriteVisual();
		scene.Receiver.Size = new Vector2(100, 100);
		scene.Receiver.Brush = _c.CreateColorBrush(White);
		scene.Casting = _c.CreateSpriteVisual();
		scene.Casting.Offset = new Vector3(40, 40, height);
		scene.Casting.Size = new Vector2(20, 20);
		scene.Casting.Brush = _c.CreateColorBrush(Red);
		scene.Root.Children.InsertAtTop(scene.Receiver);
		scene.Root.Children.InsertAtTop(scene.Casting);
		scene.Shadow = _c.CreateProjectedShadow();
		scene.Shadow.LightSource = light;
		scene.Caster = _c.CreateProjectedShadowCaster();
		scene.Caster.CastingVisual = scene.Casting;
		scene.Shadow.Casters.InsertAtTop(scene.Caster);
		scene.ReceiverEntry = _c.CreateProjectedShadowReceiver();
		scene.ReceiverEntry.ReceivingVisual = scene.Receiver;
		scene.Shadow.Receivers.Add(scene.ReceiverEntry);
		return scene;
	}

	DistantLight Distant(float x, float y, float z)
	{
		var light = _c.CreateDistantLight();
		light.Direction = new Vector3(x, y, z);
		return light;
	}

	[Fact]
	public void The_projected_shadow_objects_have_their_defaults_and_are_made_by_the_compositor()
	{
		var shadow = _c.CreateProjectedShadow();
		Assert.Null(shadow.LightSource);
		Assert.Equal(0, shadow.Casters.Count);
		Assert.Equal(0, shadow.Receivers.Count);
		Assert.Equal(0f, shadow.BlurRadiusMultiplier);
		Assert.Equal(0f, shadow.MinBlurRadius);
		Assert.Equal(float.MaxValue, shadow.MaxBlurRadius);
		Assert.Null(_c.CreateProjectedShadowCaster().CastingVisual);
		Assert.Null(_c.CreateProjectedShadowCaster().Brush);
		Assert.Null(_c.CreateProjectedShadowReceiver().ReceivingVisual);
		Assert.Equal(3, CompositionProjectedShadowCasterCollection.MaxRespectedCasters);
	}

	[Fact]
	public void The_caster_collection_keeps_its_order_and_a_caster_once()
	{
		var shadow = _c.CreateProjectedShadow();
		var a = _c.CreateProjectedShadowCaster();
		var b = _c.CreateProjectedShadowCaster();
		var d = _c.CreateProjectedShadowCaster();
		var e = _c.CreateProjectedShadowCaster();
		shadow.Casters.InsertAtTop(a);
		shadow.Casters.InsertAtTop(b);
		shadow.Casters.InsertAtBottom(d);
		Assert.Equal(new[] { d, a, b }, shadow.Casters.ToArray());
		shadow.Casters.InsertAbove(e, d);
		Assert.Equal(new[] { d, e, a, b }, shadow.Casters.ToArray());
		shadow.Casters.InsertBelow(e, b);
		Assert.Equal(new[] { d, a, e, b }, shadow.Casters.ToArray());
		Assert.Equal(4, shadow.Casters.Count);
		shadow.Casters.Remove(a);
		Assert.Equal(new[] { d, e, b }, shadow.Casters.ToArray());
		Assert.Throws<ArgumentException>(() => shadow.Casters.InsertAbove(_c.CreateProjectedShadowCaster(), a));
		Assert.Throws<ArgumentNullException>(() => shadow.Casters.InsertAtTop(null!));
		shadow.Casters.RemoveAll();
		Assert.Equal(0, shadow.Casters.Count);
	}

	[Fact]
	public void The_receiver_collection_holds_a_receiver_once()
	{
		var shadow = _c.CreateProjectedShadow();
		var receiver = _c.CreateProjectedShadowReceiver();
		shadow.Receivers.Add(receiver);
		shadow.Receivers.Add(receiver);
		Assert.Equal(1, shadow.Receivers.Count);
		Assert.Throws<ArgumentNullException>(() => shadow.Receivers.Add(null!));
		shadow.Receivers.Remove(receiver);
		Assert.Equal(0, shadow.Receivers.Count);
		shadow.Receivers.Add(receiver);
		shadow.Receivers.RemoveAll();
		Assert.Equal(0, shadow.Receivers.Count);
	}

	[Fact]
	public void A_distant_light_shifts_the_shadow_by_the_height_along_its_direction()
	{
		Run(() =>
		{
			var scene = Build(Distant(1, 0, -1));
			var pixels = new Shot(scene.Root, 100, 100);
			Near(pixels.At(70, 50), 255, 128, 128, 128, 3, "the shadow right of the caster, half black over white");
			Near(pixels.At(50, 50), 255, 255, 0, 0, 1, "the caster is drawn over its shadow");
			Near(pixels.At(10, 10), 255, 255, 255, 255, 0, "away from it");
			Near(pixels.At(85, 50), 255, 255, 255, 255, 0, "beyond the shadow");
			Near(pixels.At(70, 30), 255, 255, 255, 255, 0, "above the shadow");
		});
	}

	[Fact]
	public void A_light_straight_above_puts_the_shadow_under_the_caster()
	{
		Run(() =>
		{
			var scene = Build(Distant(0, 0, -1));
			scene.Casting.Brush = null!;
			scene.Caster.Brush = _c.CreateColorBrush(White);
			var pixels = new Shot(scene.Root, 100, 100);
			Near(pixels.At(50, 50), 255, 128, 128, 128, 3, "right under the caster");
			Near(pixels.At(70, 50), 255, 255, 255, 255, 0, "beside it");
		});
	}

	[Fact]
	public void A_point_light_scales_the_shadow_about_the_point_under_it()
	{
		Run(() =>
		{
			var light = _c.CreatePointLight();
			light.Offset = new Vector3(50, 50, 100);
			var scene = Build(light);
			var pixels = new Shot(scene.Root, 100, 100);
			Near(pixels.At(38, 50), 255, 128, 128, 128, 3, "the enlarged shadow reaches x = 37.5");
			Near(pixels.At(61, 50), 255, 128, 128, 128, 3, "and x = 62.5");
			Near(pixels.At(35, 50), 255, 255, 255, 255, 0, "not further");
			Near(pixels.At(65, 50), 255, 255, 255, 255, 0, "not further");
		});
	}

	[Fact]
	public void A_light_below_the_caster_or_an_ambient_light_casts_no_shadow()
	{
		Run(() =>
		{
			var low = _c.CreatePointLight();
			low.Offset = new Vector3(50, 50, 10);
			Near(new Shot(Build(low).Root, 100, 100).At(38, 50), 255, 255, 255, 255, 0, "a light under the caster");
			var ambient = _c.CreateAmbientLight();
			Near(new Shot(Build(ambient).Root, 100, 100).At(70, 50), 255, 255, 255, 255, 0, "ambient");
			var scene = Build(Distant(1, 0, -1));
			scene.Shadow.LightSource.IsEnabled = false;
			Near(new Shot(scene.Root, 100, 100).At(70, 50), 255, 255, 255, 255, 0, "disabled");
			var up = Build(Distant(1, 0, 1));
			Near(new Shot(up.Root, 100, 100).At(70, 50), 255, 255, 255, 255, 0, "a light shining away from the receiver");
		});
	}

	[Fact]
	public void A_caster_that_is_not_above_the_receiver_casts_nothing()
	{
		Run(() =>
		{
			var scene = Build(Distant(1, 0, -1), height: 0f);
			Near(new Shot(scene.Root, 100, 100).At(70, 50), 255, 255, 255, 255, 0, "level with the receiver");
			scene.Casting.Offset = new Vector3(40, 40, -5);
			Near(new Shot(scene.Root, 100, 100).At(70, 50), 255, 255, 255, 255, 0, "below it");
		});
	}

	[Fact]
	public void A_receiver_that_is_not_listed_shows_no_shadow_and_removing_it_clears_the_shadow()
	{
		Run(() =>
		{
			var scene = Build(Distant(1, 0, -1));
			Near(new Shot(scene.Root, 100, 100).At(70, 50), 255, 128, 128, 128, 3, "listed");
			scene.Shadow.Receivers.Remove(scene.ReceiverEntry);
			Near(new Shot(scene.Root, 100, 100).At(70, 50), 255, 255, 255, 255, 0, "removed");
		});
	}

	[Fact]
	public void The_blur_radius_follows_the_height_between_its_limits()
	{
		Run(() =>
		{
			var scene = Build(Distant(1, 0, -1));
			scene.Shadow.BlurRadiusMultiplier = 0.2f;
			var soft = new Shot(scene.Root, 100, 100);
			var edge = soft.At(79, 50);
			Assert.True(edge.R > 128 && edge.R < 255, "the edge of the shadow is soft");
			Near(soft.At(70, 50), 255, 128, 128, 128, 6, "still dark in the middle of it");
			scene.Shadow.MaxBlurRadius = 0f;
			var hard = new Shot(scene.Root, 100, 100);
			Near(hard.At(82, 50), 255, 255, 255, 255, 0, "a zero maximum makes it hard");
		});
	}

	[Fact]
	public void The_casters_brush_gives_the_silhouette_when_it_is_set()
	{
		Run(() =>
		{
			var scene = Build(Distant(1, 0, -1));
			scene.Casting.Brush = null!;
			scene.Casting.Opacity = 0f;
			scene.Caster.Brush = _c.CreateColorBrush(Red);
			var pixels = new Shot(scene.Root, 100, 100);
			Near(pixels.At(70, 50), 255, 128, 128, 128, 3, "the brush shaped the shadow");
		});
	}

	[Fact]
	public void The_light_intensity_scales_the_darkness_of_the_shadow()
	{
		Run(() =>
		{
			var light = Distant(1, 0, -1);
			light.Intensity = 0.5f;
			var scene = Build(light);
			Near(new Shot(scene.Root, 100, 100).At(70, 50), 255, 191, 191, 191, 3, "a quarter black");
		});
	}

	[Fact]
	public void A_receiver_that_is_also_the_caster_does_not_recurse()
	{
		Run(() =>
		{
			var scene = Build(Distant(1, 0, -1));
			scene.Caster.CastingVisual = scene.Receiver;
			var pixels = new Shot(scene.Root, 100, 100);
			Near(pixels.At(10, 10), 255, 255, 255, 255, 0, "no shadow, no crash");
		});
	}

	[Fact]
	public void Only_the_top_casters_are_drawn()
	{
		Run(() =>
		{
			var scene = Build(Distant(1, 0, -1));
			scene.Caster.CastingVisual = null!;
			var extra = new CompositionProjectedShadowCaster[3];
			for (int i = 0; i < 3; i++)
			{
				var visual = _c.CreateSpriteVisual();
				visual.Offset = new Vector3(5 + i * 5, 5, 20);
				visual.Size = new Vector2(3, 3);
				visual.Brush = _c.CreateColorBrush(Red);
				scene.Root.Children.InsertAtTop(visual);
				extra[i] = _c.CreateProjectedShadowCaster();
				extra[i].CastingVisual = visual;
				scene.Shadow.Casters.InsertAtTop(extra[i]);
			}
			var pixels = new Shot(scene.Root, 100, 100);
			// The casters sit at x = 5, 10 and 15; their shadows 20 to the right.
			Near(pixels.At(26, 6), 255, 128, 128, 128, 3, "shadow of the first of three");
			var wide = _c.CreateProjectedShadowCaster();
			var far = _c.CreateSpriteVisual();
			far.Offset = new Vector3(60, 80, 20);
			far.Size = new Vector2(3, 3);
			far.Brush = _c.CreateColorBrush(Red);
			scene.Root.Children.InsertAtTop(far);
			wide.CastingVisual = far;
			scene.Shadow.Casters.InsertAtBottom(wide);
			Near(new Shot(scene.Root, 100, 100).At(81, 81), 255, 255, 255, 255, 0, "the bottom caster is beyond the limit");
		});
	}
}
