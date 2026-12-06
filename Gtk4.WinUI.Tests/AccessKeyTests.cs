using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Access keys: display mode, narrowing, scopes, Alt+key, and the default actions.</summary>
public class AccessKeyTests : GtkTestBase
{
	sealed class Rig
	{
		public Window Window = new Window { NoActivate = true };
		public StackPanel Root = new StackPanel();
		public List<string> Log = new List<string>();

		public Rig()
		{
			Window.Content = Root;
		}

		public T Add<T>(T element, string accessKey, string name) where T : UIElement
		{
			element.AccessKey = accessKey;
			element.AccessKeyDisplayRequested += (s, e) => Log.Add(name + ":show:" + e.PressedKeys);
			element.AccessKeyDisplayDismissed += (s, e) => Log.Add(name + ":hide");
			element.AccessKeyInvoked += (s, e) => Log.Add(name + ":invoked");
			Root.Children.Add(element);
			return element;
		}
	}

	static void Press(Rig rig, WpfInput.Key key, WpfInput.ModifierKeys modifiers = WpfInput.ModifierKeys.None)
	{
		try
		{
			rig.Root.Peer.RaiseKeyDownForTest(key, modifiers);
		}
		finally
		{
			WpfInput.Keyboard.Modifiers = WpfInput.ModifierKeys.None;
			// The pressed-key set is process-wide: a key left down shows in later GetKeyStateForCurrentThread tests.
			WpfInput.Keyboard.SetKeyUp(key);
		}
	}

	static void TapAlt(Rig rig)
	{
		Press(rig, WpfInput.Key.LeftAlt, WpfInput.ModifierKeys.Alt);
		rig.Root.Peer.RaiseKeyUpForTest(WpfInput.Key.LeftAlt);
	}

	static void Reset()
	{
		AccessKeyManager.ExitDisplayMode();
		AccessKeyManager.AreKeyTipsEnabled = true;
	}

	[Fact]
	public void Defaults_follow_WinUI()
	{
		Run(() =>
		{
			var b = new Button();
			Assert.Equal(string.Empty, b.AccessKey);
			Assert.False(b.IsAccessKeyScope);
			Assert.True(b.ExitDisplayModeOnAccessKeyInvoked);
			Assert.Equal(KeyTipPlacementMode.Auto, b.KeyTipPlacementMode);
			Assert.Equal(KeyboardAcceleratorPlacementMode.Auto, b.KeyboardAcceleratorPlacementMode);
			Assert.Null(b.AccessKeyScopeOwner);
			Assert.True(AccessKeyManager.AreKeyTipsEnabled);
			Assert.False(AccessKeyManager.IsDisplayModeEnabled);
		});
	}

