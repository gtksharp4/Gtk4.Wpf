using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>The Thumb's drag events are routed (bubbling) events with public argument constructors.</summary>
public class ThumbRoutedEventTests : WpfGtkTestBase
{
	[Fact]
	public void Drag_args_carry_their_routed_event() => Run(() =>
	{
		Assert.Same(Thumb.DragStartedEvent, new DragStartedEventArgs(1, 2).RoutedEvent);
		Assert.Same(Thumb.DragDeltaEvent, new DragDeltaEventArgs(1, 2).RoutedEvent);
		var completed = new DragCompletedEventArgs(1, 2, true);
		Assert.Same(Thumb.DragCompletedEvent, completed.RoutedEvent);
		Assert.True(completed.Canceled);
		Assert.Equal(2, completed.VerticalChange);
	});

	[Fact]
	public void Handlers_added_through_the_CLR_events_receive_raised_args() => Run(() =>
	{
		var thumb = new Thumb();
		DragDeltaEventArgs? received = null;
		thumb.DragDelta += (_, e) => received = e;
		thumb.RaiseEvent(new DragDeltaEventArgs(3, 4));
		Assert.NotNull(received);
		Assert.Equal(3, received!.HorizontalChange);
		Assert.Same(thumb, received.OriginalSource);
	});

	[Fact]
	public void Drag_events_bubble_to_an_ancestor() => Run(() =>
	{
		var thumb = new Thumb();
		var panel = new StackPanel();
		panel.Children.Add(thumb);
		var seen = new List<object?>();
		panel.AddHandler(Thumb.DragDeltaEvent, new DragDeltaEventHandler((s, e) => seen.Add(e.OriginalSource)));
		thumb.RaiseEvent(new DragDeltaEventArgs(1, 1));
		Assert.Equal(new object?[] { thumb }, seen);
	});

	[Fact]
	public void CancelDrag_completes_with_Canceled_and_clears_IsDragging() => Run(() =>
	{
		var thumb = new Thumb();
		DragCompletedEventArgs? completed = null;
		thumb.DragCompleted += (_, e) => completed = e;

		thumb.CancelDrag();
		Assert.Null(completed); // nothing to cancel

		typeof(Thumb).GetProperty(nameof(Thumb.IsDragging))!.SetValue(thumb, true);
		Assert.True(thumb.IsDragging);
		thumb.CancelDrag();
		Assert.False(thumb.IsDragging);
		Assert.True(completed!.Canceled);
	});
}
