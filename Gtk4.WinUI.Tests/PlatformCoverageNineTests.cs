using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.UI.Content;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The mouse wheel input of a <see cref="GestureRecognizer"/>.</summary>
public sealed class GestureRecognizerWheelTests : GtkTestBase
{
	static PointerPoint Wheel(int notches) =>
		new PointerPoint(new Point(10, 20), new PointerPointProperties(notches * 120), false, 1);

	static GestureRecognizer Make(GestureSettings settings, out List<string> log)
	{
		var events = new List<string>();
		var recognizer = new GestureRecognizer { GestureSettings = settings };
		recognizer.MouseWheelParameters.PageTranslation = new Point(7, 40);
		recognizer.MouseWheelParameters.CharTranslation = new Point(9, 3);
		recognizer.MouseWheelParameters.DeltaScale = 2f;
		recognizer.MouseWheelParameters.DeltaRotationAngle = 15f;
		recognizer.ManipulationStarted += (s, e) => events.Add("started " + e.Position);
		recognizer.ManipulationUpdated += (s, e) =>
			events.Add($"updated {e.Delta.Translation} {e.Delta.Scale} {e.Delta.Rotation} cum {e.Cumulative.Translation}");
		recognizer.ManipulationCompleted += (s, e) =>
			events.Add($"completed {e.Cumulative.Translation} {e.Cumulative.Scale} {e.Cumulative.Rotation}");
		log = events;
		return recognizer;
	}

	[Fact]
	public void The_wheel_alone_translates_vertically_by_the_page_translation_per_notch()
	{
		Run(() =>
		{
			var recognizer = Make(GestureSettings.ManipulationTranslateY, out var log);
			recognizer.ProcessMouseWheelEvent(Wheel(2), false, false);
			Assert.Equal(new[]
			{
				"started 10,20", "updated 0,80 1 0 cum 0,80", "completed 0,80 1 0",
			}, log);
			log.Clear();
			recognizer.ProcessMouseWheelEvent(Wheel(-1), false, false);
			Assert.Equal("updated 0,-40 1 0 cum 0,-40", log[1]);
			Assert.False(recognizer.IsActive);
		});
	}

	[Fact]
	public void Shift_translates_horizontally_by_the_char_translation()
	{
		Run(() =>
		{
			var recognizer = Make(GestureSettings.ManipulationTranslateRailsX, out var log);
			recognizer.ProcessMouseWheelEvent(Wheel(3), true, false);
			Assert.Equal("updated 27,0 1 0 cum 27,0", log[1]);
		});
	}

	[Fact]
	public void Control_scales_by_the_delta_scale_per_notch()
	{
		Run(() =>
		{
			var recognizer = Make(GestureSettings.ManipulationScale, out var log);
			recognizer.ProcessMouseWheelEvent(Wheel(3), false, true);
			Assert.Equal("updated 0,0 8 0 cum 0,0", log[1]);
			log.Clear();
			recognizer.ProcessMouseWheelEvent(Wheel(-1), false, true);
			Assert.Equal("updated 0,0 0.5 0 cum 0,0", log[1]);
		});
	}

	[Fact]
	public void Control_and_shift_rotate_by_the_delta_rotation_angle_per_notch()
	{
		Run(() =>
		{
			var recognizer = Make(GestureSettings.ManipulationRotate, out var log);
			recognizer.ProcessMouseWheelEvent(Wheel(2), true, true);
			Assert.Equal("updated 0,0 1 30 cum 0,0", log[1]);
			Assert.Equal("completed 0,0 1 30", log[2]);
		});
	}

	[Fact]
	public void Nothing_is_raised_when_the_flag_is_off_the_parameter_is_zero_or_the_wheel_did_not_move()
	{
		Run(() =>
		{
			var recognizer = Make(GestureSettings.ManipulationTranslateX, out var log);
			recognizer.ProcessMouseWheelEvent(Wheel(1), false, false);
			recognizer.ProcessMouseWheelEvent(Wheel(1), false, true);
			recognizer.ProcessMouseWheelEvent(Wheel(1), true, true);
			recognizer.ProcessMouseWheelEvent(Wheel(0), true, false);
			Assert.Empty(log);

			recognizer = Make(GestureSettings.ManipulationTranslateY, out log);
			recognizer.MouseWheelParameters.PageTranslation = default;
			recognizer.ProcessMouseWheelEvent(Wheel(1), false, false);
			Assert.Empty(log);
			Assert.Throws<ArgumentNullException>(() => recognizer.ProcessMouseWheelEvent(null!, false, false));
		});
	}

	[Fact]
	public void A_wheel_step_completes_a_manipulation_that_is_under_way()
	{
		Run(() =>
		{
			var recognizer = Make(GestureSettings.ManipulationTranslateX | GestureSettings.ManipulationTranslateY,
				out var log);
			var props = new PointerPointProperties(true, false, false, false, false);
			recognizer.ProcessDownEvent(new PointerPoint(new Point(0, 0), props, true, 1));
			recognizer.ProcessMoveEvents(new List<PointerPoint> { new PointerPoint(new Point(30, 0), props, true, 2) });
			Assert.True(recognizer.IsActive);
			log.Clear();
			recognizer.ProcessMouseWheelEvent(Wheel(1), false, false);
			Assert.False(recognizer.IsActive);
			Assert.StartsWith("completed 30,0", log[0]);
			Assert.Equal(4, log.Count);
		});
	}
}

