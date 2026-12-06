using System;
using System.Linq;
using System.Numerics;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.Effects;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Graphics.Effects;
using Xunit;
using Color = global::Windows.UI.Color;
using Shot = Gtk4.WinUI.Tests.CompositionEffectBrushTests.Pixels;

namespace Gtk4.WinUI.Tests;

/// <summary>Composition lights, the scene lighting effect and XamlLight, read back from the pixels they light.</summary>
public sealed class CompositionLightTests : GtkTestBase, IDisposable
{
	static readonly Color Gray = Color.FromArgb(255, 128, 128, 128);
	static readonly Color White = Color.FromArgb(255, 255, 255, 255);

	readonly Compositor _c = new Compositor();

	public CompositionLightTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static void Near((int A, int R, int G, int B) actual, int a, int r, int g, int b, int tolerance, string what) =>
		CompositionEffectBrushTests.Near(actual, a, r, g, b, tolerance, what);

	/// <summary>The usual lit image: the surface colour multiplied with the light the lights of the visual give.</summary>
	CompositionEffectBrush Lit(float ambient = 0, float diffuse = 1, float specular = 0, float shine = 16,
		IGraphicsEffectSource? normals = null)
	{
		var lighting = new SceneLightingEffect
		{
			AmbientAmount = ambient,
			DiffuseAmount = diffuse,
			SpecularAmount = specular,
			SpecularShine = shine,
			NormalMapSource = normals!,
		};
		var effect = new ArithmeticCompositeEffect
		{
			Source1 = new ColorSourceEffect { Color = Gray },
			Source2 = lighting,
			MultiplyAmount = 1f,
		};
		var factory = _c.CreateEffectFactory(effect);
		Assert.Equal(CompositionEffectFactoryLoadStatus.Success, factory.LoadStatus);
		return factory.CreateBrush();
	}

	SpriteVisual Sprite(CompositionBrush brush, float size = 100f)
	{
		var sprite = _c.CreateSpriteVisual();
		sprite.Size = new Vector2(size, size);
		sprite.Brush = brush;
		return sprite;
	}

	ContainerVisual Root(Visual child)
	{
		var root = _c.CreateContainerVisual();
		root.Children.InsertAtTop(child);
		return root;
	}

	// ---- the light objects -----------------------------------------------------------------------------------

	[Fact]
	public void The_lights_are_made_by_the_compositor_with_their_defaults()
	{
		var ambient = _c.CreateAmbientLight();
		Assert.Equal(White, ambient.Color);
		Assert.Equal(1f, ambient.Intensity);
		Assert.True(ambient.IsEnabled);
		Assert.Equal(0, ambient.Targets.Count);
		Assert.Equal(0, ambient.ExclusionsFromTargets.Count);

		var distant = _c.CreateDistantLight();
		Assert.Equal(new Vector3(0, 0, -1), distant.Direction);
		Assert.Null(distant.CoordinateSpace);

		var point = _c.CreatePointLight();
		Assert.Equal(1f, point.ConstantAttenuation);
		Assert.Equal(0f, point.LinearAttenuation);
		Assert.Equal(0f, point.QuadraticAttenuation);
		Assert.Equal(Vector3.Zero, point.Offset);

		var spot = _c.CreateSpotLight();
		Assert.Equal((float)Math.PI, spot.InnerConeAngle);
		Assert.Equal((float)Math.PI, spot.OuterConeAngle);
		Assert.Equal(White, spot.InnerConeColor);
		Assert.Equal(1f, spot.OuterConeIntensity);
		spot.InnerConeAngleInDegrees = 90;
		Assert.Equal((float)Math.PI / 2, spot.InnerConeAngle, 4);
		spot.OuterConeAngle = (float)Math.PI / 4;
		Assert.Equal(45f, spot.OuterConeAngleInDegrees, 3);
		Assert.All(new CompositionLight[] { ambient, distant, point, spot }, l => Assert.IsAssignableFrom<CompositionObject>(l));
	}

