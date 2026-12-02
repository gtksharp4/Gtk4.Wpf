using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>The ScrollBar's template plumbing: PART_Track, its bindings, and the thumb-drag handlers.</summary>
public class ScrollBarTrackTests : WpfGtkTestBase
{
	const string TemplateXaml = "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
		+ "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"ScrollBar\"><Border>"
		+ "<Track x:Name=\"PART_Track\"><Track.DecreaseRepeatButton><RepeatButton/></Track.DecreaseRepeatButton>"
		+ "<Track.Thumb><Thumb/></Track.Thumb><Track.IncreaseRepeatButton><RepeatButton/></Track.IncreaseRepeatButton>"
		+ "</Track></Border></ControlTemplate>";

	static ScrollBar Create()
	{
		var bar = new ScrollBar { Maximum = 90, ViewportSize = 10, Value = 20 };
		bar.Template = (ControlTemplate)XamlReader.Parse(TemplateXaml);
		return bar;
	}

	[Fact]
	public void Track_follows_the_scroll_bar() => Run(() =>
	{
		var bar = Create();
		var track = bar.Track!;
		Assert.Equal(90, track.Maximum);
		Assert.Equal(10, track.ViewportSize);
		Assert.Equal(20, track.Value);
		Assert.Equal(Orientation.Vertical, track.Orientation);

		bar.Value = 30;
		bar.Orientation = Orientation.Horizontal;
		Assert.Equal(30, track.Value);
		Assert.Equal(Orientation.Horizontal, track.Orientation);
	});

	[Fact]
	public void A_value_set_on_the_track_in_the_template_is_not_bound() => Run(() =>
	{
		var bar = new ScrollBar { Maximum = 90 };
		bar.Template = (ControlTemplate)XamlReader.Parse(TemplateXaml.Replace("x:Name=\"PART_Track\"",
			"x:Name=\"PART_Track\" Maximum=\"5\""));
		Assert.Equal(5, bar.Track!.Maximum);
	});

	[Fact]
	public void A_scroll_bar_without_a_Track_template_has_no_Track() => Run(() =>
	{
		Assert.Null(new ScrollBar().Track);
	});

	[Fact]
	public void Thumb_DragDelta_moves_the_value_and_raises_Scroll() => Run(() =>
	{
		var bar = Create();
		bar.Orientation = Orientation.Horizontal;
		var track = bar.Track!;
		track.Measure(new Size(100, 20));
		track.Arrange(new Rect(0, 0, 100, 20));
		var scrolls = new List<(ScrollEventType, double)>();
		bar.Scroll += (_, e) => scrolls.Add((e.ScrollEventType, e.NewValue));

		track.Thumb!.RaiseEvent(new DragDeltaEventArgs(9, 0));
		Assert.Equal(29, bar.Value, 6);
		Assert.Equal(new[] { (ScrollEventType.ThumbTrack, bar.Value) }, scrolls);

		track.Thumb!.RaiseEvent(new DragCompletedEventArgs(9, 0, false));
		Assert.Equal(ScrollEventType.EndScroll, scrolls[^1].Item1);
	});

	[Fact]
	public void Thumb_DragDelta_is_clamped_to_the_range() => Run(() =>
	{
		var bar = Create();
		bar.Orientation = Orientation.Horizontal;
		var track = bar.Track!;
		track.Measure(new Size(100, 20));
		track.Arrange(new Rect(0, 0, 100, 20));
		track.Thumb!.RaiseEvent(new DragDeltaEventArgs(100000, 0));
		Assert.Equal(90, bar.Value);
	});

	[Fact]
	public void An_ancestor_still_sees_the_thumb_drag_events() => Run(() =>
	{
		var bar = Create();
		bar.Orientation = Orientation.Horizontal;
		var track = bar.Track!;
		track.Measure(new Size(100, 20));
		track.Arrange(new Rect(0, 0, 100, 20));
		var seen = new List<string>();
		var host = new StackPanel();
		host.Children.Add(bar);
		host.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler((_, e) => seen.Add("started:" + e.Handled)));
		host.AddHandler(Thumb.DragDeltaEvent, new DragDeltaEventHandler((_, e) => seen.Add("delta:" + e.Handled)));
		host.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((_, e) => seen.Add("done:" + e.Handled)));

