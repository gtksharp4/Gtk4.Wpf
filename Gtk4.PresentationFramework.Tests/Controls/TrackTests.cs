using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>Layout and value conversion of <see cref="Track"/>, with WPF's numbers.</summary>
public class TrackTests : WpfGtkTestBase
{
	static Track Build(Orientation orientation, double length, double thumbSize = 10)
	{
		var track = new Track
		{
			Orientation = orientation,
			DecreaseRepeatButton = new RepeatButton(),
			IncreaseRepeatButton = new RepeatButton(),
			Thumb = new Thumb
			{
				Width = orientation == Orientation.Horizontal ? thumbSize : double.NaN,
				Height = orientation == Orientation.Vertical ? thumbSize : double.NaN,
			},
		};
		track.Measure(new Size(orientation == Orientation.Horizontal ? length : 20,
			orientation == Orientation.Vertical ? length : 20));
		track.Arrange(new Rect(0, 0, orientation == Orientation.Horizontal ? length : 20,
			orientation == Orientation.Vertical ? length : 20));
		return track;
	}

	[Fact]
	public void Slider_layout_splits_the_track_around_the_thumb_by_value() => Run(() =>
	{
		var track = new Track
		{
			Maximum = 10, Value = 5,
			DecreaseRepeatButton = new RepeatButton(), IncreaseRepeatButton = new RepeatButton(),
			Thumb = new Thumb { Width = 10 },
		};
		track.Measure(new Size(100, 20));
		track.Arrange(new Rect(0, 0, 100, 20));

		Assert.Equal(new Rect(0, 0, 45, 20), track.DecreaseRepeatButton!.ArrangeRect);
		Assert.Equal(new Rect(45, 0, 10, 20), track.Thumb!.ArrangeRect);
		Assert.Equal(new Rect(55, 0, 45, 20), track.IncreaseRepeatButton!.ArrangeRect);
		Assert.Equal(10.0 / 90.0, track.Density, 6);
	});

	[Fact]
	public void Reversed_slider_layout_puts_the_increase_button_first() => Run(() =>
	{
		var track = new Track
		{
			Maximum = 10, Value = 2.5, IsDirectionReversed = true,
			DecreaseRepeatButton = new RepeatButton(), IncreaseRepeatButton = new RepeatButton(),
			Thumb = new Thumb { Width = 10 },
		};
		track.Measure(new Size(100, 20));
		track.Arrange(new Rect(0, 0, 100, 20));

		Assert.Equal(new Rect(0, 0, 67.5, 20), track.IncreaseRepeatButton!.ArrangeRect);
		Assert.Equal(new Rect(67.5, 0, 10, 20), track.Thumb!.ArrangeRect);
		Assert.Equal(new Rect(77.5, 0, 22.5, 20), track.DecreaseRepeatButton!.ArrangeRect);
	});

	[Fact]
	public void Scroll_bar_layout_sizes_the_thumb_by_viewport_and_follows_the_value() => Run(() =>
	{
		// A reversed vertical track, as the scroll bar template has it: the decrease button is on top.
		var track = new Track
		{
			Orientation = Orientation.Vertical, IsDirectionReversed = true,
			Minimum = 0, Maximum = 90, ViewportSize = 10, Value = 45,
			DecreaseRepeatButton = new RepeatButton(), IncreaseRepeatButton = new RepeatButton(),
			Thumb = new Thumb(),
		};
		track.Measure(new Size(20, 100));
		track.Arrange(new Rect(0, 0, 20, 100));

		Assert.Equal(new Rect(0, 0, 20, 45), track.DecreaseRepeatButton!.ArrangeRect);
		Assert.Equal(new Rect(0, 45, 20, 10), track.Thumb!.ArrangeRect);
		Assert.Equal(new Rect(0, 55, 20, 45), track.IncreaseRepeatButton!.ArrangeRect);
		Assert.Equal(1.0, track.Density, 6);
		Assert.Equal(50.0, track.ThumbCenterOffset, 6);
	});

	[Fact]
	public void Scroll_bar_thumb_keeps_the_minimum_length() => Run(() =>
	{
		var track = new Track
		{
			Maximum = 1000, ViewportSize = 1, Thumb = new Thumb(),
			DecreaseRepeatButton = new RepeatButton(), IncreaseRepeatButton = new RepeatButton(),
		};
		track.Measure(new Size(100, 20));
		track.Arrange(new Rect(0, 0, 100, 20));
		Assert.Equal(8.0, track.Thumb!.ArrangeRect.Width);
	});