	[Fact]
	public void The_scene_lighting_effect_has_the_documented_defaults()
	{
		var effect = new SceneLightingEffect();
		Assert.Equal(0f, effect.AmbientAmount);
		Assert.Equal(1f, effect.DiffuseAmount);
		Assert.Equal(0f, effect.SpecularAmount);
		Assert.Equal(16f, effect.SpecularShine);
		Assert.Equal(SceneLightingEffectReflectanceModel.BlinnPhong, effect.ReflectanceModel);
		Assert.Null(effect.NormalMapSource);
		Assert.IsAssignableFrom<IGraphicsEffect>(effect);
	}

	[Fact]
	public void A_plain_brush_under_an_ambient_light_is_multiplied_by_its_colour_and_intensity()
	{
		Run(() =>
		{
			var light = _c.CreateAmbientLight();
			light.Intensity = 0.5f;
			var sprite = Sprite(_c.CreateColorBrush(Color.FromArgb(255, 200, 0, 0)));
			light.Targets.Add(sprite);
			Near(new Shot(Root(sprite), 100, 100).At(5, 5), 255, 100, 0, 0, 2, "half the ambient light");
			light.IsEnabled = false;
			Near(new Shot(Root(sprite), 100, 100).At(5, 5), 255, 200, 0, 0, 1, "no light, no change");
		});
	}

	[Fact]
	public void A_plain_brush_under_a_point_light_is_black_where_the_light_does_not_reach()
	{
		Run(() =>
		{
			var light = _c.CreatePointLight();
			light.Offset = new Vector3(50, 50, 40);
			light.MaxAttenuationCutoff = 60f;
			var sprite = Sprite(_c.CreateColorBrush(Color.FromArgb(255, 200, 0, 0)));
			light.Targets.Add(sprite);
			var shot = new Shot(Root(sprite), 100, 100);
			Near(shot.At(50, 50), 255, 200, 0, 0, 3, "under the light");
			Near(shot.At(5, 5), 255, 0, 0, 0, 1, "beyond the cutoff");
		});
	}

	[Fact]
	public void A_plain_brush_under_an_ambient_and_a_point_light_gets_both()
	{
		Run(() =>
		{
			var ambient = _c.CreateAmbientLight();
			ambient.Intensity = 0.25f;
			var point = _c.CreatePointLight();
			point.Offset = new Vector3(50, 50, 40);
			point.MaxAttenuationCutoff = 60f;
			var sprite = Sprite(_c.CreateColorBrush(Color.FromArgb(255, 200, 0, 0)));
			ambient.Targets.Add(sprite);
			point.Targets.Add(sprite);
			var shot = new Shot(Root(sprite), 100, 100);
			Near(shot.At(50, 50), 255, 250, 0, 0, 3, "ambient plus point");
			Near(shot.At(5, 5), 255, 50, 0, 0, 2, "ambient only");
		});
	}

	[Fact]
	public void A_brush_that_shades_itself_with_a_scene_lighting_effect_is_not_lit_twice()
	{
		Run(() =>
		{
			var light = _c.CreateAmbientLight();
			light.Intensity = 0.5f;
			var sprite = Sprite(Lit(ambient: 1f));
			light.Targets.Add(sprite);
			Near(new Shot(Root(sprite), 100, 100).At(5, 5), 255, 64, 64, 64, 3, "gray times half the light, once");
		});
	}

	// ---- lighting --------------------------------------------------------------------------------------------

	[Fact]
	public void A_visual_nothing_lights_is_black_under_a_lighting_effect()
	{
		Run(() =>
		{
			var sprite = Sprite(Lit(ambient: 1f));
			Near(new Shot(Root(sprite), 100, 100).At(50, 50), 255, 0, 0, 0, 1, "no light, no colour");
		});
	}