		track.Thumb!.RaiseEvent(new DragStartedEventArgs(0, 0));
		track.Thumb!.RaiseEvent(new DragDeltaEventArgs(9, 0));
		track.Thumb!.RaiseEvent(new DragCompletedEventArgs(9, 0, false));
		Assert.Equal(new[] { "started:False", "delta:False", "done:False" }, seen);
	});

	[Fact]
	public void A_drag_clamped_at_Maximum_raises_no_ThumbTrack() => Run(() =>
	{
		var bar = Create();
		bar.Orientation = Orientation.Horizontal;
		bar.Value = 90;
		var track = bar.Track!;
		track.Measure(new Size(100, 20));
		track.Arrange(new Rect(0, 0, 100, 20));
		var scrolls = new List<ScrollEventType>();
		bar.Scroll += (_, e) => scrolls.Add(e.ScrollEventType);

		track.Thumb!.RaiseEvent(new DragStartedEventArgs(0, 0));
		track.Thumb!.RaiseEvent(new DragDeltaEventArgs(50, 0));
		track.Thumb!.RaiseEvent(new DragCompletedEventArgs(50, 0, false));
		Assert.Equal(90, bar.Value);
		Assert.Empty(scrolls);
	});

	[Fact]
	public void A_drag_without_movement_raises_no_EndScroll() => Run(() =>
	{
		var bar = Create();
		bar.Orientation = Orientation.Horizontal;
		var track = bar.Track!;
		track.Measure(new Size(100, 20));
		track.Arrange(new Rect(0, 0, 100, 20));
		var scrolls = new List<ScrollEventType>();
		bar.Scroll += (_, e) => scrolls.Add(e.ScrollEventType);

		track.Thumb!.RaiseEvent(new DragStartedEventArgs(0, 0));
		track.Thumb!.RaiseEvent(new DragDeltaEventArgs(0, 0));
		track.Thumb!.RaiseEvent(new DragCompletedEventArgs(0, 0, false));
		Assert.Empty(scrolls);

		track.Thumb!.RaiseEvent(new DragStartedEventArgs(0, 0));
		track.Thumb!.RaiseEvent(new DragDeltaEventArgs(9, 0));
		track.Thumb!.RaiseEvent(new DragCompletedEventArgs(9, 0, false));
		Assert.Equal(new[] { ScrollEventType.ThumbTrack, ScrollEventType.EndScroll }, scrolls);
	});

	[Fact]
	public void The_undrawn_template_root_is_held_back_from_Loaded() => Run(() =>
	{
		var bar = Create();
		var thumb = bar.Track!.Thumb!;
		int loaded = 0;
		thumb.Loaded += (_, _) => loaded++;
		var window = new WpfWindow { Width = 300, Height = 200, Content = bar };
		try
		{
			window.Show();
			Assert.True(GtkPump.Until(() => bar.IsLoaded), "the scroll bar never loaded");
			GtkPump.For(100);
			Assert.False(thumb.IsLoaded);
			Assert.Equal(0, loaded);
		}
		finally { window.Close(); }
	});


	[Fact]
	public void The_Scroll_event_is_routed() => Run(() =>
	{
		var bar = new ScrollBar { Maximum = 10 };
		var host = new StackPanel();
		host.Children.Add(bar);
		ScrollEventArgs? seen = null;
		host.AddHandler(ScrollBar.ScrollEvent, new ScrollEventHandler((_, e) => seen = e));
		ScrollBar.LineDownCommand.Execute(null, bar);
		Assert.Equal(ScrollEventType.SmallIncrement, seen!.ScrollEventType);
	});

	[Fact]
	public void The_native_widget_stays_a_Gtk_Scrollbar() => Run(() =>
	{
		var bar = Create();
		Assert.IsType<Gtk.Scrollbar>(bar.Widget);
	});
}