	[Fact]
	public void Scroll_bar_with_nothing_to_scroll_hides_the_parts() => Run(() =>
	{
		var track = new Track
		{
			Maximum = 0, ViewportSize = 10, Thumb = new Thumb(),
			DecreaseRepeatButton = new RepeatButton(), IncreaseRepeatButton = new RepeatButton(),
		};
		track.Measure(new Size(100, 20));
		track.Arrange(new Rect(0, 0, 100, 20));
		Assert.Equal(0, track.Thumb!.ArrangeRect.Width);
		Assert.True(double.IsNaN(track.ThumbCenterOffset));
		Assert.True(double.IsNaN(track.Density));
	});

	[Fact]
	public void Scroll_bar_measure_drops_the_scroll_axis() => Run(() =>
	{
		var track = new Track { ViewportSize = 5, Orientation = Orientation.Vertical, Thumb = new Thumb { Height = 30, Width = 12 } };
		track.Measure(new Size(100, 100));
		Assert.Equal(new Size(12, 0), track.DesiredSize);

		var slider = new Track { Orientation = Orientation.Vertical, Thumb = new Thumb { Height = 30, Width = 12 } };
		slider.Measure(new Size(100, 100));
		Assert.Equal(new Size(12, 30), slider.DesiredSize);
	});

	[Fact]
	public void ValueFromDistance_follows_orientation_and_direction() => Run(() =>
	{
		var h = Build(Orientation.Horizontal, 100);
		h.Maximum = 10;
		h.Measure(new Size(100, 20));
		h.Arrange(new Rect(0, 0, 100, 20));
		double density = h.Density;
		Assert.Equal(9 * density, h.ValueFromDistance(9, 100), 6);
		h.IsDirectionReversed = true;
		Assert.Equal(-9 * density, h.ValueFromDistance(9, 100), 6);

		var v = Build(Orientation.Vertical, 100);
		v.Maximum = 10;
		v.Measure(new Size(20, 100));
		v.Arrange(new Rect(0, 0, 20, 100));
		Assert.Equal(-9 * v.Density, v.ValueFromDistance(100, 9), 6);
		v.IsDirectionReversed = true;
		Assert.Equal(9 * v.Density, v.ValueFromDistance(100, 9), 6);
	});

	[Fact]
	public void ValueFromPoint_is_clamped_to_the_range() => Run(() =>
	{
		var track = Build(Orientation.Horizontal, 100);
		track.Maximum = 10;
		track.Value = 5;
		track.Measure(new Size(100, 20));
		track.Arrange(new Rect(0, 0, 100, 20));
		Assert.Equal(10.0, track.ValueFromPoint(new Point(100000, 10)));
		Assert.Equal(0.0, track.ValueFromPoint(new Point(-100000, 10)));
		// A click one density step right of the thumb centre moves by that step.
		Assert.Equal(5.0, track.ValueFromPoint(new Point(50, 10)), 6);
	});

	[Fact]
	public void The_decrease_and_increase_buttons_must_differ() => Run(() =>
	{
		var track = new Track();
		var button = new RepeatButton();
		track.DecreaseRepeatButton = button;
		Assert.Throws<NotSupportedException>(() => track.IncreaseRepeatButton = button);
	});

	[Fact]
	public void Parts_are_visual_children_with_the_track_as_parent() => Run(() =>
	{
		var track = Build(Orientation.Horizontal, 100);
		Assert.Equal(3, track.VisualChildren.Count());
		Assert.Same(track, track.Thumb!.VisualParent);
		var replacement = new Thumb();
		track.Thumb = replacement;
		Assert.Equal(3, track.VisualChildren.Count());
		Assert.Contains(replacement, track.VisualChildren);
		track.Thumb = null;
		Assert.Equal(2, track.VisualChildren.Count());
	});

	[Fact]
	public void ViewportSize_rejects_negative_values() => Run(() =>
	{
		var track = new Track();
		Assert.Throws<ArgumentException>(() => track.ViewportSize = -1);
		track.ViewportSize = double.NaN;
	});

	[Fact]
	public void A_template_containing_a_Track_parses() => Run(() =>
	{
		const string xaml = "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
			+ "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"ScrollBar\">"
			+ "<Track x:Name=\"PART_Track\"><Track.DecreaseRepeatButton><RepeatButton/></Track.DecreaseRepeatButton>"
			+ "<Track.Thumb><Thumb/></Track.Thumb><Track.IncreaseRepeatButton><RepeatButton/></Track.IncreaseRepeatButton>"
			+ "</Track></ControlTemplate>";
		var template = (ControlTemplate)XamlReader.Parse(xaml);
		var bar = new ScrollBar { Template = template };
		Assert.NotNull(bar.Track);
		Assert.NotNull(bar.Track!.Thumb);
		Assert.NotNull(bar.Track.DecreaseRepeatButton);
		Assert.NotNull(bar.Track.IncreaseRepeatButton);
	});
}
