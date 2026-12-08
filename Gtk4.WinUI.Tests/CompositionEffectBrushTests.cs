using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Graphics.Effects;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>Effect graphs, the backdrop brush and the layer effect, read back from the pixels they draw.</summary>
public sealed class CompositionEffectBrushTests : GtkTestBase, IDisposable
{
	static readonly Color Red = Color.FromArgb(255, 255, 0, 0);
	static readonly Color Blue = Color.FromArgb(255, 0, 0, 255);
	static readonly Color Gray = Color.FromArgb(255, 128, 128, 128);

	readonly Compositor _c = new Compositor();

	public CompositionEffectBrushTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	internal sealed class Pixels
	{
		readonly byte[] _data;
		readonly int _width;

		public Pixels(Visual root, int width, int height)
		{
			_width = width;
			using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, width, height);
			using (var cr = new Cairo.Context(surface))
				CompositionRenderer.Paint(root, cr, width, height);
			surface.Flush();
			_data = new byte[width * height * 4];
			for (int y = 0; y < height; y++)
				Marshal.Copy(surface.DataPtr + y * surface.Stride, _data, y * width * 4, width * 4);
		}

		/// <summary>Alpha, red, green, blue as stored (premultiplied).</summary>
		public (int A, int R, int G, int B) At(int x, int y)
		{
			int i = (y * _width + x) * 4;
			return (_data[i + 3], _data[i + 2], _data[i + 1], _data[i]);
		}
	}

	internal static void Near((int A, int R, int G, int B) actual, int a, int r, int g, int b, int tolerance, string what)
	{
		Assert.True(Math.Abs(actual.A - a) <= tolerance && Math.Abs(actual.R - r) <= tolerance
			&& Math.Abs(actual.G - g) <= tolerance && Math.Abs(actual.B - b) <= tolerance,
			$"{what}: expected ({a},{r},{g},{b}) but was ({actual.A},{actual.R},{actual.G},{actual.B})");
	}

	ContainerVisual Root(params Visual[] children)
	{
		var root = _c.CreateContainerVisual();
		foreach (var child in children)
			root.Children.InsertAtTop(child);
		return root;
	}

	SpriteVisual Sprite(float x, float y, float width, float height, CompositionBrush? brush = null)
	{
		var sprite = _c.CreateSpriteVisual();
		sprite.Offset = new Vector3(x, y, 0);
		sprite.Size = new Vector2(width, height);
		sprite.Brush = brush!;
		return sprite;
	}

	CompositionEffectBrush Brush(IGraphicsEffect effect, params string[] animatable)
	{
		var factory = _c.CreateEffectFactory(effect, animatable);
		Assert.Equal(CompositionEffectFactoryLoadStatus.Success, factory.LoadStatus);
		Assert.Null(factory.ExtendedError);
		return factory.CreateBrush();
	}

	static ColorSourceEffect Source(Color color, string name = "") => new ColorSourceEffect { Color = color, Name = name };

	static Matrix5x4 Swap() => new Matrix5x4 { M13 = 1, M22 = 1, M31 = 1, M44 = 1 };

	// ---- the factory -----------------------------------------------------------------------------------------

	[Fact]
	public void A_known_graph_loads_and_an_unknown_effect_or_mode_is_too_complex()
	{
		Run(() =>
		{
			var ok = _c.CreateEffectFactory(new SaturationEffect { Source = new CompositionEffectSourceParameter("s") });
			Assert.Equal(CompositionEffectFactoryLoadStatus.Success, ok.LoadStatus);
			Assert.Null(ok.ExtendedError);

			var emboss = _c.CreateEffectFactory(new EmbossEffect { Source = new CompositionEffectSourceParameter("s") });
			Assert.Equal(CompositionEffectFactoryLoadStatus.EffectTooComplex, emboss.LoadStatus);
			Assert.NotNull(emboss.ExtendedError);
			Assert.Throws<InvalidOperationException>(() => emboss.CreateBrush());

			var dissolve = _c.CreateEffectFactory(new BlendEffect
			{
				Background = Source(Red),
				Foreground = Source(Blue),
				Mode = BlendEffectMode.Dissolve,
			});
			Assert.Equal(CompositionEffectFactoryLoadStatus.EffectTooComplex, dissolve.LoadStatus);

			var nested = _c.CreateEffectFactory(new OpacityEffect { Source = new EmbossEffect { Source = Source(Red) } });
			Assert.Equal(CompositionEffectFactoryLoadStatus.EffectTooComplex, nested.LoadStatus);

			var missing = _c.CreateEffectFactory(new OpacityEffect());
			Assert.Equal(CompositionEffectFactoryLoadStatus.EffectTooComplex, missing.LoadStatus);

			Assert.Throws<ArgumentNullException>(() => _c.CreateEffectFactory(null!));
			Assert.Throws<ArgumentNullException>(() => new CompositionEffectSourceParameter(null!));
			Assert.Throws<ArgumentException>(() => new CompositionEffectSourceParameter(""));
			Assert.Equal("src", new CompositionEffectSourceParameter("src").Name);
		});
	}

	[Fact]
	public void The_source_parameters_are_set_and_read_by_name_and_only_the_graphs_names_are_accepted()
	{
		Run(() =>
		{
			var brush = Brush(new OpacityEffect { Source = new CompositionEffectSourceParameter("src") });
			Assert.Null(brush.GetSourceParameter("src"));
			var red = _c.CreateColorBrush(Red);
			brush.SetSourceParameter("src", red);
			Assert.Same(red, brush.GetSourceParameter("src"));
			Assert.Throws<ArgumentException>(() => brush.SetSourceParameter("other", red));
			Assert.Throws<ArgumentNullException>(() => brush.SetSourceParameter(null!, red));
			Assert.IsAssignableFrom<CompositionBrush>(brush);
		});
	}

	[Fact]
	public void Animatable_property_names_must_name_an_effect_and_one_of_its_properties()
	{
		Run(() =>
		{
			var effect = new SaturationEffect { Name = "Sat", Source = Source(Red) };
			Assert.Throws<ArgumentException>(() => _c.CreateEffectFactory(effect, new[] { "Sat.Nothing" }));
			Assert.Throws<ArgumentException>(() => _c.CreateEffectFactory(effect, new[] { "Other.Saturation" }));
			Assert.Throws<ArgumentException>(() => _c.CreateEffectFactory(effect, new[] { "Saturation" }));
			Assert.Equal(CompositionEffectFactoryLoadStatus.Success,
				_c.CreateEffectFactory(effect, new[] { "Sat.Saturation" }).LoadStatus);
		});
	}

	[Fact]
	public void Compositions_effect_support_is_reported()
	{
		Assert.True(new CompositionCapabilities().AreEffectsSupported());
	}

	// ---- the effects -----------------------------------------------------------------------------------------

	[Fact]
	public void A_colour_source_effect_fills_the_area_with_its_colour()
	{
		Run(() =>
		{
			var sprite = Sprite(10, 10, 40, 30, Brush(Source(Color.FromArgb(255, 10, 200, 90))));
			var pixels = new Pixels(Root(sprite), 80, 60);
			Near(pixels.At(30, 25), 255, 10, 200, 90, 1, "inside");
			Near(pixels.At(5, 25), 0, 0, 0, 0, 0, "left of the sprite");
			Near(pixels.At(55, 25), 0, 0, 0, 0, 0, "right of the sprite");
		});
	}

	[Fact]
	public void A_translucent_colour_source_keeps_its_alpha()
	{
		Run(() =>
		{
			var sprite = Sprite(0, 0, 20, 20, Brush(Source(Color.FromArgb(128, 255, 0, 0))));
			var pixels = new Pixels(Root(sprite), 20, 20);
			Near(pixels.At(10, 10), 128, 128, 0, 0, 1, "half red");
		});
	}

	[Fact]
	public void The_saturation_effect_goes_from_the_grey_of_the_luminance_to_the_source()
	{
		Run(() =>
		{
			Pixels At(float saturation)
			{
				var effect = new SaturationEffect { Saturation = saturation, Source = Source(Red) };
				return new Pixels(Root(Sprite(0, 0, 20, 20, Brush(effect))), 20, 20);
			}
			Near(At(0f).At(10, 10), 255, 54, 54, 54, 2, "no saturation: the luminance of red");
			Near(At(1f).At(10, 10), 255, 255, 0, 0, 1, "full saturation: red");
			Near(At(0.5f).At(10, 10), 255, 155, 27, 27, 2, "half way");
		});
	}

	[Fact]
	public void The_colour_matrix_effect_applies_the_matrix_to_the_straight_colour()
	{
		Run(() =>
		{
			var effect = new ColorMatrixEffect { ColorMatrix = Swap(), Source = Source(Color.FromArgb(255, 255, 40, 0)) };
			var pixels = new Pixels(Root(Sprite(0, 0, 20, 20, Brush(effect))), 20, 20);
			Near(pixels.At(10, 10), 255, 0, 40, 255, 1, "red and blue swapped");
		});
	}

	[Fact]
	public void The_tint_effect_multiplies_the_source_by_the_colour()
	{
		Run(() =>
		{
			var white = new TintEffect { Color = Blue, Source = Source(Color.FromArgb(255, 255, 255, 255)) };
			Near(new Pixels(Root(Sprite(0, 0, 20, 20, Brush(white))), 20, 20).At(10, 10), 255, 0, 0, 255, 1, "white to blue");
			var gray = new TintEffect { Color = Red, Source = Source(Gray) };
			Near(new Pixels(Root(Sprite(0, 0, 20, 20, Brush(gray))), 20, 20).At(10, 10), 255, 128, 0, 0, 1, "grey to dark red");
		});
	}

	[Fact]
	public void The_opacity_effect_scales_the_alpha_of_its_source()
	{
		Run(() =>
		{
			var effect = new OpacityEffect { Opacity = 0.5f, Source = Source(Red) };
			Near(new Pixels(Root(Sprite(0, 0, 20, 20, Brush(effect))), 20, 20).At(10, 10), 128, 128, 0, 0, 1, "half");
		});
	}

	[Fact]
	public void The_grayscale_effect_drops_the_colour()
	{
		Run(() =>
		{
			var effect = new GrayscaleEffect { Source = Source(Red) };
			var p = new Pixels(Root(Sprite(0, 0, 20, 20, Brush(effect))), 20, 20).At(10, 10);
			Assert.Equal(p.R, p.G);
			Assert.Equal(p.G, p.B);
			Assert.InRange(p.R, 70, 80);
		});
	}

	[Fact]
	public void The_gaussian_blur_spreads_the_edges_and_leaves_the_middle()
	{
		Run(() =>
		{
			var effect = new GaussianBlurEffect { BlurAmount = 6f, Source = new CompositionEffectSourceParameter("src") };
			var brush = Brush(effect);
			brush.SetSourceParameter("src", _c.CreateColorBrush(Color.FromArgb(255, 255, 255, 255)));
			var pixels = new Pixels(Root(Sprite(0, 0, 80, 80, brush)), 80, 80);
			Near(pixels.At(40, 40), 255, 255, 255, 255, 3, "the middle is untouched");
			var edge = pixels.At(0, 40);
			Assert.InRange(edge.A, 100, 160);
			var corner = pixels.At(0, 0);
			Assert.InRange(corner.A, 40, 90);
			Assert.True(corner.A < edge.A);
		});
	}

	[Fact]
	public void A_hard_border_keeps_the_edge_of_the_blurred_image_opaque()
	{
		Run(() =>
		{
			var effect = new GaussianBlurEffect
			{
				BlurAmount = 6f, BorderMode = EffectBorderMode.Hard, Source = new CompositionEffectSourceParameter("src"),
			};
			var brush = Brush(effect);
			brush.SetSourceParameter("src", _c.CreateColorBrush(Color.FromArgb(255, 255, 255, 255)));
			var pixels = new Pixels(Root(Sprite(0, 0, 80, 80, brush)), 80, 80);
			Near(pixels.At(0, 40), 255, 255, 255, 255, 3, "the edge is not feathered");
			Near(pixels.At(0, 0), 255, 255, 255, 255, 3, "nor the corner");
		});
	}

	[Fact]
	public void The_blend_effect_mixes_foreground_and_background()
	{
		Run(() =>
		{
			Pixels Mixed(BlendEffectMode mode, Color background, Color foreground) => new Pixels(Root(Sprite(0, 0, 20, 20,
				Brush(new BlendEffect { Mode = mode, Background = Source(background), Foreground = Source(foreground) }))),
				20, 20);
			Near(Mixed(BlendEffectMode.Multiply, Gray, Red).At(10, 10), 255, 128, 0, 0, 2, "multiply");
			Near(Mixed(BlendEffectMode.Screen, Gray, Red).At(10, 10), 255, 255, 128, 128, 2, "screen");
			Near(Mixed(BlendEffectMode.Difference, Color.FromArgb(255, 200, 100, 50), Color.FromArgb(255, 50, 100, 150))
				.At(10, 10), 255, 150, 0, 100, 2, "difference");
			Near(Mixed(BlendEffectMode.Darken, Color.FromArgb(255, 200, 100, 50), Color.FromArgb(255, 50, 100, 150))
				.At(10, 10), 255, 50, 100, 50, 2, "darken");
			Near(Mixed(BlendEffectMode.Lighten, Color.FromArgb(255, 200, 100, 50), Color.FromArgb(255, 50, 100, 150))
				.At(10, 10), 255, 200, 100, 150, 2, "lighten");
		});
	}

	[Fact]
	public void The_blend_effect_draws_the_non_separable_and_the_remaining_modes_of_the_specification()
	{
		Run(() =>
		{
			Pixels Mixed(BlendEffectMode mode, Color background, Color foreground) => new Pixels(Root(Sprite(0, 0, 20, 20,
				Brush(new BlendEffect { Mode = mode, Background = Source(background), Foreground = Source(foreground) }))),
				20, 20);
			var bg = Color.FromArgb(255, 200, 100, 50);
			var fg = Color.FromArgb(255, 50, 100, 150);
			Near(Mixed(BlendEffectMode.Luminosity, Red, Color.FromArgb(255, 255, 255, 255)).At(10, 10), 255, 255, 255, 255,
				2, "luminosity of white");
			Near(Mixed(BlendEffectMode.Luminosity, Color.FromArgb(255, 255, 255, 255), Color.FromArgb(255, 0, 0, 0))
				.At(10, 10), 255, 0, 0, 0, 2, "luminosity of black");
			Near(Mixed(BlendEffectMode.Color, Gray, Red).At(10, 10), 255, 255, 74, 74, 2, "colour of red on grey");
			Near(Mixed(BlendEffectMode.Hue, Gray, Red).At(10, 10), 255, 128, 128, 128, 2, "hue on a grey has no saturation");
			Near(Mixed(BlendEffectMode.Saturation, Red, Gray).At(10, 10), 255, 77, 77, 77, 2, "saturation of a grey");
			Near(Mixed(BlendEffectMode.DarkerColor, bg, fg).At(10, 10), 255, 50, 100, 150, 2, "darker colour");
			Near(Mixed(BlendEffectMode.LighterColor, bg, fg).At(10, 10), 255, 200, 100, 50, 2, "lighter colour");
			Near(Mixed(BlendEffectMode.HardMix, bg, Color.FromArgb(255, 50, 200, 100)).At(10, 10), 255, 0, 255, 0, 2,
				"hard mix");
			Near(Mixed(BlendEffectMode.PinLight, bg, fg).At(10, 10), 255, 100, 100, 50, 2, "pin light");
			Near(Mixed(BlendEffectMode.VividLight, bg, fg).At(10, 10), 255, 115, 57, 61, 3, "vivid light");
		});
	}

	[Fact]
	public void The_composite_effect_applies_the_porter_duff_mode_of_each_source_over_the_result_so_far()
	{
		Run(() =>
		{
			Pixels Composite(CanvasComposite mode, params IGraphicsEffectSource[] sources)
			{
				var effect = new CompositeEffect { Mode = mode };
				foreach (var source in sources)
					effect.Sources.Add(source);
				return new Pixels(Root(Sprite(0, 0, 20, 20, Brush(effect))), 20, 20);
			}
			var half = Source(Color.FromArgb(128, 0, 0, 255));
			Near(Composite(CanvasComposite.SourceOver, Source(Red), half).At(10, 10), 255, 127, 0, 128, 2, "source over");
			Near(Composite(CanvasComposite.DestinationOver, Source(Red), half).At(10, 10), 255, 255, 0, 0, 1, "dest over");
			Near(Composite(CanvasComposite.SourceIn, Source(Red), half).At(10, 10), 128, 0, 0, 128, 2, "source in");
			Near(Composite(CanvasComposite.DestinationOut, Source(Red), half).At(10, 10), 127, 127, 0, 0, 2, "dest out");
			Near(Composite(CanvasComposite.Xor, Source(Red), half).At(10, 10), 127, 127, 0, 0, 2, "xor with an opaque dest");
			Near(Composite(CanvasComposite.Copy, Source(Red), half).At(10, 10), 128, 0, 0, 128, 2, "copy");
			Near(Composite(CanvasComposite.Add, Source(Color.FromArgb(255, 100, 0, 0)), Source(Color.FromArgb(255, 0, 100, 0)))
				.At(10, 10), 255, 100, 100, 0, 3, "add");
		});
	}

	[Fact]
	public void The_arithmetic_composite_effect_computes_the_four_terms_per_channel()
	{
		Run(() =>
		{
			var product = new ArithmeticCompositeEffect { Source1 = Source(Gray), Source2 = Source(Gray), MultiplyAmount = 1f };
			Near(new Pixels(Root(Sprite(0, 0, 20, 20, Brush(product))), 20, 20).At(10, 10), 255, 64, 64, 64, 3,
				"0.5 times 0.5");
			var sum = new ArithmeticCompositeEffect
			{
				Source1 = Source(Color.FromArgb(255, 100, 0, 0)),
				Source2 = Source(Color.FromArgb(255, 0, 100, 0)),
				MultiplyAmount = 0f,
				Source1Amount = 1f,
				Source2Amount = 1f,
			};
			var p = new Pixels(Root(Sprite(0, 0, 20, 20, Brush(sum))), 20, 20).At(10, 10);
			Near(p, 255, 100, 100, 0, 3, "the sum of the sources");
		});
	}

	[Fact]
	public void A_source_parameter_takes_any_brush_a_gradient_a_nested_effect_or_a_drawn_surface()
	{
		Run(() =>
		{
			var gradient = _c.CreateLinearGradientBrush();
			gradient.ColorStops.Add(_c.CreateColorGradientStop(0f, Color.FromArgb(255, 0, 0, 0)));
			gradient.ColorStops.Add(_c.CreateColorGradientStop(1f, Color.FromArgb(255, 255, 255, 255)));
			gradient.StartPoint = new Vector2(0, 0);
			gradient.EndPoint = new Vector2(1, 0);
			gradient.MappingMode = CompositionMappingMode.Relative;
			var brush = Brush(new OpacityEffect { Opacity = 1f, Source = new CompositionEffectSourceParameter("src") });
			brush.SetSourceParameter("src", gradient);
			var pixels = new Pixels(Root(Sprite(0, 0, 100, 10, brush)), 100, 10);
			Assert.True(pixels.At(10, 5).R < pixels.At(90, 5).R);

			var inner = Brush(new SaturationEffect { Saturation = 0f, Source = Source(Red) });
			var outer = Brush(new OpacityEffect { Opacity = 1f, Source = new CompositionEffectSourceParameter("in") });
			outer.SetSourceParameter("in", inner);
			Near(new Pixels(Root(Sprite(0, 0, 20, 20, outer)), 20, 20).At(10, 10), 255, 54, 54, 54, 2, "effect in effect");
		});
	}

	[Fact]
	public void An_effect_brush_paints_shapes_too()
	{
		Run(() =>
		{
			var shape = _c.CreateShapeVisual();
			shape.Size = new Vector2(60, 60);
			var rect = _c.CreateRectangleGeometry();
			rect.Size = new Vector2(30, 30);
			rect.Offset = new Vector2(10, 10);
			var sprite = _c.CreateSpriteShape(rect);
			sprite.FillBrush = Brush(Source(Blue));
			shape.Shapes.Add(sprite);
			var pixels = new Pixels(Root(shape), 60, 60);
			Near(pixels.At(20, 20), 255, 0, 0, 255, 1, "inside the rectangle");
			Near(pixels.At(50, 50), 0, 0, 0, 0, 0, "outside");
		});
	}

	// ---- animation -------------------------------------------------------------------------------------------

	[Fact]
	public void A_named_property_is_animated_on_the_brush_and_read_at_each_step()
	{
		Run(() =>
		{
			var effect = new SaturationEffect { Name = "Sat", Saturation = 1f, Source = Source(Red) };
			var brush = Brush(effect, "Sat.Saturation");
			var root = Root(Sprite(0, 0, 20, 20, brush));
			Near(new Pixels(root, 20, 20).At(10, 10), 255, 255, 0, 0, 1, "before");
			var animation = _c.CreateScalarKeyFrameAnimation();
			animation.Duration = TimeSpan.FromSeconds(1);
			animation.InsertKeyFrame(0f, 1f);
			animation.InsertKeyFrame(1f, 0f);
			brush.StartAnimation("Sat.Saturation", animation);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Near(new Pixels(root, 20, 20).At(10, 10), 255, 155, 27, 27, 3, "half way");
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Near(new Pixels(root, 20, 20).At(10, 10), 255, 54, 54, 54, 3, "grey at the end");
		});
	}

	[Fact]
	public void A_colour_property_is_animated_through_the_property_set()
	{
		Run(() =>
		{
			var effect = new TintEffect { Name = "Tint", Color = Red, Source = Source(Color.FromArgb(255, 255, 255, 255)) };
			var brush = Brush(effect, "Tint.Color");
			var root = Root(Sprite(0, 0, 20, 20, brush));
			Near(new Pixels(root, 20, 20).At(10, 10), 255, 255, 0, 0, 1, "the effect's own colour");
			brush.Properties.InsertColor("Tint.Color", Blue);
			Near(new Pixels(root, 20, 20).At(10, 10), 255, 0, 0, 255, 1, "an inserted value wins");
			var animation = _c.CreateColorKeyFrameAnimation();
			animation.Duration = TimeSpan.FromSeconds(1);
			animation.InsertKeyFrame(0f, Blue);
			animation.InsertKeyFrame(1f, Red);
			brush.Properties.StartAnimation("Tint.Color", animation);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(1000));
			Near(new Pixels(root, 20, 20).At(10, 10), 255, 255, 0, 0, 3, "animated to red");
		});
	}

	[Fact]
	public void A_value_inserted_for_an_unlisted_property_is_not_used()
	{
		Run(() =>
		{
			var effect = new SaturationEffect { Name = "Sat", Saturation = 0f, Source = Source(Red) };
			var brush = Brush(effect);
			brush.Properties.InsertScalar("Sat.Saturation", 1f);
			Near(new Pixels(Root(Sprite(0, 0, 20, 20, brush)), 20, 20).At(10, 10), 255, 54, 54, 54, 2, "still grey");
		});
	}

	// ---- backdrop and layers ---------------------------------------------------------------------------------

	[Fact]
	public void The_backdrop_brush_shows_what_was_drawn_under_the_visual_through_the_effect()
	{
		Run(() =>
		{
			var brush = Brush(new SaturationEffect { Saturation = 0f, Source = new CompositionEffectSourceParameter("b") });
			brush.SetSourceParameter("b", _c.CreateBackdropBrush());
			var under = Sprite(0, 0, 60, 40, _c.CreateColorBrush(Red));
			var over = Sprite(20, 10, 60, 20, brush);
			var pixels = new Pixels(Root(under, over), 100, 40);
			Near(pixels.At(10, 20), 255, 255, 0, 0, 1, "red where nothing covers it");
			Near(pixels.At(30, 20), 255, 54, 54, 54, 2, "grey where the visual covers the red");
			Near(pixels.At(70, 20), 0, 0, 0, 0, 0, "transparent where nothing is behind the visual");
		});
	}

	[Fact]
	public void The_backdrop_brush_alone_copies_what_is_behind()
	{
		Run(() =>
		{
			var under = Sprite(0, 0, 50, 50, _c.CreateColorBrush(Blue));
			var over = Sprite(10, 10, 20, 20, _c.CreateBackdropBrush());
			var pixels = new Pixels(Root(under, over), 50, 50);
			Near(pixels.At(20, 20), 255, 0, 0, 255, 1, "the backdrop of the visual");
		});
	}

	[Fact]
	public void The_backdrop_is_sampled_through_the_transform_of_the_visual()
	{
		Run(() =>
		{
			var half = Sprite(0, 0, 25, 50, _c.CreateColorBrush(Red));
			var other = Sprite(25, 0, 25, 50, _c.CreateColorBrush(Blue));
			var over = Sprite(30, 0, 10, 10, _c.CreateBackdropBrush());
			var pixels = new Pixels(Root(half, other, over), 50, 50);
			Near(pixels.At(32, 5), 255, 0, 0, 255, 1, "blue under the visual");
			var offset = Sprite(10, 10, 30, 10, _c.CreateBackdropBrush());
			offset.Offset = new Vector3(10, 10, 0);
			var p2 = new Pixels(Root(half, other, offset), 50, 50);
			Near(p2.At(14, 15), 255, 255, 0, 0, 1, "red on the left");
			Near(p2.At(35, 15), 255, 0, 0, 255, 1, "blue on the right");
		});
	}

	[Fact]
	public void A_layer_visual_runs_its_children_through_its_effect()
	{
		Run(() =>
		{
			var layer = _c.CreateLayerVisual();
			layer.Size = new Vector2(60, 40);
			layer.Children.InsertAtTop(Sprite(0, 0, 30, 40, _c.CreateColorBrush(Red)));
			layer.Children.InsertAtTop(Sprite(30, 0, 30, 40, _c.CreateColorBrush(Blue)));
			layer.Effect = Brush(new SaturationEffect { Saturation = 0f, Source = new CompositionEffectSourceParameter("l") });
			var pixels = new Pixels(Root(layer), 60, 40);
			Near(pixels.At(10, 20), 255, 54, 54, 54, 2, "red child, grey result");
			Near(pixels.At(40, 20), 255, 18, 18, 18, 2, "blue child, dark grey result");
		});
	}

	[Fact]
	public void A_layer_without_an_effect_draws_its_children_as_before()
	{
		Run(() =>
		{
			var layer = _c.CreateLayerVisual();
			layer.Size = new Vector2(30, 30);
			layer.Children.InsertAtTop(Sprite(0, 0, 30, 30, _c.CreateColorBrush(Red)));
			Assert.Null(layer.Effect);
			Near(new Pixels(Root(layer), 30, 30).At(10, 10), 255, 255, 0, 0, 1, "red");
			layer.Effect = Brush(new OpacityEffect { Opacity = 0.5f, Source = new CompositionEffectSourceParameter("s") });
			Near(new Pixels(Root(layer), 30, 30).At(10, 10), 128, 128, 0, 0, 1, "half red");
			layer.Effect = null!;
			Near(new Pixels(Root(layer), 30, 30).At(10, 10), 255, 255, 0, 0, 1, "red again");
		});
	}

	[Fact]
	public void A_huge_area_paints_nothing_instead_of_allocating_it()
	{
		Run(() =>
		{
			var sprite = Sprite(0, 0, 100000, 100000, Brush(Source(Red)));
			Near(new Pixels(Root(sprite), 20, 20).At(10, 10), 0, 0, 0, 0, 0, "too big for an effect");
		});
	}
}
