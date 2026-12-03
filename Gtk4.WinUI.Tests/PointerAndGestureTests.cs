using System.Collections.Generic;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Pointer and gesture events, driven through the engine's managed raise seam (no real input).</summary>
public class PointerAndGestureTests : GtkTestBase
{
	static readonly Wpf.Point P = new Wpf.Point(3, 4);

	static void Press(UIElement e, WpfInput.MouseButton button = WpfInput.MouseButton.Left, int clicks = 1)
	{
		e.Peer.RaiseMouseButton(button, P, clicks, true);
		e.Peer.RaiseMouseButton(button, P, clicks, false);
	}

	[Fact]
	public void Pointer_press_and_release_carry_the_button_and_position()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			var seen = new List<string>();
			PointerPoint? pressed = null;
			rect.PointerPressed += (s, e) =>
			{
				pressed = e.GetCurrentPoint(rect);
				seen.Add("pressed");
			};
			rect.PointerReleased += (s, e) =>
			{
				seen.Add("released:" + e.GetCurrentPoint(rect).Properties.PointerUpdateKind);
			};
			rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, P, 1, true);
			rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, P, 1, false);

			Assert.Equal(new[] { "pressed", "released:LeftButtonReleased" }, seen);
			Assert.Equal(new Point(3, 4), pressed!.Position);
			Assert.True(pressed.Properties.IsLeftButtonPressed);
			Assert.False(pressed.Properties.IsRightButtonPressed);
			Assert.Equal(PointerUpdateKind.LeftButtonPressed, pressed.Properties.PointerUpdateKind);
			Assert.Equal(PointerDeviceType.Mouse, pressed.PointerDeviceType);
			Assert.True(pressed.IsInContact);
		});
	}

	[Fact]
	public void Right_press_reports_the_right_button()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			PointerPointProperties? props = null;
			rect.PointerPressed += (s, e) => props = e.GetCurrentPoint(null!).Properties;
			rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, P, 1, true);
			rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, P, 1, false);
			Assert.True(props!.IsRightButtonPressed);
			Assert.Equal(PointerUpdateKind.RightButtonPressed, props.PointerUpdateKind);
		});
	}

	[Fact]
	public void Pointer_events_bubble_and_Handled_stops_them()
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var child = new Rectangle();
			parent.Children.Add(child);
			var log = new List<string>();
			parent.PointerPressed += (s, e) => log.Add("parent:" + ((Rectangle)e.OriginalSource).GetType().Name);
			child.PointerPressed += (s, e) => log.Add("child");
			child.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, P, 1, true);
			Assert.Equal(new[] { "child", "parent:Rectangle" }, log);

			log.Clear();
			child.PointerPressed += (s, e) => e.Handled = true;
			child.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, P, 1, true);
			Assert.Equal(new[] { "child" }, log);
		});
	}

	[Fact]
	public void Pointer_moved_entered_and_exited()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			var log = new List<string>();
			rect.PointerEntered += (s, e) => log.Add("entered");
			rect.PointerMoved += (s, e) => log.Add("moved");
			rect.PointerExited += (s, e) => log.Add("exited");
			rect.Peer.SimulateMouseEnterForTest();
			rect.Peer.RaiseMouseMove(P);
			rect.Peer.SimulateMouseLeaveForTest();
			Assert.Equal(new[] { "entered", "moved", "exited" }, log);
		});
	}

	[Fact]
	public void Pointer_wheel_reports_the_delta()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			int delta = 0;
			rect.PointerWheelChanged += (s, e) => delta = e.GetCurrentPoint(rect).Properties.MouseWheelDelta;
			rect.Peer.RaiseMouseWheel(-120);
			Assert.Equal(-120, delta);
		});
	}

	[Fact]
	public void CapturePointer_captures_and_release_raises_CaptureLost()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			int lost = 0;
			rect.PointerCaptureLost += (s, e) => lost++;
			Pointer? pointer = null;
			rect.PointerPressed += (s, e) => pointer = e.Pointer;
			rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, P, 1, true);
			try
			{
				Assert.NotNull(pointer);
				Assert.Equal(1u, pointer!.PointerId);
				Assert.True(rect.CapturePointer(pointer));
				Assert.Single(rect.PointerCaptures);
				rect.ReleasePointerCapture(pointer);
				Assert.Empty(rect.PointerCaptures);
				Assert.Equal(1, lost);
			}
			finally
			{
				rect.ReleasePointerCaptures();
				rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, P, 1, false);
			}
		});
	}

	[Fact]
	public void Tapped_is_raised_for_a_press_and_release_and_carries_the_position()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			Point at = default;
			int taps = 0;
			rect.Tapped += (s, e) =>
			{
				taps++;
				at = e.GetPosition(rect);
				Assert.Equal(PointerDeviceType.Mouse, e.PointerDeviceType);
			};
			Press(rect);
			Assert.Equal(1, taps);
			Assert.Equal(new Point(3, 4), at);
		});
	}

	[Fact]
	public void A_release_without_a_press_on_the_element_is_not_a_tap()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			int taps = 0;
			rect.Tapped += (s, e) => taps++;
			rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, P, 1, false);
			Assert.Equal(0, taps);
		});
	}

	[Fact]
	public void The_second_tap_is_a_DoubleTapped_and_the_right_button_a_RightTapped()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			var log = new List<string>();
			rect.Tapped += (s, e) => log.Add("tapped");
			rect.DoubleTapped += (s, e) => log.Add("double");
			rect.RightTapped += (s, e) => log.Add("right");
			Press(rect);
			Press(rect, clicks: 2);
			Press(rect, WpfInput.MouseButton.Right);
			Assert.Equal(new[] { "tapped", "double", "right" }, log);
		});
	}

	[Fact]
	public void Tapped_reaches_a_Button_that_handles_the_mouse_and_Handled_stops_the_parent()
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var button = new Button();
			parent.Children.Add(button);
			int parentTaps = 0, buttonTaps = 0;
			parent.Tapped += (s, e) => parentTaps++;
			button.Tapped += (s, e) => buttonTaps++;
			Press(button);
			Assert.Equal(1, buttonTaps);
			Assert.Equal(1, parentTaps);

			button.Tapped += (s, e) => e.Handled = true;
			Press(button);
			Assert.Equal(2, buttonTaps);
			Assert.Equal(1, parentTaps);
		});
	}

	[Fact]
	public void IsTapEnabled_false_suppresses_Tapped_and_Holding_is_never_raised()
	{
		Run(() =>
		{
			var rect = new Rectangle { IsTapEnabled = false };
			int taps = 0, holds = 0;
			rect.Tapped += (s, e) => taps++;
			rect.Holding += (s, e) => holds++;
			Press(rect);
			Assert.Equal(0, taps);
			Assert.Equal(0, holds);
		});
	}

	class Probe : Button
	{
		public List<string> Log { get; } = new List<string>();

		protected override void OnPointerPressed(PointerRoutedEventArgs e) => Log.Add("class:pressed");

		protected override void OnTapped(TappedRoutedEventArgs e)
		{
			Log.Add("class:tapped");
			e.Handled = true;
		}
	}

	[Fact]
	public void A_Control_override_runs_without_a_subscription_and_before_the_event()
	{
		Run(() =>
		{
			var probe = new Probe();
			probe.PointerPressed += (s, e) => probe.Log.Add("event:pressed");
			probe.Tapped += (s, e) => probe.Log.Add("event:tapped");
			Press(probe);
			Assert.Equal(new[] { "class:pressed", "event:pressed", "class:tapped" }, probe.Log);
		});
	}

	class CodeBehindProbe : Button
	{
		public List<string> Log { get; } = new List<string>();

		// A code-behind handler that shares its name with the class handler virtual.
		void OnKeyDown(object sender, KeyRoutedEventArgs e) => Log.Add("codebehind:key");

		protected override void OnTapped(TappedRoutedEventArgs e) => Log.Add("class:tapped");
	}

	[Fact]
	public void A_code_behind_handler_named_like_a_class_handler_does_not_break_construction_or_the_override()
	{
		Run(() =>
		{
			var probe = new CodeBehindProbe();
			Press(probe);
			Assert.Equal(new[] { "class:tapped" }, probe.Log);
		});
	}
}
