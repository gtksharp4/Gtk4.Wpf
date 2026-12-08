using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.AnimatedVisuals;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>The check mark icon: its markers, which transition layer each marker shows, and the drawing of the check.</summary>
public class AnimatedAcceptVisualSourceTests : GtkTestBase, IDisposable
{
	public AnimatedAcceptVisualSourceTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static Compositor Compositor => CompositorSource.Shared;

	static void Step(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	static void SetProgress(IAnimatedVisual visual, double progress)
	{
		visual.RootVisual.Properties.InsertScalar("Progress", (float)progress);
		Step(16);
		Step(16);
	}

	static IEnumerable<CompositionSpriteShape> Sprites(Visual visual)
	{
		if (visual is ShapeVisual shapeVisual)
			foreach (var shape in shapeVisual.Shapes)
				if (shape is CompositionSpriteShape sprite)
					yield return sprite;
		if (visual is ContainerVisual container)
			foreach (var child in container.Children)
				foreach (var sprite in Sprites(child))
					yield return sprite;
	}

	// The layers the player shows: the visible children of the root, each holding one transition of the check box.
	static List<ContainerVisual> VisibleLayers(IAnimatedVisual visual) =>
		((ContainerVisual)visual.RootVisual).Children.OfType<ContainerVisual>().Where(c => c.IsVisible).ToList();

	[Fact]
	public void It_has_the_thirty_nine_markers_of_the_check_box_transitions()
	{
		var markers = new AnimatedAcceptVisualSource().Markers;
		Assert.Equal(39, markers.Count);
		Assert.Equal(0.0, markers["NormalOnToNormalOff_Start"]);
		Assert.Equal(0.2128125, markers["NormalOffToNormalOn_End"], 9);
		Assert.Equal(0.9628125, markers["PressedOffToNormalOn_End"], 9);
		Assert.Equal(0.9690625, markers["NormalIndeterminate"], 9);
		Assert.Equal(0.9815625, markers["PointerOverIndeterminate"], 9);
		Assert.Equal(0.9940625, markers["PressedIndeterminate"], 9);
		foreach (var name in markers.Keys.Where(k => k.EndsWith("_Start", StringComparison.Ordinal)))
			Assert.True(markers[name] < markers[name.Replace("_Start", "_End")], name);
	}

	[Theory]
	[InlineData("NormalOffToNormalOn")]
	[InlineData("PressedOffToNormalOn")]
	[InlineData("PointerOverOffToPointerOverOn")]
	[InlineData("PressedOnToNormalOff")]
	public void A_marker_shows_exactly_one_transition_layer(string transition)
	{
		Run(() =>
		{
			var source = new AnimatedAcceptVisualSource();
			var visual = source.TryCreateAnimatedVisual(Compositor, out _);
			SetProgress(visual, source.Markers[transition + "_Start"] + 0.001);
			var atStart = VisibleLayers(visual);
			Assert.Single(atStart);
			SetProgress(visual, source.Markers[transition + "_End"] - 0.001);
			var atEnd = VisibleLayers(visual);
			Assert.Single(atEnd);
			Assert.Same(atStart[0], atEnd[0]);
			SetProgress(visual, source.Markers["PressedIndeterminate"]);
			Assert.DoesNotContain(atStart[0], VisibleLayers(visual));
			visual.Dispose();
		});
	}

	[Fact]
	public void The_check_is_drawn_by_the_trim_of_its_path_while_it_turns_on()
	{
		Run(() =>
		{
			var source = new AnimatedAcceptVisualSource();
			var visual = source.TryCreateAnimatedVisual(Compositor, out _);
			var start = source.Markers["NormalOffToNormalOn_Start"];
			var end = source.Markers["NormalOffToNormalOn_End"];
			SetProgress(visual, start + 0.001);
			var layer = Assert.Single(VisibleLayers(visual));
			var geometry = Assert.IsType<CompositionPathGeometry>(Sprites(layer).Single().Geometry);
			Assert.True(geometry.TrimEnd < 0.1f, "the check has not started to draw: " + geometry.TrimEnd);
			SetProgress(visual, start + 0.3 * (end - start));
			Assert.InRange(geometry.TrimEnd, 0.05f, 0.95f);
			SetProgress(visual, end - 0.0005);
			Assert.Equal(1f, geometry.TrimEnd, 2);
			visual.Dispose();
		});
	}

	[Fact]
	public void The_foreground_colour_colours_the_stroke_of_the_check()
	{
		Run(() =>
		{
			var source = new AnimatedAcceptVisualSource();
			source.SetColorProperty("Foreground", Color.FromArgb(255, 10, 20, 30));
			source.SetColorProperty("Background", Color.FromArgb(255, 1, 2, 3));
			var visual = source.TryCreateAnimatedVisual(Compositor, out _);
			Step(32);
			var brushes = Sprites(visual.RootVisual).Select(s => s.StrokeBrush).OfType<CompositionColorBrush>().ToList();
			Assert.NotEmpty(brushes);
			Assert.All(brushes, b => Assert.Equal(Color.FromArgb(255, 10, 20, 30), b.Color));
			source.SetColorProperty("Foreground", Color.FromArgb(255, 200, 100, 50));
			Step(32);
			Assert.All(brushes, b => Assert.Equal(Color.FromArgb(255, 200, 100, 50), b.Color));
			visual.Dispose();
		});
	}
}