	[Fact]
	public void An_ambient_light_adds_its_colour_times_the_intensity_everywhere()
	{
		Run(() =>
		{
			var light = _c.CreateAmbientLight();
			light.Color = Color.FromArgb(255, 255, 0, 0);
			light.Intensity = 0.5f;
			var sprite = Sprite(Lit(ambient: 1f));
			light.Targets.Add(sprite);
			var pixels = new Shot(Root(sprite), 100, 100);
			Near(pixels.At(5, 5), 255, 64, 0, 0, 2, "the surface grey times 0.5 red");
			Near(pixels.At(95, 95), 255, 64, 0, 0, 2, "everywhere");
		});
	}

	[Fact]
	public void The_ambient_amount_of_the_effect_scales_the_ambient_light()
	{
		Run(() =>
		{
			var light = _c.CreateAmbientLight();
			var sprite = Sprite(Lit(ambient: 0.5f));
			light.Targets.Add(sprite);
			Near(new Shot(Root(sprite), 100, 100).At(5, 5), 255, 64, 64, 64, 2, "half of the grey");
		});
	}

	[Fact]
	public void A_distant_light_lights_a_front_facing_surface_by_the_angle_of_its_direction()
	{
		Run(() =>
		{
			var light = _c.CreateDistantLight();
			var sprite = Sprite(Lit());
			light.Targets.Add(sprite);
			var straight = new Shot(Root(sprite), 100, 100);
			Near(straight.At(50, 50), 255, 128, 128, 128, 2, "straight on");
			Near(straight.At(5, 90), 255, 128, 128, 128, 2, "the same all over");
			light.Direction = new Vector3(1, 0, -1);
			Near(new Shot(Root(sprite), 100, 100).At(50, 50), 255, 91, 91, 91, 3, "at 45 degrees: 0.707");
			light.Direction = new Vector3(0, 0, 1);
			Near(new Shot(Root(sprite), 100, 100).At(50, 50), 255, 0, 0, 0, 1, "from behind");
		});
	}

	[Fact]
	public void A_point_light_is_brightest_under_it_and_dimmer_the_further_the_point_is()
	{
		Run(() =>
		{
			var light = _c.CreatePointLight();
			light.Offset = new Vector3(50, 50, 40);
			var sprite = Sprite(Lit());
			light.Targets.Add(sprite);
			var pixels = new Shot(Root(sprite), 100, 100);
			var middle = pixels.At(50, 50);
			var corner = pixels.At(0, 0);
			Near(middle, 255, 128, 128, 128, 3, "under the light");
			Assert.InRange(corner.R, 55, 70);
			Assert.True(middle.R > corner.R);
		});
	}

	[Fact]
	public void A_point_lights_attenuation_and_cutoff_limit_its_reach()
	{
		Run(() =>
		{
			var light = _c.CreatePointLight();
			light.Offset = new Vector3(50, 50, 10);
			light.LinearAttenuation = 0.1f;
			var sprite = Sprite(Lit());
			light.Targets.Add(sprite);
			Near(new Shot(Root(sprite), 100, 100).At(50, 50), 255, 64, 64, 64, 3, "1 / (1 + 0.1 * 10) at 10 away");
			light.MaxAttenuationCutoff = 20f;
			var cut = new Shot(Root(sprite), 100, 100);
			Assert.True(cut.At(50, 50).R > 0);
			Near(cut.At(5, 5), 255, 0, 0, 0, 0, "beyond the cutoff");
		});
	}