/// <summary>The legacy and system-compositor members that WinUI 3 has and the layer answers as the real API does.</summary>
public sealed class PlatformLegacyMemberTests : GtkTestBase
{
	[Fact]
	public void A_window_has_no_core_window_and_no_core_dispatcher_as_in_WinUI_3()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			Assert.Null(window.CoreWindow);
			Assert.Null(window.Dispatcher);
			window.Close();
		});
	}

	[Fact]
	public void The_system_visual_members_have_no_system_compositor_to_work_with()
	{
		Run(() =>
		{
			var queue = DispatcherQueue.GetForCurrentThread()!;
			Assert.Throws<ArgumentNullException>(() => ContentIsland.CreateForSystemVisual(queue, null!));
			Assert.Throws<ArgumentNullException>(() => ContentIsland.CreateForSystemVisual(null!, null!));
			Assert.Throws<ArgumentNullException>(() => ContentIsland.FindAllForSystemCompositor(null!));
			Assert.Throws<ArgumentNullException>(() => ContentIsland.GetBySystemVisual(null!));
			Assert.Throws<ArgumentNullException>(() => ChildSiteLink.CreateForSystemVisual(null!, null!));
		});
	}
}

/// <summary>The Locked state of the lock keys in the keyboard sources.</summary>
public sealed class KeyLockStateTests : GtkTestBase
{
	static bool Locked(global::Windows.UI.Core.CoreVirtualKeyStates state) =>
		(state & global::Windows.UI.Core.CoreVirtualKeyStates.Locked) != 0;

	[Fact]
	public void The_lock_keys_report_Locked_while_the_keyboard_has_them_on_and_other_keys_never_do()
	{
		Run(() =>
		{
			var on = new HashSet<global::Windows.System.VirtualKey> { global::Windows.System.VirtualKey.CapitalLock };
			KeyLockState.Reader = k => on.Contains(k);
			try
			{
				Assert.True(Locked(
					InputKeyboardSource.GetKeyStateForCurrentThread(global::Windows.System.VirtualKey.CapitalLock)));
				Assert.False(Locked(
					InputKeyboardSource.GetKeyStateForCurrentThread(global::Windows.System.VirtualKey.NumberKeyLock)));
				on.Add(global::Windows.System.VirtualKey.NumberKeyLock);
				on.Add(global::Windows.System.VirtualKey.Scroll);
				on.Add(global::Windows.System.VirtualKey.A);
				Assert.True(Locked(
					InputKeyboardSource.GetKeyStateForCurrentThread(global::Windows.System.VirtualKey.NumberKeyLock)));
				Assert.True(Locked(
					InputKeyboardSource.GetKeyStateForCurrentThread(global::Windows.System.VirtualKey.Scroll)));
				Assert.False(Locked(
					InputKeyboardSource.GetKeyStateForCurrentThread(global::Windows.System.VirtualKey.A)));
			}
			finally
			{
				KeyLockState.Reader = null;
			}
		});
	}

	[DllImport("user32.dll")]
	static extern short GetKeyState(int virtualKey);

	[Fact]
	public void The_gdk_reading_matches_the_os_toggle_state_of_each_lock_key_on_windows()
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			Assert.False(KeyLockState.IsLocked(global::Windows.System.VirtualKey.Shift));
			return;
		}
		Run(() =>
		{
			foreach (var (key, vk) in new[]
			{
				(global::Windows.System.VirtualKey.CapitalLock, 0x14),
				(global::Windows.System.VirtualKey.NumberKeyLock, 0x90),
				(global::Windows.System.VirtualKey.Scroll, 0x91),
			})
				Assert.Equal((GetKeyState(vk) & 1) != 0, KeyLockState.IsLocked(key));
			Assert.False(KeyLockState.IsLocked(global::Windows.System.VirtualKey.Shift));
		});
	}

	[Fact]
	public void The_island_keyboard_source_reports_Locked_from_the_reader()
	{
		Run(() =>
		{
			using var harness = new OverlayHarness(200, 200);
			var island = ContentIsland.Create(harness.Window.Compositor.CreateContainerVisual());
			var source = InputKeyboardSource.GetForIsland(island);
			KeyLockState.Reader = k => k == global::Windows.System.VirtualKey.CapitalLock;
			try
			{
				Assert.True((source.GetKeyState(global::Windows.System.VirtualKey.CapitalLock)
					& VirtualKeyStates.Locked) != 0);
				Assert.True((source.GetCurrentKeyState(global::Windows.System.VirtualKey.CapitalLock)
					& VirtualKeyStates.Locked) != 0);
				Assert.True((source.GetKeyState(global::Windows.System.VirtualKey.NumberKeyLock)
					& VirtualKeyStates.Locked) == 0);
			}
			finally
			{
				KeyLockState.Reader = null;
			}
		});
	}
}
