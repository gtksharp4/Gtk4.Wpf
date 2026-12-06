using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.ApplicationModel.DataTransfer;
using Windows.ApplicationModel.DataTransfer.DragDrop;
using Windows.Foundation;
using Xunit;
using Windows.UI;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// RoutedEvent identifiers, UIElement.AddHandler/RemoveHandler and handledEventsToo, driven through the same raise
/// seams as the CLR events (the engine's managed mouse and key dispatch, and the drag session).
/// </summary>
public class RoutedEventTests : GtkTestBase
{
	static readonly Wpf.Point P = new Wpf.Point(3, 4);

	static void Down(UIElement e) => e.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, P, 1, true);

	static void Up(UIElement e) => e.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, P, 1, false);

	[Fact]
	public void The_static_events_are_distinct_named_identifiers()
	{
		Run(() =>
		{
			Assert.NotNull(UIElement.PointerPressedEvent);
			Assert.Same(UIElement.PointerPressedEvent, UIElement.PointerPressedEvent);
			Assert.NotEqual(UIElement.PointerPressedEvent, UIElement.PointerReleasedEvent);
			Assert.True(UIElement.KeyDownEvent.Equals(UIElement.KeyDownEvent));
			Assert.Equal("KeyDown", UIElement.KeyDownEvent.ToString());
		});
	}

	[Fact]
	public void AddHandler_subscribes_the_CLR_event_and_RemoveHandler_unsubscribes()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			int count = 0;
			var handler = new PointerEventHandler((s, e) => count++);
			rect.AddHandler(UIElement.PointerPressedEvent, handler, false);
			Down(rect);
			Assert.Equal(1, count);
			rect.RemoveHandler(UIElement.PointerPressedEvent, handler);
			Down(rect);
			Assert.Equal(1, count);
		});
	}

	[Fact]
	public void A_handler_of_the_wrong_delegate_type_or_a_null_argument_is_rejected()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			Assert.Throws<ArgumentException>(() =>
				rect.AddHandler(UIElement.PointerPressedEvent, new KeyEventHandler((s, e) => { }), false));
			Assert.Throws<ArgumentException>(() => rect.AddHandler(UIElement.TappedEvent, "not a delegate", true));
			Assert.Throws<ArgumentNullException>(() => rect.AddHandler(null!, new PointerEventHandler((s, e) => { }), false));
			Assert.Throws<ArgumentNullException>(() => rect.AddHandler(UIElement.PointerPressedEvent, null!, false));
			Assert.Throws<ArgumentNullException>(() => rect.RemoveHandler(UIElement.PointerPressedEvent, null!));
		});
	}

	[Fact]
	public void A_handled_pointer_event_skips_a_parent_handler_unless_it_asked_for_handled_events()
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var child = new Rectangle();
			parent.Children.Add(child);
			var log = new List<string>();
			parent.AddHandler(UIElement.PointerPressedEvent,
				new PointerEventHandler((s, e) => log.Add("plain")), false);
			parent.AddHandler(UIElement.PointerPressedEvent,
				new PointerEventHandler((s, e) => log.Add("too:" + e.Handled)), true);
			child.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((s, e) => log.Add("child")), false);

			Down(child);
			Assert.Equal(new[] { "child", "plain", "too:False" }, log);

			log.Clear();
			child.PointerPressed += (s, e) => e.Handled = true;
			Down(child);
			Assert.Equal(new[] { "child", "too:True" }, log);
		});
	}

	[Fact]
	public void A_handledEventsToo_handler_that_sets_Handled_stops_the_event_for_the_elements_above()
	{
		Run(() =>
		{
			var root = new StackPanel();
			var middle = new StackPanel();
			var leaf = new Rectangle();
			root.Children.Add(middle);
			middle.Children.Add(leaf);
			var log = new List<string>();
			root.PointerPressed += (s, e) => log.Add("root");
			middle.AddHandler(UIElement.PointerPressedEvent,
				new PointerEventHandler((s, e) => { log.Add("middle"); e.Handled = true; }), true);
			Down(leaf);
			Assert.Equal(new[] { "middle" }, log);
		});
	}

	[Theory]
	[InlineData("PointerReleased")]
	[InlineData("PointerMoved")]
	[InlineData("PointerWheelChanged")]
	public void The_other_pointer_events_deliver_handled_events_to_handledEventsToo_handlers(string name)
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var child = new Rectangle();
			parent.Children.Add(child);
			RoutedEvent evt = name switch
			{
				"PointerReleased" => UIElement.PointerReleasedEvent,
				"PointerMoved" => UIElement.PointerMovedEvent,
				_ => UIElement.PointerWheelChangedEvent,
			};
			var log = new List<string>();
			parent.AddHandler(evt, new PointerEventHandler((s, e) => log.Add("plain")), false);
			parent.AddHandler(evt, new PointerEventHandler((s, e) => log.Add("too:" + e.Handled)), true);
			PointerEventHandler handle = (s, e) => e.Handled = true;
			switch (name)
			{
				case "PointerReleased": child.PointerReleased += handle; break;
				case "PointerMoved": child.PointerMoved += handle; break;
				default: child.PointerWheelChanged += handle; break;
			}
			switch (name)
			{
				case "PointerReleased": Up(child); break;
				case "PointerMoved": child.Peer.RaiseMouseMove(P); break;
				default: child.Peer.RaiseMouseWheel(120); break;
			}
			Assert.Equal(new[] { "too:True" }, log);
		});
	}

	[Fact]
	public void A_tap_a_child_handled_still_reaches_a_handledEventsToo_Tapped_handler()
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var child = new Rectangle();
			parent.Children.Add(child);
			var log = new List<string>();
			parent.AddHandler(UIElement.TappedEvent, new TappedEventHandler((s, e) => log.Add("plain")), false);
			parent.AddHandler(UIElement.TappedEvent, new TappedEventHandler((s, e) => log.Add("too:" + e.Handled)), true);
			child.Tapped += (s, e) => { log.Add("child"); e.Handled = true; };
			Down(child);
			Up(child);
			Assert.Equal(new[] { "child", "too:True" }, log);
		});
	}

	[Fact]
	public void An_unhandled_tap_reaches_both_kinds_of_handler_once()
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var child = new Rectangle();
			parent.Children.Add(child);
			var log = new List<string>();
			parent.AddHandler(UIElement.TappedEvent, new TappedEventHandler((s, e) => log.Add("plain")), false);
			parent.AddHandler(UIElement.TappedEvent, new TappedEventHandler((s, e) => log.Add("too:" + e.Handled)), true);
			Down(child);
			Up(child);
			Assert.Equal(new[] { "plain", "too:False" }, log);
		});
	}

	[Fact]
	public void DoubleTapped_and_RightTapped_support_handledEventsToo()
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var child = new Rectangle();
			parent.Children.Add(child);
			var log = new List<string>();
			parent.AddHandler(UIElement.DoubleTappedEvent,
				new DoubleTappedEventHandler((s, e) => log.Add("double:" + e.Handled)), true);
			parent.AddHandler(UIElement.RightTappedEvent,
				new RightTappedEventHandler((s, e) => log.Add("right:" + e.Handled)), true);
			child.DoubleTapped += (s, e) => e.Handled = true;
			child.RightTapped += (s, e) => e.Handled = true;
			child.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, P, 2, true);
			child.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, P, 2, false);
			child.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, P, 1, true);
			child.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, P, 1, false);
			Assert.Equal(new[] { "double:True", "right:True" }, log);
		});
	}

	[Fact]
	public void KeyDown_and_KeyUp_deliver_handled_keys_to_handledEventsToo_handlers()
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var child = new Rectangle();
			parent.Children.Add(child);
			var log = new List<string>();
			parent.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((s, e) => log.Add("plain")), false);
			parent.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((s, e) => log.Add("too:" + e.Key + e.Handled)), true);
			parent.AddHandler(UIElement.KeyUpEvent, new KeyEventHandler((s, e) => log.Add("up:" + e.Handled)), true);
			child.KeyDown += (s, e) => e.Handled = true;
			child.Peer.RaiseKeyDownForTest(WpfInput.Key.B);
			child.Peer.RaiseKeyUpForTest(WpfInput.Key.B);
			Assert.Equal(new[] { "too:BTrue", "up:False" }, log);
		});
	}

	[Fact]
	public void PreviewKeyDown_handlers_added_with_AddHandler_run_on_the_way_down()
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var child = new Rectangle();
			parent.Children.Add(child);
			var log = new List<string>();
			parent.AddHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler((s, e) => log.Add("preview")), false);
			parent.AddHandler(UIElement.PreviewKeyDownEvent,
				new KeyEventHandler((s, e) => log.Add("previewToo")), true);
			child.Peer.RaiseKeyDownForTest(WpfInput.Key.C);
			Assert.Equal(new[] { "preview", "previewToo" }, log);
		});
	}

	[Fact]
	public void CharacterReceived_supports_handledEventsToo()
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var child = new Rectangle();
			parent.Children.Add(child);
			var text = new List<string>();
			parent.AddHandler(UIElement.CharacterReceivedEvent,
				new TypedEventHandler<UIElement, CharacterReceivedRoutedEventArgs>(
					(s, e) => text.Add(e.Character + ":" + e.Handled)), true);
			child.CharacterReceived += (s, e) => e.Handled = true;
			var raise = typeof(Wpf.UIElement).GetMethod(
				"RaiseEvent", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
				null, new[] { typeof(Wpf.RoutedEventArgs) }, null)!;
			raise.Invoke(child.Peer, new object[]
			{
				new WpfInput.TextCompositionEventArgs(Wpf.UIElement.TextInputEvent, "hi"),
			});
			Assert.Equal(new[] { "h:True" }, text);
		});
	}

	[Fact]
	public void Events_that_reach_an_element_once_treat_handledEventsToo_as_an_ordinary_handler()
	{
		Run(() =>
		{
			var border = new Border();
			int manipulation = 0;
			border.AddHandler(UIElement.ManipulationStartedEvent,
				new ManipulationStartedEventHandler((s, e) => manipulation++), true);
			border.AddHandler(UIElement.HoldingEvent, new HoldingEventHandler((s, e) => { }), true);
			border.AddHandler(UIElement.PointerCanceledEvent, new PointerEventHandler((s, e) => { }), true);
			// Registered on the element's own event: removing it through the CLR event name works the same.
			border.RemoveHandler(UIElement.HoldingEvent, new HoldingEventHandler((s, e) => { }));
			Assert.Equal(0, manipulation);
		});
	}

	sealed class Rig : IDisposable
	{
		public readonly Border Outer = Box(240);
		public readonly Border Inner = Box(100);
		public readonly Border Source = Box(80);
		public readonly LayoutHarness Harness;

		public Rig()
		{
			var row = new StackPanel { Orientation = Orientation.Horizontal };
			Outer.Child = Inner;
			Outer.AllowDrop = true;
			Inner.AllowDrop = true;
			row.Children.Add(Source);
			row.Children.Add(Outer);
			Harness = new LayoutHarness(row, 400, 260);
		}

		public Point Centre(UIElement e)
		{
			var r = Harness.Allocation(e);
			return new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
		}

		public void Dispose() => Harness.Dispose();

		static Border Box(double size) => new Border
		{
			Width = size, Height = size, Background = new SolidColorBrush(Color.FromArgb(255, 10, 120, 200)),
			HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
		};
	}

	[Fact]
	public void Drag_events_reach_handledEventsToo_handlers_above_a_handled_target()
	{
		Run(() =>
		{
			using var rig = new Rig();
			var log = new List<string>();
			rig.Inner.AddHandler(UIElement.DragOverEvent, new DragEventHandler((s, e) =>
			{
				log.Add("inner:" + e.Handled);
				e.Handled = true;
				e.AcceptedOperation = DataPackageOperation.Copy;
			}), false);
			rig.Outer.AddHandler(UIElement.DragOverEvent, new DragEventHandler((s, e) => log.Add("outer")), false);
			rig.Outer.AddHandler(UIElement.DragOverEvent,
				new DragEventHandler((s, e) => log.Add("outerToo:" + e.Handled)), true);
			rig.Outer.AddHandler(UIElement.DropEvent, new DragEventHandler((s, e) => log.Add("drop")), true);
			rig.Source.DragStarting += (s, e) => e.Data.SetText("x");
			var session = rig.Source.BeginDrag(rig.Centre(rig.Source));
			session.Move(rig.Centre(rig.Inner), DragDropModifiers.LeftButton);
			Assert.Equal(new[] { "inner:False", "outerToo:True" }, log);
			session.Release(rig.Centre(rig.Inner), DragDropModifiers.LeftButton);
			Assert.Contains("drop", log);
		});
	}

	[Fact]
	public void BringIntoViewRequested_reaches_handledEventsToo_handlers_above_the_handler_that_handled_it()
	{
		Run(() =>
		{
			var outer = new StackPanel();
			var inner = new StackPanel();
			var leaf = new Border { Width = 10, Height = 10 };
			outer.Children.Add(inner);
			inner.Children.Add(leaf);
			var log = new List<string>();
			inner.BringIntoViewRequested += (s, e) => { log.Add("inner"); e.Handled = true; };
			outer.AddHandler(UIElement.BringIntoViewRequestedEvent,
				new TypedEventHandler<UIElement, BringIntoViewRequestedEventArgs>((s, e) => log.Add("plain")), false);
			outer.AddHandler(UIElement.BringIntoViewRequestedEvent,
				new TypedEventHandler<UIElement, BringIntoViewRequestedEventArgs>((s, e) => log.Add("too")), true);
			leaf.StartBringIntoView();
			Assert.Equal(new[] { "inner", "too" }, log);
		});
	}

	[Fact]
	public void Every_UIElement_event_property_matches_an_event_of_the_same_name()
	{
		Run(() =>
		{
			foreach (var property in typeof(UIElement).GetProperties(BindingFlags.Public | BindingFlags.Static))
			{
				if (property.PropertyType != typeof(RoutedEvent))
					continue;
				var evt = (RoutedEvent)property.GetValue(null)!;
				string name = property.Name.Substring(0, property.Name.Length - "Event".Length);
				Assert.NotNull(typeof(UIElement).GetEvent(name));
				Assert.Equal(name, evt.ToString());
			}
		});
	}
}
