using System.Collections.Generic;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Manipulation events and the gesture recogniser, driven through the engine's managed raise seam.</summary>
public class ManipulationTests : GtkTestBase
{
	static void Down(UIElement e, double x, double y) =>
		e.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(x, y), 1, true);

	static void Move(UIElement e, double x, double y) => e.Peer.RaiseMouseMove(new Wpf.Point(x, y));

	static void Up(UIElement e, double x, double y) =>
		e.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(x, y), 1, false);

	static Rectangle Draggable(ManipulationModes mode, List<string> log)
	{
		var rect = new Rectangle { ManipulationMode = mode };
		rect.ManipulationStarted += (s, e) => log.Add($"started {e.Position.X},{e.Position.Y}");
		rect.ManipulationDelta += (s, e) => log.Add($"delta {e.Delta.Translation.X},{e.Delta.Translation.Y}"
			+ $" total {e.Cumulative.Translation.X},{e.Cumulative.Translation.Y}");
		rect.ManipulationCompleted += (s, e) => log.Add($"completed {e.Cumulative.Translation.X},{e.Cumulative.Translation.Y}");
		return rect;
	}

	[Fact]
	public void ManipulationMode_defaults_to_System_and_stores_flags()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			Assert.Equal(ManipulationModes.System, rect.ManipulationMode);
			rect.ManipulationMode = ManipulationModes.TranslateX | ManipulationModes.TranslateY;
			Assert.Equal((ManipulationModes)3, rect.ManipulationMode);
			Assert.Equal(65535u, (uint)ManipulationModes.All);
		});
	}

	[Fact]
	public void A_drag_past_the_threshold_raises_started_delta_and_completed()
	{
		Run(() =>
		{
			var log = new List<string>();
			var rect = Draggable(ManipulationModes.TranslateX | ManipulationModes.TranslateY, log);
			Down(rect, 5, 5);
			Move(rect, 6, 6);
			Assert.Empty(log);
			Move(rect, 15, 5);
			Move(rect, 25, 10);
			Up(rect, 25, 10);
			Assert.Equal(new[]
			{
				"started 5,5", "delta 10,0 total 10,0", "delta 10,5 total 20,5", "completed 20,5",
			}, log);
		});
	}

	[Fact]
	public void TranslateX_alone_ignores_vertical_movement()
	{
		Run(() =>
		{
			var log = new List<string>();
			var rect = Draggable(ManipulationModes.TranslateX, log);
			Down(rect, 0, 0);
			Move(rect, 10, 30);
			Up(rect, 10, 30);
			Assert.Equal("delta 10,0 total 10,0", log[1]);
			Assert.Equal("completed 10,0", log[2]);
		});
	}

	[Fact]
	public void The_System_mode_alone_and_None_raise_nothing()
	{
		Run(() =>
		{
			foreach (var mode in new[] { ManipulationModes.System, ManipulationModes.None, ManipulationModes.Rotate })
			{
				var log = new List<string>();
				var rect = Draggable(mode, log);
				Down(rect, 0, 0);
				Move(rect, 30, 30);
				Up(rect, 30, 30);
				Assert.Empty(log);
			}
		});
	}

	[Fact]
	public void The_pointer_is_captured_during_the_drag_and_released_at_its_end()
	{
		Run(() =>
		{
			var rect = Draggable(ManipulationModes.All, new List<string>());
			Down(rect, 0, 0);
			Move(rect, 20, 0);
			Assert.True(rect.Peer.IsMouseCaptured);
			Up(rect, 20, 0);
			Assert.False(rect.Peer.IsMouseCaptured);
		});
	}

	[Fact]
	public void Complete_in_a_delta_handler_ends_the_manipulation()
	{
		Run(() =>
		{
			var log = new List<string>();
			var rect = new Rectangle { ManipulationMode = ManipulationModes.All };
			rect.ManipulationDelta += (s, e) =>
			{
				log.Add("delta");
				e.Complete();
			};
			rect.ManipulationCompleted += (s, e) => log.Add("completed");
			Down(rect, 0, 0);
			Move(rect, 10, 0);
			Move(rect, 20, 0);
			Up(rect, 20, 0);
			Assert.Equal(new[] { "delta", "completed" }, log);
		});
	}

	[Fact]
	public void Velocity_is_distance_per_millisecond_and_the_container_is_the_element()
	{
		Run(() =>
		{
			var rect = new Rectangle { ManipulationMode = ManipulationModes.All };
			ManipulationDeltaRoutedEventArgs? seen = null;
			rect.ManipulationDelta += (s, e) => seen = e;
			rect.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(0, 0), 1, true, 1000);
			rect.Peer.RaiseMouseMove(new Wpf.Point(20, 0), 1010);
			Assert.NotNull(seen);
			Assert.Same(rect, seen!.Container);
			Assert.Equal(2f, seen.Velocities.Linear.X, 3);
			Assert.False(seen.IsInertial);
			Assert.Equal(WpfInput.MouseButtonState.Pressed, WpfInput.Mouse.LeftButton);
			Up(rect, 20, 0);
		});
	}

	[Fact]
	public void Only_the_innermost_enabled_element_takes_the_drag()
	{
		Run(() =>
		{
			var outer = new StackPanel { ManipulationMode = ManipulationModes.All };
			var inner = new Rectangle { ManipulationMode = ManipulationModes.All, Width = 20, Height = 20 };
			outer.Children.Add(inner);
			var log = new List<string>();
			outer.ManipulationStarted += (s, e) => log.Add("outer");
			inner.ManipulationStarted += (s, e) => log.Add("inner");
			Down(inner, 0, 0);
			Move(inner, 12, 0);
			Up(inner, 12, 0);
			Assert.Equal(new[] { "inner" }, log);
		});
	}

	static PointerPoint Capture(UIElement e, System.Action raise)
	{
		PointerPoint? point = null;
		PointerEventHandler pressed = (s, a) => point = a.GetCurrentPoint(null!);
		e.PointerPressed += pressed;
		e.PointerMoved += pressed;
		e.PointerReleased += pressed;
		raise();
		e.PointerPressed -= pressed;
		e.PointerMoved -= pressed;
		e.PointerReleased -= pressed;
		return point!;
	}

	[Fact]
	public void GestureRecognizer_raises_Tapped_with_the_tap_count()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			var recognizer = new GestureRecognizer { GestureSettings = GestureSettings.Tap | GestureSettings.DoubleTap };
			var taps = new List<uint>();
			recognizer.Tapped += (s, e) => taps.Add(e.TapCount);
			for (int i = 0; i < 2; i++)
			{
				recognizer.ProcessDownEvent(Capture(rect, () => Down(rect, 3, 4)));
				recognizer.ProcessUpEvent(Capture(rect, () => Up(rect, 3, 4)));
			}
			Assert.Equal(new uint[] { 1, 2 }, taps);
		});
	}

	[Fact]
	public void GestureRecognizer_without_the_setting_raises_nothing_and_a_drag_is_not_a_tap()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			var recognizer = new GestureRecognizer { GestureSettings = GestureSettings.Tap };
			int taps = 0;
			recognizer.Tapped += (s, e) => taps++;
			recognizer.GestureSettings = GestureSettings.None;
			recognizer.ProcessDownEvent(Capture(rect, () => Down(rect, 0, 0)));
			recognizer.ProcessUpEvent(Capture(rect, () => Up(rect, 0, 0)));
			Assert.Equal(0, taps);
			recognizer.GestureSettings = GestureSettings.Tap | GestureSettings.ManipulationTranslateX;
			recognizer.ProcessDownEvent(Capture(rect, () => Down(rect, 0, 0)));
			recognizer.ProcessMoveEvents(new[] { Capture(rect, () => Move(rect, 30, 0)) });
			Assert.True(recognizer.IsActive);
			recognizer.ProcessUpEvent(Capture(rect, () => Up(rect, 30, 0)));
			Assert.Equal(0, taps);
			Assert.False(recognizer.IsActive);
		});
	}

	[Fact]
	public void GestureRecognizer_translation_manipulation_reports_cumulative_translation()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			var recognizer = new GestureRecognizer { GestureSettings = GestureSettings.ManipulationTranslateX | GestureSettings.ManipulationTranslateY };
			var log = new List<string>();
			recognizer.ManipulationStarted += (s, e) => log.Add("started");
			recognizer.ManipulationUpdated += (s, e) => log.Add($"updated {e.Delta.Translation.X},{e.Cumulative.Translation.Y}");
			recognizer.ManipulationCompleted += (s, e) => log.Add($"completed {e.Cumulative.Translation.X}");
			recognizer.ProcessDownEvent(Capture(rect, () => Down(rect, 0, 0)));
			recognizer.ProcessMoveEvents(new[] { Capture(rect, () => Move(rect, 10, 5)) });
			recognizer.ProcessMoveEvents(new[] { Capture(rect, () => Move(rect, 14, 9)) });
			recognizer.ProcessUpEvent(Capture(rect, () => Up(rect, 14, 9)));
			Assert.Equal(new[] { "started", "updated 10,5", "updated 4,9", "completed 14" }, log);
		});
	}
}
