using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Xunit;
using static Gtk4.WinUI.Tests.Behaviour;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>PasswordBox: defaults, password and its events, reveal, binding, theme, disabled, peer and layout.</summary>
public class PasswordBoxBehaviourTests : GtkTestBase
{
	static WpfC.PasswordBox Native(PasswordBox box) => (WpfC.PasswordBox)box.Peer;

	static AutomationPeer PeerOf(PasswordBox box) => FrameworkElementAutomationPeer.CreatePeerForElement(box);

	[Fact]
	public void The_defaults_follow_WinUI()
	{
		Run(() =>
		{
			var box = new PasswordBox();
			Assert.Equal(string.Empty, box.Password);
			Assert.Equal("\u25CF", box.PasswordChar);
			Assert.Equal(PasswordRevealMode.Peek, box.PasswordRevealMode);
			Assert.True(box.IsPasswordRevealButtonEnabled);
			Assert.Equal(0, box.MaxLength);
			Assert.Equal(string.Empty, box.PlaceholderText);
			Assert.Null(box.Header);
			Assert.Equal(HorizontalAlignment.Left, box.HorizontalContentAlignment);
			Assert.True(typeof(PasswordBox).IsSealed);
		});
	}

	[Fact]
	public void Password_set_in_code_reaches_the_native_entry_and_back()
	{
		Run(() =>
		{
			var box = new PasswordBox { Password = "abc" };
			Assert.Equal("abc", Native(box).Password);
			Native(box).Password = "typed";
			Assert.Equal("typed", box.Password);
		});
	}

	[Fact]
	public void Null_Password_becomes_the_empty_string()
	{
		Run(() =>
		{
			var box = new PasswordBox { Password = "x" };
			box.Password = null!;
			Assert.Equal(string.Empty, box.Password);
		});
	}

	[Fact]
	public void A_user_edit_raises_PasswordChanging_before_PasswordChanged()
	{
		Run(() =>
		{
			var box = new PasswordBox();
			var log = new List<string>();
			box.PasswordChanging += (s, e) => log.Add("changing:" + e.IsContentChanging + ":" + s.Password);
			box.PasswordChanged += (s, e) => log.Add("changed:" + ((PasswordBox)s).Password);
			Native(box).Password = "ab";
			Assert.Equal(new[] { "changing:True:ab", "changed:ab" }, log);
		});
	}

	[Fact]
	public void A_change_in_code_reports_IsContentChanging_false()
	{
		Run(() =>
		{
			var box = new PasswordBox();
			var flags = new List<bool>();
			box.PasswordChanging += (s, e) => flags.Add(e.IsContentChanging);
			box.Password = "code";
			Assert.Equal(new[] { false }, flags);
		});
	}

	[Fact]
	public void Setting_the_same_password_raises_nothing()
	{
		Run(() =>
		{
			var box = new PasswordBox { Password = "x" };
			var count = 0;
			box.PasswordChanged += (s, e) => count++;
			box.Password = "x";
			Assert.Equal(0, count);
		});
	}

	[Fact]
	public void PasswordChanged_sender_is_the_box()
	{
		Run(() =>
		{
			var box = new PasswordBox();
			object? sender = null;
			box.PasswordChanged += (s, e) => sender = s;
			box.Password = "x";
			Assert.Same(box, sender);
		});
	}

	[Fact]
	public void MaxLength_reaches_the_native_entry()
	{
		Run(() =>
		{
			var box = new PasswordBox { MaxLength = 6 };
			Assert.Equal(6, Native(box).MaxLength);
		});
	}

	[Fact]
	public void The_real_entry_is_a_GTK_password_entry_with_a_peek_icon_by_default()
	{
		Run(() =>
		{
			var box = new PasswordBox();
			using var harness = new LayoutHarness(Host(box), 260, 60);
			var entry = Assert.IsType<Gtk.PasswordEntry>(box.Peer.Widget);
			Assert.True(entry.ShowPeekIcon);
		});
	}

	[Fact]
	public void The_reveal_button_follows_mode_and_enabled_flag_in_every_combination()
	{
		Run(() =>
		{
			var box = new PasswordBox();
			using var harness = new LayoutHarness(Host(box), 260, 60);
			var entry = (Gtk.PasswordEntry)box.Peer.Widget;
			foreach (var mode in new[] { PasswordRevealMode.Peek, PasswordRevealMode.Hidden, PasswordRevealMode.Visible })
				foreach (var enabled in new[] { true, false })
				{
					box.PasswordRevealMode = mode;
					box.IsPasswordRevealButtonEnabled = enabled;
					Assert.Equal(enabled && mode == PasswordRevealMode.Peek, entry.ShowPeekIcon);
				}
		});
	}