	[Fact]
	public void A_spot_light_lights_only_inside_its_cone()
	{
		Run(() =>
		{
			var light = _c.CreateSpotLight();
			light.Offset = new Vector3(50, 50, 40);
			light.InnerConeAngle = 0.3f;
			light.OuterConeAngle = 0.5f;
			light.InnerConeColor = White;
			light.OuterConeColor = Color.FromArgb(255, 255, 0, 0);
			light.OuterConeIntensity = 1f;
			var sprite = Sprite(Lit());
			light.Targets.Add(sprite);
			var pixels = new Shot(Root(sprite), 100, 100);
			Near(pixels.At(50, 50), 255, 128, 128, 128, 3, "the inner cone, white");
			var ring = pixels.At(50 + 16, 50);
			Assert.True(ring.R > 0 && ring.G == 0 && ring.B == 0, $"the outer cone is red: {ring}");
			Near(pixels.At(95, 50), 255, 0, 0, 0, 0, "outside the cone");
		});
	}

	[Fact]
	public void A_specular_light_adds_a_highlight_where_the_surface_faces_the_half_vector()
	{
		Run(() =>
		{
			var light = _c.CreatePointLight();
			light.Offset = new Vector3(50, 50, 40);
			var sprite = Sprite(new Func<CompositionEffectBrush>(() =>
			{
				var effect = new ArithmeticCompositeEffect
				{
					Source1 = new ColorSourceEffect { Color = Color.FromArgb(255, 0, 0, 0) },
					Source2 = new SceneLightingEffect { DiffuseAmount = 0f, SpecularAmount = 1f, SpecularShine = 32f },
					MultiplyAmount = 0f,
					Source2Amount = 1f,
				};
				return _c.CreateEffectFactory(effect).CreateBrush();
			})());
			light.Targets.Add(sprite);
			var pixels = new Shot(Root(sprite), 100, 100);
			Assert.True(pixels.At(50, 50).R > 240, "the highlight under the light");
			Assert.True(pixels.At(5, 5).R < 30, "no highlight far from it");
		});
	}

	[Fact]
	public void A_normal_map_changes_the_angle_between_the_surface_and_the_light()
	{
		Run(() =>
		{
			var light = _c.CreateDistantLight();
			var brush = Lit(normals: new CompositionEffectSourceParameter("normals"));
			// The colour (255, 128, 255) is the normal (1, 0, 1) / sqrt 2, so a light straight on is 0.707.
			brush.SetSourceParameter("normals", _c.CreateColorBrush(Color.FromArgb(255, 255, 128, 255)));
			var sprite = Sprite(brush);
			light.Targets.Add(sprite);
			Near(new Shot(Root(sprite), 100, 100).At(50, 50), 255, 91, 91, 91, 3, "tilted normal");
		});
	}

	[Fact]
	public void A_light_applies_to_the_descendants_of_its_targets_unless_they_are_excluded()
	{
		Run(() =>
		{
			var light = _c.CreateAmbientLight();
			var parent = _c.CreateContainerVisual();
			var lit = Sprite(Lit(ambient: 1f), 40);
			var excluded = Sprite(Lit(ambient: 1f), 40);
			excluded.Offset = new Vector3(50, 0, 0);
			parent.Children.InsertAtTop(lit);
			parent.Children.InsertAtTop(excluded);
			light.Targets.Add(parent);
			light.ExclusionsFromTargets.Add(excluded);
			var pixels = new Shot(Root(parent), 100, 40);
			Near(pixels.At(20, 20), 255, 128, 128, 128, 2, "the child of a target");
			Near(pixels.At(70, 20), 255, 0, 0, 0, 0, "the excluded child");
		});
	}

	[Fact]
	public void A_disabled_light_does_not_light()
	{
		Run(() =>
		{
			var light = _c.CreateAmbientLight();
			var sprite = Sprite(Lit(ambient: 1f));
			light.Targets.Add(sprite);
			light.IsEnabled = false;
			Near(new Shot(Root(sprite), 100, 100).At(5, 5), 255, 0, 0, 0, 0, "off");
			light.IsEnabled = true;
			Near(new Shot(Root(sprite), 100, 100).At(5, 5), 255, 128, 128, 128, 2, "on");
		});
	}

