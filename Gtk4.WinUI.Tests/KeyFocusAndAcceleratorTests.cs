using System.Collections.Generic;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Windows.System;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Keyboard, focus and accelerator behaviour, driven through the engine's managed raise seam.</summary>
public class KeyFocusAndAcceleratorTests : GtkTestBase
{
	[Theory]
	[InlineData(WpfInput.Key.A, VirtualKey.A)]
	[InlineData(WpfInput.Key.Z, VirtualKey.Z)]
	[InlineData(WpfInput.Key.D5, VirtualKey.Number5)]
	[InlineData(WpfInput.Key.NumPad3, VirtualKey.NumberPad3)]
	[InlineData(WpfInput.Key.F5, VirtualKey.F5)]
	[InlineData(WpfInput.Key.F24, VirtualKey.F24)]
	[InlineData(WpfInput.Key.Return, VirtualKey.Enter)]
	[InlineData(WpfInput.Key.Escape, VirtualKey.Escape)]
	[InlineData(WpfInput.Key.Back, VirtualKey.Back)]
	[InlineData(WpfInput.Key.Left, VirtualKey.Left)]
	[InlineData(WpfInput.Key.Delete, VirtualKey.Delete)]
	[InlineData(WpfInput.Key.LeftCtrl, VirtualKey.LeftControl)]
	[InlineData(WpfInput.Key.OemPlus, (VirtualKey)187)]
	public void KeyDown_reports_the_WinUI_virtual_key(WpfInput.Key wpf, VirtualKey expected)
	{
		Run(() =>
		{
			var rect = new Rectangle();
			KeyRoutedEventArgs? seen = null;
			rect.KeyDown += (s, e) => seen = e;
			rect.Peer.RaiseKeyDownForTest(wpf);
			Assert.NotNull(seen);
			Assert.Equal(expected, seen!.Key);
			Assert.Equal(expected, seen.OriginalKey);
			Assert.Same(rect, seen.OriginalSource);
		});
	}