	[Fact]
	public void Password_binds_two_way_on_LostFocus_and_one_way_from_the_source()
	{
		Run(() =>
		{
			var model = new Model { Password = "p1" };
			var box = new PasswordBox();
			var other = new TextBox();
			box.SetBinding(PasswordBox.PasswordProperty, TwoWay(model, "Password"));
			Assert.Equal("p1", box.Password);
			model.Password = "p2";
			Assert.Equal("p2", Native(box).Password);
			Assert.True(box.Focus(FocusState.Programmatic));
			Native(box).Password = "p3";
			Assert.Equal("p2", model.Password);
			Assert.True(other.Focus(FocusState.Programmatic));
			Assert.Equal("p3", model.Password);
			other.Peer.SetFocusedInternal(false);
		});
	}

	[Fact]
	public void A_PropertyChanged_trigger_pushes_every_edit()
	{
		Run(() =>
		{
			var model = new Model();
			var box = new PasswordBox();
			box.SetBinding(PasswordBox.PasswordProperty, TwoWay(model, "Password", UpdateSourceTrigger.PropertyChanged));
			Native(box).Password = "q";
			Assert.Equal("q", model.Password);
		});
	}

	[Fact]
	public void A_disabled_box_disables_the_native_entry()
	{
		Run(() =>
		{
			var box = new PasswordBox { IsEnabled = false };
			Assert.False(Native(box).IsEnabled);
			box.IsEnabled = true;
			Assert.True(Native(box).IsEnabled);
		});
	}

	[Fact]
	public void The_look_follows_the_theme_and_the_enabled_state()
	{
		Run(() =>
		{
			var box = new PasswordBox();
			var host = Host(ElementTheme.Light, box);
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Light), PeerColor(Native(box).Foreground));
			host.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Dark), PeerColor(Native(box).Foreground));
			box.IsEnabled = false;
			Assert.Equal(Resource("TextFillColorDisabledBrush", ElementTheme.Dark), PeerColor(Native(box).Foreground));
		});
	}

	[Fact]
	public void The_peer_is_a_PasswordBoxAutomationPeer_that_reports_an_edit_and_a_password()
	{
		Run(() =>
		{
			var box = new PasswordBox();
			Host(box);
			var peer = PeerOf(box);
			Assert.IsType<PasswordBoxAutomationPeer>(peer);
			Assert.Equal(AutomationControlType.Edit, peer.GetAutomationControlType());
			Assert.True(peer.IsPassword());
			Assert.Equal("PasswordBox", peer.GetClassName());
		});
	}

	[Fact]
	public void The_peer_never_offers_the_password_through_a_Value_pattern()
	{
		Run(() =>
		{
			var box = new PasswordBox { Password = "secret" };
			Host(box);
			Assert.Null(PeerOf(box).GetPattern(PatternInterface.Value));
		});
	}

	[Fact]
	public void The_peer_name_comes_from_AutomationProperties_then_the_Header()
	{
		Run(() =>
		{
			var box = new PasswordBox { Header = "Password" };
			Host(box);
			Assert.Equal("Password", PeerOf(box).GetName());
			AutomationProperties.SetName(box, "Secret");
			Assert.Equal("Secret", PeerOf(box).GetName());
		});
	}

	[Fact]
	public void A_disabled_box_has_a_disabled_peer()
	{
		Run(() =>
		{
			var box = new PasswordBox { IsEnabled = false };
			Host(box);
			Assert.False(PeerOf(box).IsEnabled());
		});
	}

	[Fact]
	public void The_box_gets_a_real_GTK_size_and_fills_a_stretched_slot()
	{
		Run(() =>
		{
			var box = new PasswordBox { HorizontalAlignment = HorizontalAlignment.Stretch };
			var panel = new StackPanel();
			panel.Children.Add(box);
			using var harness = new LayoutHarness(panel, 300, 100);
			var rect = harness.Allocation(box);
			Assert.True(rect.Width >= 299, rect.ToString());
			Assert.True(rect.Height >= 24 && rect.Height <= 60, rect.ToString());
		});
	}

	[Fact]
	public void The_password_is_kept_when_the_reveal_mode_changes()
	{
		Run(() =>
		{
			var box = new PasswordBox { Password = "keep" };
			box.PasswordRevealMode = PasswordRevealMode.Hidden;
			box.PasswordRevealMode = PasswordRevealMode.Peek;
			Assert.Equal("keep", box.Password);
			Assert.Equal("keep", Native(box).Password);
		});
	}

	[Fact]
	public void PlaceholderText_and_PasswordChar_are_stored()
	{
		Run(() =>
		{
			var box = new PasswordBox { PlaceholderText = "hint", PasswordChar = "*" };
			Assert.Equal("hint", box.PlaceholderText);
			Assert.Equal("*", box.PasswordChar);
			box.PlaceholderText = null!;
			Assert.Equal(string.Empty, box.PlaceholderText);
		});
	}
}
