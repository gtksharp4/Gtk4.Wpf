using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.AnimatedVisuals;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The seven Lottie-generated icon sources of Microsoft.UI.Xaml.Controls.AnimatedVisuals: markers, the composition tree
/// they build, the Foreground colour, the progress-bound animations, AnimatedIcon and the rest pose against the
/// Segoe Fluent Icons glyph.
/// </summary>
public class AnimatedVisualSourceTests : GtkTestBase, IDisposable
{
	static readonly Color Black = Color.FromArgb(255, 0, 0, 0);

	public AnimatedVisualSourceTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static void Step(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	public static IEnumerable<object[]> Sources()
	{
		yield return new object[] { "Accept", 26666666L };
		yield return new object[] { "Back", 13333333L };
		yield return new object[] { "ChevronDownSmall", 0L };
		yield return new object[] { "ChevronRightDownSmall", 0L };
		yield return new object[] { "ChevronUpDownSmall", 0L };
		yield return new object[] { "Find", 13333333L };
		yield return new object[] { "GlobalNavigationButton", 13333333L };
		yield return new object[] { "Settings", 0L };
	}

	static IAnimatedVisualSource2 Make(string name) => name switch
	{
		"Accept" => new AnimatedAcceptVisualSource(),
		"Back" => new AnimatedBackVisualSource(),
		"ChevronDownSmall" => new AnimatedChevronDownSmallVisualSource(),
		"ChevronRightDownSmall" => new AnimatedChevronRightDownSmallVisualSource(),
		"ChevronUpDownSmall" => new AnimatedChevronUpDownSmallVisualSource(),
		"Find" => new AnimatedFindVisualSource(),
		"GlobalNavigationButton" => new AnimatedGlobalNavigationButtonVisualSource(),
		"Settings" => new AnimatedSettingsVisualSource(),
		_ => throw new ArgumentOutOfRangeException(nameof(name)),
	};

	static Compositor Compositor => CompositorSource.Shared;

	static IEnumerable<CompositionSpriteShape> Sprites(Visual visual)
	{
		if (visual is ShapeVisual shapeVisual)
			foreach (var shape in shapeVisual.Shapes)
				foreach (var sprite in Sprites(shape))
					yield return sprite;
		if (visual is ContainerVisual container)
			foreach (var child in container.Children)
				foreach (var sprite in Sprites(child))
					yield return sprite;
	}

	static IEnumerable<CompositionSpriteShape> Sprites(CompositionShape shape)
	{
		if (shape is CompositionSpriteShape sprite)
			yield return sprite;
		else if (shape is CompositionContainerShape container)
			foreach (var inner in container.Shapes)
				foreach (var sprite2 in Sprites(inner))
					yield return sprite2;
	}

	// Two frames: a value that reads a progress-bound property set sees it one frame after the progress changed.
	static void SettleProgress(IAnimatedVisual visual, float progress)
	{
		SetProgress(visual, progress);
		Step(16);
	}

	static void SetProgress(IAnimatedVisual visual, float progress)
	{
		visual.RootVisual.Properties.InsertScalar("Progress", progress);
		Step(16);
	}

	[Theory]
	[MemberData(nameof(Sources))]
	public void Every_source_creates_a_48_pixel_visual_with_a_progress_property(string name, long unusedColumn)
	{
		Run(() =>
		{
			var source = Make(name);
			Assert.IsAssignableFrom<IAnimatedVisualSource>(source);
			var visual = source.TryCreateAnimatedVisual(Compositor, out var diagnostics);
			Assert.NotNull(visual);
			Assert.Null(diagnostics);
			Assert.Equal(new Vector2(48, 48), visual.Size);
			Assert.True(visual.Duration > TimeSpan.Zero);
			Assert.Equal(CompositionGetValueStatus.Succeeded, visual.RootVisual.Properties.TryGetScalar("Progress", out var progress));
			Assert.Equal(0f, progress);
			Assert.NotEmpty(Sprites(visual.RootVisual));
			visual.Dispose();
		});
	}

	[Theory]
	[InlineData("Accept", 2.6666666)]
	[InlineData("Back", 1.3333333)]
	[InlineData("Find", 1.3333333)]
	[InlineData("GlobalNavigationButton", 1.3333333)]
	[InlineData("ChevronDownSmall", 0.4833333)]
	[InlineData("ChevronRightDownSmall", 3.6666666)]
	[InlineData("ChevronUpDownSmall", 4.3333333)]
	[InlineData("Settings", 2.0)]
	public void The_durations_are_the_ones_of_the_lottie_files(string name, double seconds)
	{
		Run(() =>
		{
			var visual = Make(name).TryCreateAnimatedVisual(Compositor, out _);
			Assert.Equal(seconds, visual.Duration.TotalSeconds, 4);
		});
	}

	[Fact]
	public void Back_has_the_markers_of_winui()
	{
		var expected = new Dictionary<string, double>
		{
			["NormalToPointerOver_Start"] = 0.0, ["NormalToPointerOver_End"] = 0.113125,
			["NormalToPressed_Start"] = 0.125625, ["NormalToPressed_End"] = 0.238125,
			["PointerOverToNormal_Start"] = 0.250625, ["PointerOverToNormal_End"] = 0.363125,
			["PointerOverToPressed_Start"] = 0.375625, ["PointerOverToPressed_End"] = 0.488125,
			["PressedToNormal_Start"] = 0.500625, ["PressedToNormal_End"] = 0.738125,
			["PressedToPointerOver_Start"] = 0.750625, ["PressedToPointerOver_End"] = 0.988125,
		};
		Assert.Equal(expected.OrderBy(p => p.Key), new AnimatedBackVisualSource().Markers.OrderBy(p => p.Key));
	}

	[Fact]
	public void The_gear_has_its_own_marker_times()
	{
		var markers = new AnimatedSettingsVisualSource().Markers;
		Assert.Equal(12, markers.Count);
		Assert.Equal(0.0754166666666667, markers["NormalToPointerOver_End"], 12);
		Assert.Equal(0.667083333333333, markers["PressedToPointerOver_Start"], 12);
		Assert.Equal(0.992083333333333, markers["PressedToPointerOver_End"], 12);
	}

	[Fact]
	public void The_chevrons_with_two_poses_have_the_on_off_markers()
	{
		var down = new AnimatedChevronDownSmallVisualSource().Markers;
		Assert.Equal(12, down.Count);
		Assert.Equal(0.312068965517241, down["NormalToPressed_End"], 12);
		Assert.Equal(0.346551724137931, down["PressedToNormal_Start"], 12);
		foreach (var source in new IAnimatedVisualSource2[]
			{ new AnimatedChevronRightDownSmallVisualSource(), new AnimatedChevronUpDownSmallVisualSource() })
		{
			var markers = source.Markers;
			Assert.Equal(36, markers.Count);
			Assert.Equal(0.0, markers["NormalOnToNormalOff_Start"]);
			Assert.True(markers.ContainsKey("NormalOffToPointerOverOff_End"));
			Assert.True(markers.ContainsKey("PressedOffToNormalOn_End"));
		}
		Assert.Equal(0.0411363636363636, new AnimatedChevronRightDownSmallVisualSource().Markers["NormalOnToNormalOff_End"], 12);
		Assert.Equal(0.111730769230769, new AnimatedChevronUpDownSmallVisualSource().Markers["NormalOnToNormalOff_End"], 12);
	}

	[Theory]
	[MemberData(nameof(Sources))]
	public void Every_marker_pair_is_ordered_inside_the_progress_range(string name, long unusedColumn)
	{
		var markers = Make(name).Markers;
		var starts = markers.Keys.Where(k => k.EndsWith("_Start")).ToList();
		Assert.NotEmpty(starts);
		foreach (var start in starts)
		{
			string end = start.Substring(0, start.Length - "_Start".Length) + "_End";
			Assert.True(markers.ContainsKey(end), end);
			Assert.InRange(markers[start], 0.0, 1.0);
			Assert.InRange(markers[end], markers[start], 1.0);
		}
		Assert.Equal(markers.Count, starts.Count * 2 + markers.Keys.Count(k => !k.EndsWith("_Start") && !k.EndsWith("_End")));
	}

	[Theory]
	[MemberData(nameof(Sources))]
	public void The_default_foreground_is_black_and_SetColorProperty_recolours_a_created_visual(string name, long unusedColumn)
	{
		Run(() =>
		{
			var source = Make(name);
			var visual = source.TryCreateAnimatedVisual(Compositor, out _);
			Step(16);
			Assert.All(Sprites(visual.RootVisual), s => Assert.Equal(Black, ((CompositionColorBrush)s.FillBrush ?? (CompositionColorBrush)s.StrokeBrush).Color));
			var red = Color.FromArgb(255, 200, 30, 10);
			source.SetColorProperty("Foreground", red);
			Step(16);
			Assert.All(Sprites(visual.RootVisual), s => Assert.Equal(red, ((CompositionColorBrush)s.FillBrush ?? (CompositionColorBrush)s.StrokeBrush).Color));
			var next = source.TryCreateAnimatedVisual(Compositor, out _);
			Step(16);
			Assert.All(Sprites(next.RootVisual), s => Assert.Equal(red, ((CompositionColorBrush)s.FillBrush ?? (CompositionColorBrush)s.StrokeBrush).Color));
		});
	}

	[Fact]
	public void A_property_other_than_Foreground_is_ignored()
	{
		Run(() =>
		{
			var source = new AnimatedBackVisualSource();
			source.SetColorProperty("Background", Color.FromArgb(255, 1, 2, 3));
			var visual = source.TryCreateAnimatedVisual(Compositor, out _);
			Step(16);
			Assert.All(Sprites(visual.RootVisual), s => Assert.Equal(Black, ((CompositionColorBrush)s.FillBrush).Color));
		});
	}

	static bool Shown(ContainerVisual layer) => layer.IsVisible && layer.Opacity > 0.5f;

	[Fact]
	public void Back_swaps_the_layers_with_the_progress()
	{
		Run(() =>
		{
			var source = new AnimatedBackVisualSource();
			var visual = source.TryCreateAnimatedVisual(Compositor, out _);
			var layers = ((ContainerVisual)visual.RootVisual).Children.Cast<ContainerVisual>().ToList();
			Assert.Equal(2, layers.Count);
			// The first child holds the pressed transitions, the second the pointer-over transitions and the rest pose.
			var pressed = layers[0];
			var rest = layers[1];
			Step(16);
			Assert.False(Shown(pressed));
			Assert.True(Shown(rest));
			SetProgress(visual, (float)source.Markers["NormalToPressed_End"]);
			Assert.True(Shown(pressed));
			Assert.False(Shown(rest));
			SetProgress(visual, (float)source.Markers["PressedToNormal_End"]);
			Assert.True(Shown(pressed));
			Assert.False(Shown(rest));
			SetProgress(visual, (float)source.Markers["NormalToPointerOver_End"]);
			Assert.False(Shown(pressed));
			Assert.True(Shown(rest));
		});
	}

	[Fact]
	public void Back_nudges_the_arrow_while_pressed()
	{
		Run(() =>
		{
			var source = new AnimatedBackVisualSource();
			var visual = source.TryCreateAnimatedVisual(Compositor, out _);
			var pressed = ((ContainerVisual)visual.RootVisual).Children.Cast<ContainerVisual>().First();
			var arrow = Assert.IsType<CompositionContainerShape>(
				((ShapeVisual)pressed.Children.First()).Shapes.OfType<CompositionContainerShape>().Single());
			Step(16);
			Assert.Equal(24f, arrow.Offset.X, 2);
			SetProgress(visual, (float)source.Markers["NormalToPressed_End"]);
			Assert.Equal(24.938f, arrow.Offset.X, 2);
			SetProgress(visual, (float)source.Markers["PressedToNormal_End"]);
			Assert.Equal(24f, arrow.Offset.X, 2);
		});
	}


	[Theory]
	[MemberData(nameof(Sources))]
	public void Disposing_a_visual_releases_its_animations_from_the_clock(string name, long unusedColumn)
	{
		Run(() =>
		{
			var source = Make(name);
			// Count only what this test adds: animations other tests left running may finish meanwhile.
			var runs = new HashSet<object>(CompositionClock.Runs, ReferenceEqualityComparer.Instance);
			var tickers = new HashSet<object>(CompositionClock.Tickers, ReferenceEqualityComparer.Instance);
			int NewRuns() => CompositionClock.Runs.Count(r => !runs.Contains(r));
			for (int i = 0; i < 5; i++)
			{
				var visual = source.TryCreateAnimatedVisual(Compositor, out _);
				Assert.True(NewRuns() > 0);
				visual.Dispose();
				Assert.Equal(0, NewRuns());
			}
			GC.Collect();
			GC.WaitForPendingFinalizers();
			Assert.Equal(0, CompositionClock.Tickers.Count(t => !tickers.Contains(t)));
		});
	}

	static IEnumerable<Vector2> ShapeOffsets(Visual visual)
	{
		if (visual is ShapeVisual shapeVisual)
			foreach (var shape in shapeVisual.Shapes)
				foreach (var offset in ShapeOffsets(shape))
					yield return offset;
		if (visual is ContainerVisual container)
			foreach (var child in container.Children)
				foreach (var offset in ShapeOffsets(child))
					yield return offset;
	}

	static IEnumerable<Vector2> ShapeOffsets(CompositionShape shape)
	{
		yield return shape.Offset;
		if (shape is CompositionContainerShape container)
			foreach (var inner in container.Shapes)
				foreach (var offset in ShapeOffsets(inner))
					yield return offset;
	}

	[Fact]
	public void Find_moves_the_handle_through_the_values_between_its_poses()
	{
		Run(() =>
		{
			var visual = new AnimatedFindVisualSource().TryCreateAnimatedVisual(Compositor, out _);
			SettleProgress(visual, 0.1f);
			Assert.Contains(ShapeOffsets(visual.RootVisual), o => Math.Abs(o.X - 5.647f) < 0.01f);
			SettleProgress(visual, 0.18f);
			Assert.Contains(ShapeOffsets(visual.RootVisual), o => o.X > 5.7f && o.X < 7.3f
				&& Math.Abs(o.X - 5.647f) > 0.05f && o.Y < -249.4f && o.Y > -250.9f);
			SettleProgress(visual, 0.2375f);
			Assert.Contains(ShapeOffsets(visual.RootVisual), o => Math.Abs(o.X - 7.397f) < 0.01f);
		});
	}

	[Fact]
	public void Back_returns_the_arrow_from_the_pressed_pose_through_the_in_between_values()
	{
		Run(() =>
		{
			var source = new AnimatedBackVisualSource();
			var visual = source.TryCreateAnimatedVisual(Compositor, out _);
			var pressed = ((ContainerVisual)visual.RootVisual).Children.Cast<ContainerVisual>().First();
			var arrow = Assert.IsType<CompositionContainerShape>(
				((ShapeVisual)pressed.Children.First()).Shapes.OfType<CompositionContainerShape>().Single());
			SettleProgress(visual, 0.625f);
			Assert.Equal(20.25f, arrow.Offset.X, 2);
			SettleProgress(visual, 0.68f);
			Assert.InRange(arrow.Offset.X, 20.3f, 23.9f);
			SettleProgress(visual, 0.7375f);
			Assert.Equal(24f, arrow.Offset.X, 2);
		});
	}

	[Fact]
	public void A_step_easing_with_a_single_frame_initial_step_leaves_it_at_once()
	{
		var compositor = new Compositor();
		var holdThenStep = compositor.CreateStepEasingFunction();
		holdThenStep.IsFinalStepSingleFrame = true;
		var stepThenHold = compositor.CreateStepEasingFunction();
		stepThenHold.IsInitialStepSingleFrame = true;
		Assert.Equal(0f, holdThenStep.Ease(0.5f));
		Assert.Equal(1f, stepThenHold.Ease(0.01f));
		Assert.Equal(0f, stepThenHold.Ease(0f));
		Assert.Equal(1f, stepThenHold.Ease(1f));
	}
	[Fact]
	public void An_icon_with_a_source_draws_it_and_the_fallback_is_used_without_one()
	{
		Run(() =>
		{
			var icon = new AnimatedIcon { FallbackIconSource = new SymbolIconSource { Symbol = Symbol.Back } };
			var peer = (System.Windows.Controls.TextBlock)icon.Peer;
			Assert.NotEqual(string.Empty, peer.Text);
			icon.Source = new AnimatedBackVisualSource();
			Assert.Equal(string.Empty, peer.Text);
			Assert.Equal(48, peer.Width);
			icon.Source = null!;
			Assert.NotEqual(string.Empty, peer.Text);
		});
	}

	[Fact]
	public void The_State_transition_plays_between_the_markers_of_the_source()
	{
		Run(() =>
		{
			var source = new AnimatedBackVisualSource();
			var icon = new AnimatedIcon { Source = source };
			var host = new Microsoft.UI.Xaml.Controls.Border { Child = icon };
			AnimatedIcon.SetState(icon, "Normal");
			Step(16);
			AnimatedIcon.SetState(icon, "PointerOver");
			Step(2000);
			var props = ((ContainerVisual)ElementCompositionPreview.GetElementChildVisual(icon)).Children.First().Properties;
			props.TryGetScalar("Progress", out var progress);
			Assert.Equal(source.Markers["NormalToPointerOver_End"], progress, 3);
			AnimatedIcon.SetState(icon, "Pressed");
			Step(2000);
			props.TryGetScalar("Progress", out progress);
			Assert.Equal(source.Markers["PointerOverToPressed_End"], progress, 3);
			AnimatedIcon.SetState(icon, "Normal");
			Step(2000);
			props.TryGetScalar("Progress", out progress);
			Assert.Equal(source.Markers["PressedToNormal_End"], progress, 3);
			GC.KeepAlive(host);
		});
	}

	[Fact]
	public void The_source_can_be_set_in_xaml()
	{
		Run(() =>
		{
			var icon = (AnimatedIcon)XamlReader.Load(
				"<AnimatedIcon xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
				+ "xmlns:av=\"using:Microsoft.UI.Xaml.Controls.AnimatedVisuals\"><AnimatedIcon.Source>"
				+ "<av:AnimatedSettingsVisualSource/></AnimatedIcon.Source>"
				+ "<AnimatedIcon.FallbackIconSource><SymbolIconSource Symbol=\"Setting\"/></AnimatedIcon.FallbackIconSource>"
				+ "</AnimatedIcon>");
			Assert.IsType<AnimatedSettingsVisualSource>(icon.Source);
			Assert.Equal(string.Empty, ((System.Windows.Controls.TextBlock)icon.Peer).Text);
		});
	}
}