	[Fact]
	public void KeyDown_and_KeyUp_bubble_and_Handled_stops_them()
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var child = new Rectangle();
			parent.Children.Add(child);
			var log = new List<string>();
			parent.KeyDown += (s, e) => log.Add("parent:down");
			parent.KeyUp += (s, e) => log.Add("parent:up");
			child.KeyDown += (s, e) => { log.Add("child:down"); e.Handled = true; };
			child.KeyUp += (s, e) => log.Add("child:up");
			child.Peer.RaiseKeyDownForTest(WpfInput.Key.B);
			child.Peer.RaiseKeyUpForTest(WpfInput.Key.B);
			Assert.Equal(new[] { "child:down", "child:up", "parent:up" }, log);
		});
	}

	[Fact]
	public void CharacterReceived_is_raised_per_character()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			var text = new List<char>();
			rect.CharacterReceived += (s, e) => text.Add(e.Character);
			var raise = typeof(Wpf.UIElement).GetMethod(
				"RaiseEvent", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
				null, new[] { typeof(Wpf.RoutedEventArgs) }, null)!;
			raise.Invoke(rect.Peer, new object[]
			{
				new WpfInput.TextCompositionEventArgs(Wpf.UIElement.TextInputEvent, "hi"),
			});
			Assert.Equal(new[] { 'h', 'i' }, text);
		});
	}

	class KeyProbe : Button
	{
		public List<string> Log { get; } = new List<string>();

		protected override void OnKeyDown(KeyRoutedEventArgs e) => Log.Add("class:" + e.Key);
	}

	[Fact]
	public void A_Control_OnKeyDown_override_runs_before_the_KeyDown_event()
	{
		Run(() =>
		{
			var probe = new KeyProbe();
			probe.KeyDown += (s, e) => probe.Log.Add("event:" + e.Key);
			probe.Peer.RaiseKeyDownForTest(WpfInput.Key.Q);
			Assert.Equal(new[] { "class:Q", "event:Q" }, probe.Log);
		});
	}

	[Fact]
	public void Focus_takes_the_requested_FocusState_and_raises_GotFocus_and_LostFocus()
	{
		Run(() =>
		{
			var first = new Button();
			var second = new Button();
			var log = new List<string>();
			first.GotFocus += (s, e) => log.Add("first:got");
			first.LostFocus += (s, e) => log.Add("first:lost");
			second.GotFocus += (s, e) => log.Add("second:got");
			Assert.Equal(FocusState.Unfocused, first.FocusState);

			Assert.True(first.Focus(FocusState.Programmatic));
			Assert.Equal(FocusState.Programmatic, first.FocusState);
			Assert.Same(first, FocusManager.GetFocusedElement());

			Assert.True(second.Focus(FocusState.Keyboard));
			Assert.Equal(FocusState.Unfocused, first.FocusState);
			Assert.Equal(FocusState.Keyboard, second.FocusState);
			Assert.Equal(new[] { "first:got", "first:lost", "second:got" }, log);
			second.Peer.SetFocusedInternal(false);
		});
	}

	[Fact]
	public void Focus_fails_for_a_disabled_collapsed_or_Unfocused_request()
	{
		Run(() =>
		{
			var disabled = new Button { IsEnabled = false };
			var collapsed = new Button { Visibility = Visibility.Collapsed };
			var ok = new Button();
			Assert.False(disabled.Focus(FocusState.Programmatic));
			Assert.False(collapsed.Focus(FocusState.Programmatic));
			Assert.False(ok.Focus(FocusState.Unfocused));
			Assert.False(new StackPanel().Focus(FocusState.Programmatic));
			Assert.Equal(FocusState.Unfocused, disabled.FocusState);
			Assert.Equal(FocusState.Unfocused, ok.FocusState);
		});
	}

	[Fact]
	public void IsTabStop_and_TabIndex_reach_the_peer()
	{
		Run(() =>
		{
			var button = new Button();
			Assert.True(button.IsTabStop);
			button.IsTabStop = false;
			button.TabIndex = 3;
			Assert.False(button.Peer.IsTabStop);
			Assert.Equal(3, button.Peer.TabIndex);
		});
	}

	[Fact]
	public void FocusManager_finds_focusable_elements_and_moves_focus_in_tree_order()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = new Button();
			var skipped = new Button { IsTabStop = false };
			var b = new Button();
			var c = new Button();
			foreach (var e in new[] { a, skipped, b, c })
				panel.Children.Add(e);
			Assert.Same(a, FocusManager.FindFirstFocusableElement(panel));
			Assert.Same(c, FocusManager.FindLastFocusableElement(panel));

			Assert.True(a.Focus(FocusState.Programmatic));
			Assert.Same(b, FocusManager.FindNextFocusableElement(FocusNavigationDirection.Next));
			Assert.True(FocusManager.TryMoveFocus(FocusNavigationDirection.Next));
			Assert.Same(b, FocusManager.GetFocusedElement());
			Assert.Equal(FocusState.Keyboard, b.FocusState);
			Assert.True(FocusManager.TryMoveFocus(FocusNavigationDirection.Previous));
			Assert.Same(a, FocusManager.GetFocusedElement());
			// The ring wraps.
			Assert.True(FocusManager.TryMoveFocus(FocusNavigationDirection.Previous));
			Assert.Same(c, FocusManager.GetFocusedElement());
			// Spatial navigation is not available.
			Assert.False(FocusManager.TryMoveFocus(FocusNavigationDirection.Down));
			c.Peer.SetFocusedInternal(false);
		});
	}

	static (Window Window, StackPanel Panel, Button Target, Button Other) AcceleratorWindow()
	{
		var window = new Window { NoActivate = true };
		var panel = new StackPanel();
		var target = new Button();
		var other = new Button();
		panel.Children.Add(target);
		panel.Children.Add(other);
		window.Content = panel;
		return (window, panel, target, other);
	}

	[Fact]
	public void A_keyboard_accelerator_clicks_a_Button_from_anywhere_in_the_window()
	{
		Run(() =>
		{
			var (window, panel, target, other) = AcceleratorWindow();
			int clicks = 0;
			target.Click += (s, e) => clicks++;
			target.KeyboardAccelerators.Add(
				new KeyboardAccelerator { Key = VirtualKey.S, Modifiers = VirtualKeyModifiers.Control });

			other.Peer.RaiseKeyDownForTest(WpfInput.Key.S, WpfInput.ModifierKeys.Control);
			Assert.Equal(1, clicks);

			other.Peer.RaiseKeyDownForTest(WpfInput.Key.S);
			other.Peer.RaiseKeyDownForTest(WpfInput.Key.S, WpfInput.ModifierKeys.Control | WpfInput.ModifierKeys.Shift);
			other.Peer.RaiseKeyDownForTest(WpfInput.Key.T, WpfInput.ModifierKeys.Control);
			Assert.Equal(1, clicks);
		});
	}

	[Fact]
	public void A_disabled_element_has_no_accelerators_and_does_not_block_an_enabled_one()
	{
		Run(() =>
		{
			var (window, panel, target, other) = AcceleratorWindow();
			int disabledClicks = 0, enabledClicks = 0, disabledInvoked = 0;
			target.IsEnabled = false;
			target.Click += (s, e) => disabledClicks++;
			var first = new KeyboardAccelerator { Key = VirtualKey.F6 };
			first.Invoked += (s, e) => disabledInvoked++;
			target.KeyboardAccelerators.Add(first);
			other.Click += (s, e) => enabledClicks++;
			other.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F6 });

			other.Peer.RaiseKeyDownForTest(WpfInput.Key.F6);
			Assert.Equal(0, disabledInvoked);
			Assert.Equal(0, disabledClicks);
			Assert.Equal(1, enabledClicks);
		});
	}

	[Fact]
	public void The_Invoked_handler_runs_and_Handled_suppresses_the_default_action()
	{
		Run(() =>
		{
			var (window, panel, target, other) = AcceleratorWindow();
			int clicks = 0, invoked = 0;
			target.Click += (s, e) => clicks++;
			var accelerator = new KeyboardAccelerator { Key = VirtualKey.F2 };
			accelerator.Invoked += (s, e) =>
			{
				invoked++;
				Assert.Same(target, e.Element);
				Assert.Same(accelerator, e.KeyboardAccelerator);
				e.Handled = true;
			};
			target.KeyboardAccelerators.Add(accelerator);
			other.Peer.RaiseKeyDownForTest(WpfInput.Key.F2);
			Assert.Equal(1, invoked);
			Assert.Equal(0, clicks);

			accelerator.IsEnabled = false;
			other.Peer.RaiseKeyDownForTest(WpfInput.Key.F2);
			Assert.Equal(1, invoked);
		});
	}

	[Fact]
	public void A_key_handled_by_an_element_does_not_reach_the_accelerators()
	{
		Run(() =>
		{
			var (window, panel, target, other) = AcceleratorWindow();
			int clicks = 0;
			target.Click += (s, e) => clicks++;
			target.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F3 });
			other.KeyDown += (s, e) => e.Handled = true;
			other.Peer.RaiseKeyDownForTest(WpfInput.Key.F3);
			Assert.Equal(0, clicks);
		});
	}

	[Fact]
	public void ScopeOwner_limits_an_accelerator_to_keys_pressed_inside_it()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var root = new StackPanel();
			var scope = new StackPanel();
			var inside = new Button();
			var outside = new Button();
			var target = new Button();
			scope.Children.Add(inside);
			root.Children.Add(scope);
			root.Children.Add(outside);
			root.Children.Add(target);
			window.Content = root;
			int clicks = 0;
			target.Click += (s, e) => clicks++;
			target.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F4, ScopeOwner = scope });
			outside.Peer.RaiseKeyDownForTest(WpfInput.Key.F4);
			Assert.Equal(0, clicks);
			inside.Peer.RaiseKeyDownForTest(WpfInput.Key.F4);
			Assert.Equal(1, clicks);
		});
	}
}