	[Fact]
	public void Alt_alone_toggles_display_mode_and_shows_the_keyed_elements_only()
	{
		Run(() =>
		{
			try
			{
				var rig = new Rig();
				rig.Add(new Button(), "A", "a");
				rig.Add(new Button(), "B", "b");
				rig.Root.Children.Add(new Button());
				var changes = 0;
				AccessKeyManager.IsDisplayModeEnabledChanged += (s, e) => changes++;
				TapAlt(rig);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Equal(new[] { "a:show:", "b:show:" }, rig.Log);
				rig.Log.Clear();
				TapAlt(rig);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Equal(new[] { "a:hide", "b:hide" }, rig.Log);
				Assert.Equal(2, changes);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void A_window_without_access_keys_never_enters_display_mode_and_keeps_Escape_for_the_elements()
	{
		Run(() =>
		{
			try
			{
				var rig = new Rig();
				rig.Root.Children.Add(new Button());
				TapAlt(rig);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
				var escapes = 0;
				rig.Root.KeyDown += (s, e) => escapes++;
				Press(rig, WpfInput.Key.Escape);
				Assert.Equal(1, escapes);
				AccessKeyManager.EnterDisplayMode(rig.Window.Content.XamlRoot);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void Closing_the_window_in_display_mode_leaves_it_and_the_next_Alt_in_another_window_enters_it()
	{
		Run(() =>
		{
			try
			{
				var first = new Rig();
				first.Add(new Button(), "F", "f");
				TapAlt(first);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				first.Window.Close();
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
				var second = new Rig();
				second.Add(new Button(), "G", "g");
				TapAlt(second);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Contains("g:show:", second.Log);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void Typing_the_access_key_invokes_the_button_and_leaves_display_mode()
	{
		Run(() =>
		{
			try
			{
				var rig = new Rig();
				var a = rig.Add(new Button(), "A", "a");
				var b = rig.Add(new Button(), "B", "b");
				int clicks = 0;
				a.Click += (s, e) => clicks++;
				TapAlt(rig);
				rig.Log.Clear();
				Press(rig, WpfInput.Key.A);
				Assert.Equal(1, clicks);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Equal(new[] { "a:invoked", "a:hide", "b:hide" }, rig.Log);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void A_handled_AccessKeyInvoked_skips_the_default_action()
	{
		Run(() =>
		{
			try
			{
				var rig = new Rig();
				var a = rig.Add(new Button(), "A", "a");
				int clicks = 0;
				a.Click += (s, e) => clicks++;
				a.AccessKeyInvoked += (s, e) => e.Handled = true;
				TapAlt(rig);
				Press(rig, WpfInput.Key.A);
				Assert.Equal(0, clicks);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void Alt_with_an_access_key_invokes_without_Alt_alone_and_ignores_unknown_keys()
	{
		Run(() =>
		{
			try
			{
				var rig = new Rig();
				var a = rig.Add(new Button(), "K", "k");
				int clicks = 0;
				a.Click += (s, e) => clicks++;
				Press(rig, WpfInput.Key.Z, WpfInput.ModifierKeys.Alt);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Equal(0, clicks);
				Press(rig, WpfInput.Key.K, WpfInput.ModifierKeys.Alt);
				Assert.Equal(1, clicks);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void Access_keys_of_several_characters_narrow_the_display_until_complete()
	{
		Run(() =>
		{
			try
			{
				var rig = new Rig();
				var ab = rig.Add(new Button(), "AB", "ab");
				var ac = rig.Add(new Button(), "AC", "ac");
				var d = rig.Add(new Button(), "D", "d");
				int clicks = 0;
				ab.Click += (s, e) => clicks++;
				ac.Click += (s, e) => clicks--;
				TapAlt(rig);
				rig.Log.Clear();
				Press(rig, WpfInput.Key.A);
				Assert.Equal(new[] { "d:hide", "ab:show:A", "ac:show:A" }, rig.Log);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Equal(0, clicks);
				Press(rig, WpfInput.Key.Q);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				rig.Log.Clear();
				Press(rig, WpfInput.Key.B);
				Assert.Equal(1, clicks);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Contains("ab:invoked", rig.Log);
				Assert.DoesNotContain("ac:invoked", rig.Log);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void An_access_key_scope_is_entered_by_its_owner_and_left_with_Escape()
	{
		Run(() =>
		{
			try
			{
				var rig = new Rig();
				var tab = new StackPanel { IsAccessKeyScope = true };
				var inner = new Button();
				inner.AccessKey = "X";
				inner.AccessKeyDisplayRequested += (s, e) => rig.Log.Add("x:show:" + e.PressedKeys);
				inner.AccessKeyDisplayDismissed += (s, e) => rig.Log.Add("x:hide");
				tab.Children.Add(inner);
				rig.Add(tab, "T", "t");
				rig.Add(new Button(), "B", "b");
				int clicks = 0;
				inner.Click += (s, e) => clicks++;
				TapAlt(rig);
				Assert.Equal(new[] { "t:show:", "b:show:" }, rig.Log);
				rig.Log.Clear();
				Press(rig, WpfInput.Key.X);
				Assert.Equal(0, clicks);
				Press(rig, WpfInput.Key.T);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Equal(new[] { "t:invoked", "t:hide", "b:hide", "x:show:" }, rig.Log);
				rig.Log.Clear();
				Press(rig, WpfInput.Key.Escape);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Equal(new[] { "x:hide", "t:show:", "b:show:" }, rig.Log);
				Press(rig, WpfInput.Key.T);
				Press(rig, WpfInput.Key.X);
				Assert.Equal(1, clicks);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void Escape_leaves_display_mode_and_disabled_or_collapsed_elements_are_not_shown()
	{
		Run(() =>
		{
			try
			{
				var rig = new Rig();
				rig.Add(new Button(), "A", "a");
				rig.Add(new Button { IsEnabled = false }, "B", "b");
				rig.Add(new Button { Visibility = Visibility.Collapsed }, "C", "c");
				TapAlt(rig);
				Assert.Equal(new[] { "a:show:" }, rig.Log);
				Press(rig, WpfInput.Key.Escape);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void AreKeyTipsEnabled_false_turns_access_keys_off()
	{
		Run(() =>
		{
			try
			{
				var rig = new Rig();
				var a = rig.Add(new Button(), "A", "a");
				int clicks = 0;
				a.Click += (s, e) => clicks++;
				AccessKeyManager.AreKeyTipsEnabled = false;
				TapAlt(rig);
				Press(rig, WpfInput.Key.A, WpfInput.ModifierKeys.Alt);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Equal(0, clicks);
				AccessKeyManager.AreKeyTipsEnabled = true;
				TapAlt(rig);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				AccessKeyManager.AreKeyTipsEnabled = false;
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void An_access_key_gives_a_text_box_focus_and_ExitDisplayModeOnAccessKeyInvoked_can_keep_the_mode()
	{
		Run(() =>
		{
			try
			{
				var rig = new Rig();
				var box = rig.Add(new TextBox(), "T", "t");
				var keep = rig.Add(new Button { ExitDisplayModeOnAccessKeyInvoked = false }, "K", "k");
				AccessKeyManager.EnterDisplayMode(rig.Window.Content.XamlRoot);
				Press(rig, WpfInput.Key.T);
				Assert.Same(box, FocusManager.GetFocusedElement());
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
				AccessKeyManager.EnterDisplayMode(rig.Window.Content.XamlRoot);
				rig.Log.Clear();
				Press(rig, WpfInput.Key.K);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Equal(new[] { "k:invoked", "t:show:", "k:show:" }, rig.Log);
				box.Peer.SetFocusedInternal(false);
			}
			finally
			{
				Reset();
			}
		});
	}
}