	[Fact]
	public void Several_lights_add_up()
	{
		Run(() =>
		{
			var sprite = Sprite(Lit(ambient: 1f));
			var a = _c.CreateAmbientLight();
			a.Intensity = 0.25f;
			var b = _c.CreateAmbientLight();
			b.Intensity = 0.25f;
			a.Targets.Add(sprite);
			b.Targets.Add(sprite);
			Near(new Shot(Root(sprite), 100, 100).At(5, 5), 255, 64, 64, 64, 2, "0.25 + 0.25");
		});
	}

	[Fact]
	public void An_animated_light_property_is_read_at_each_frame()
	{
		Run(() =>
		{
			var light = _c.CreateAmbientLight();
			light.Intensity = 0f;
			var sprite = Sprite(Lit(ambient: 1f));
			light.Targets.Add(sprite);
			var root = Root(sprite);
			var animation = _c.CreateScalarKeyFrameAnimation();
			animation.Duration = TimeSpan.FromSeconds(1);
			animation.InsertKeyFrame(1f, 1f);
			light.StartAnimation("Intensity", animation);
			Near(new Shot(root, 100, 100).At(5, 5), 255, 0, 0, 0, 1, "start");
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Near(new Shot(root, 100, 100).At(5, 5), 255, 64, 64, 64, 3, "half");
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Near(new Shot(root, 100, 100).At(5, 5), 255, 128, 128, 128, 3, "full");
		});
	}

	[Fact]
	public void A_point_light_in_the_space_of_another_visual_is_moved_by_their_offsets()
	{
		Run(() =>
		{
			var space = _c.CreateContainerVisual();
			space.Offset = new Vector3(-50, 0, 0);
			var light = _c.CreatePointLight();
			light.CoordinateSpace = space;
			light.Offset = new Vector3(100, 50, 40);
			var sprite = Sprite(Lit());
			light.Targets.Add(sprite);
			var root = _c.CreateContainerVisual();
			root.Children.InsertAtTop(space);
			root.Children.InsertAtTop(sprite);
			var pixels = new Shot(root, 100, 100);
			Near(pixels.At(50, 50), 255, 128, 128, 128, 3, "the light sits at x = 50 of the sprite");
			Assert.True(pixels.At(50, 50).R > pixels.At(95, 50).R);
		});
	}

	// ---- XamlLight -------------------------------------------------------------------------------------------

	sealed class TestLight : XamlLight
	{
		public TestLight(string id) => Id = id;

		public string Id { get; }

		public int Connected { get; private set; }

		public int Disconnected { get; private set; }

		public CompositionLight? Light => CompositionLight;

		protected override string GetId() => Id;

		protected override void OnConnected(UIElement newElement)
		{
			Connected++;
			if (CompositionLight == null)
				CompositionLight = ElementCompositionPreview.GetElementVisual(newElement).Compositor.CreateAmbientLight();
		}

		protected override void OnDisconnected(UIElement oldElement) => Disconnected++;
	}

	/// <summary>A loaded grid in a window: the light connects when its owner is loaded.</summary>
	static Window ShowGrid(Grid owner)
	{
		owner.Width = 200;
		owner.Height = 120;
		owner.HorizontalAlignment = HorizontalAlignment.Left;
		owner.VerticalAlignment = VerticalAlignment.Top;
		var window = new Window { NoActivate = true, Content = owner };
		window.Activate();
		Assert.True(Pump(() => owner.IsLoaded && owner.Peer.Widget.Width > 0), "not loaded");
		return window;
	}

