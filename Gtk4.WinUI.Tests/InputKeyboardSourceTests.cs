using Microsoft.UI.Input;
using Windows.System;
using Windows.UI.Core;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class InputKeyboardSourceTests : GtkTestBase
{
	[Fact]
	public void GetKeyStateForCurrentThread_reports_the_keys_the_engine_saw_pressed()
	{
		Run(() =>
		{
			// The pressed-key set is process-wide, and tests that raise a key with RaiseKeyDownForTest alone leave it
			// down (Ctrl+A, access keys), so both keys this test reads start released.
			WpfInput.Keyboard.SetKeyUp(WpfInput.Key.A);
			WpfInput.Keyboard.SetKeyUp(WpfInput.Key.B);
			Assert.Equal(CoreVirtualKeyStates.None, InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.B));
			Assert.Equal(CoreVirtualKeyStates.None, InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.A));
			WpfInput.Keyboard.SetKeyDown(WpfInput.Key.A);
			try
			{
				Assert.Equal(CoreVirtualKeyStates.Down, InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.A));
				Assert.Equal(CoreVirtualKeyStates.None, InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.B));
			}
			finally
			{
				WpfInput.Keyboard.SetKeyUp(WpfInput.Key.A);
			}
			Assert.Equal(CoreVirtualKeyStates.None, InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.A));
		});
	}

	[Fact]
	public void The_modifier_keys_follow_the_keyboard_modifiers()
	{
		Run(() =>
		{
			WpfInput.Keyboard.Modifiers = WpfInput.ModifierKeys.Control | WpfInput.ModifierKeys.Shift;
			try
			{
				Assert.Equal(CoreVirtualKeyStates.Down, InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control));
				Assert.Equal(CoreVirtualKeyStates.Down, InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift));
				Assert.Equal(CoreVirtualKeyStates.None, InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Menu));
			}
			finally
			{
				WpfInput.Keyboard.Modifiers = WpfInput.ModifierKeys.None;
			}
		});
	}
}