	[Fact]
	public void A_light_connects_when_its_owner_is_loaded_and_disconnects_when_it_is_removed()
	{
		Run(() =>
		{
			var owner = new Grid();
			var light = new TestLight("a");
			owner.Lights.Add(light);
			Assert.Equal(0, light.Connected);
			var window = ShowGrid(owner);
			try
			{
				Assert.Equal(1, light.Connected);
				Assert.Single(owner.Lights);
				Assert.Same(owner.Lights, owner.Lights);
				Assert.True(owner.Lights.Remove(light));
				Assert.Equal(1, light.Disconnected);
				owner.Lights.Add(light);
				Assert.Equal(2, light.Connected);
				owner.Lights.Clear();
				Assert.Equal(2, light.Disconnected);
				Assert.Throws<ArgumentNullException>(() => owner.Lights.Add(null!));
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_light_added_to_a_loaded_owner_connects_at_once_and_unloading_the_owner_disconnects_it()
	{
		Run(() =>
		{
			var owner = new Grid();
			var window = ShowGrid(owner);
			var light = new TestLight("loaded");
			owner.Lights.Add(light);
			Assert.Equal(1, light.Connected);
			window.Close();
			Assert.True(Pump(() => !owner.IsLoaded), "still loaded");
			Assert.Equal(1, light.Disconnected);
		});
	}

	[Fact]
	public void Targets_added_by_light_id_light_the_visual_of_a_target_under_the_owner()
	{
		Run(() =>
		{
			var owner = new Grid();
			var target = new Border();
			owner.Children.Add(target);
			var light = new TestLight("by-id");
			owner.Lights.Add(light);
			var window = ShowGrid(owner);
			try
			{
				XamlLight.AddTargetElement("by-id", target);
				var visual = ElementCompositionPreview.GetElementVisual(target);
				Assert.Contains(visual, light.Light!.Targets);
				XamlLight.RemoveTargetElement("by-id", target);
				Assert.DoesNotContain(visual, light.Light!.Targets);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_target_added_before_the_light_connects_applies_when_it_does()
	{
		Run(() =>
		{
			var owner = new Grid();
			var target = new Border();
			owner.Children.Add(target);
			XamlLight.AddTargetElement("early", target);
			var light = new TestLight("early");
			owner.Lights.Add(light);
			var window = ShowGrid(owner);
			try
			{
				Assert.Contains(ElementCompositionPreview.GetElementVisual(target), light.Light!.Targets);
				XamlLight.RemoveTargetElement("early", target);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void Two_lights_with_one_id_in_sibling_subtrees_light_only_their_own_targets()
	{
		Run(() =>
		{
			var root = new Grid();
			var left = new Grid();
			var right = new Grid();
			var leftTarget = new Border();
			var rightTarget = new Border();
			left.Children.Add(leftTarget);
			right.Children.Add(rightTarget);
			root.Children.Add(left);
			root.Children.Add(right);
			int pending = XamlLight.PendingRequestCount();
			var leftLight = new TestLight("shared");
			var rightLight = new TestLight("shared");
			left.Lights.Add(leftLight);
			right.Lights.Add(rightLight);
			var window = ShowGrid(root);
			try
			{
				Assert.True(Pump(() => left.IsLoaded && right.IsLoaded), "not loaded");
				XamlLight.AddTargetElement("shared", leftTarget);
				XamlLight.AddTargetElement("shared", rightTarget);
				var leftVisual = ElementCompositionPreview.GetElementVisual(leftTarget);
				var rightVisual = ElementCompositionPreview.GetElementVisual(rightTarget);
				Assert.Equal(new[] { leftVisual }, leftLight.Light!.Targets.ToArray());
				Assert.Equal(new[] { rightVisual }, rightLight.Light!.Targets.ToArray());
				XamlLight.RemoveTargetElement("shared", leftTarget);
				XamlLight.RemoveTargetElement("shared", rightTarget);
				Assert.Equal(pending, XamlLight.PendingRequestCount());
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_light_targeting_an_element_reaches_the_visual_tree_hosted_on_it()
	{
		Run(() =>
		{
			var owner = new Grid();
			var target = new Border();
			owner.Children.Add(target);
			var light = new TestLight("tree");
			owner.Lights.Add(light);
			var window = ShowGrid(owner);
			try
			{
				XamlLight.AddTargetElement("tree", target);
				var sprite = Sprite(Lit(ambient: 1f), 20);
				ElementCompositionPreview.SetElementChildVisual(target, sprite);
				Assert.Single(LightRegistry.For(sprite, Vector3.Zero), l => l.Kind == LightKind.Ambient);
				var elsewhere = Sprite(Lit(ambient: 1f), 20);
				Assert.Empty(LightRegistry.For(elsewhere, Vector3.Zero));
				XamlLight.RemoveTargetElement("tree", target);
			}
			finally
			{
				window.Close();
			}
		});
	}

static int RedAt(Window window, int x, int y)	{		try		{			return WidgetPixels.Capture(window.Peer.Widget).At(x, y).R;		}		catch (IndexOutOfRangeException)		{			return 255;		}	}
	[Fact]
	public void A_light_change_redraws_the_visual_tree_hosted_on_a_targeted_element_and_changes_its_pixels()
	{
		Run(() =>
		{
			var owner = new Grid();
			var target = new Border { Width = 100, Height = 100, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top };
			owner.Children.Add(target);
			var light = new TestLight("redraw");
			owner.Lights.Add(light);
			var window = ShowGrid(owner);
			try
			{
				XamlLight.AddTargetElement("redraw", target);
				var compositor = window.Compositor;
				var sprite = compositor.CreateSpriteVisual();
				sprite.Size = new Vector2(100, 100);
				sprite.Brush = compositor.CreateColorBrush(Color.FromArgb(255, 200, 0, 0));
				ElementCompositionPreview.SetElementChildVisual(target, sprite);
				var ambient = (AmbientLight)light.Light!;
				ambient.Intensity = 1f;
				Pump(() => false, 400);
				Assert.True(target.Peer.Widget.ComputeBounds(window.Peer.Widget, out var bounds), "no bounds");
				int x = (int)bounds.X + 50, y = (int)bounds.Y + 50;
				var before = WidgetPixels.Capture(window.Peer.Widget).At(x, y);
				Assert.True(before.R > 150, $"lit red, was {before.R}");
				ambient.Intensity = 0f;
				Assert.True(Pump(() => RedAt(window, x, y) < 40, 5000),
					"the light change did not redraw");
				XamlLight.RemoveTargetElement("redraw", target);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
	static (WeakReference Element, WeakReference Brush) RequestTargetsThatNothingElseReferences()
	{
		var target = new Border();
		var brush = new SolidColorBrush();
		XamlLight.AddTargetElement("pending-leak", target);
		XamlLight.AddTargetBrush("pending-leak", brush);
		return (new WeakReference(target), new WeakReference(brush));
	}

	[Fact]
	public void The_targets_waiting_for_a_light_do_not_keep_their_elements_or_brushes_alive()
	{
		var (element, brush) = Run(() => RequestTargetsThatNothingElseReferences());
		bool collected = Run(() => Pump(() =>
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
			return !element.IsAlive && !brush.IsAlive;
		}, 10000));
		Assert.True(collected, "a pending target is still reachable");
	}

	[Fact]
	public void The_target_arguments_are_checked()
	{
		Run(() =>
		{
			var brush = new SolidColorBrush();
			Assert.Throws<ArgumentNullException>(() => XamlLight.AddTargetElement(null!, new Grid()));
			Assert.Throws<ArgumentNullException>(() => XamlLight.AddTargetElement("x", null!));
			Assert.Throws<ArgumentNullException>(() => XamlLight.AddTargetBrush("x", null!));
			Assert.Throws<ArgumentNullException>(() => XamlLight.RemoveTargetBrush(null!, brush));
			int before = XamlLight.PendingRequestCount();
			XamlLight.AddTargetBrush("brush-id", brush);
			Assert.Equal(before + 1, XamlLight.PendingRequestCount());
			XamlLight.RemoveTargetBrush("brush-id", brush);
			Assert.Equal(before, XamlLight.PendingRequestCount());
		});
	}
}
