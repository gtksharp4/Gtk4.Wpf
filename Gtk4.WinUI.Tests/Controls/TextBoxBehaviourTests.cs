using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Xunit;
using static Gtk4.WinUI.Tests.Behaviour;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>TextBox: defaults, text and its events, selection, binding, theme, disabled, peer and layout.</summary>
public class TextBoxBehaviourTests : GtkTestBase
{
	static WpfC.TextBox Native(TextBox box) => (WpfC.TextBox)box.Peer;

	static AutomationPeer PeerOf(TextBox box) => FrameworkElementAutomationPeer.CreatePeerForElement(box);

	[Fact]
	public void The_defaults_follow_WinUI()
	{
		Run(() =>
		{
			var box = new TextBox();
			Assert.Equal(string.Empty, box.Text);
			Assert.Equal(string.Empty, box.PlaceholderText);
			Assert.False(box.AcceptsReturn);
			Assert.Equal(TextWrapping.NoWrap, box.TextWrapping);
			Assert.Equal(TextAlignment.Left, box.TextAlignment);
			Assert.False(box.IsReadOnly);
			Assert.Equal(0, box.MaxLength);
			Assert.Null(box.Header);
			Assert.Equal(0, box.SelectionStart);
			Assert.Equal(0, box.SelectionLength);
			Assert.Equal(string.Empty, box.SelectedText);
			Assert.Equal(HorizontalAlignment.Left, box.HorizontalContentAlignment);
			Assert.True(box.IsEnabled);
			Assert.True(box.IsTabStop);
		});
	}

	[Fact]
	public void Text_set_in_code_reaches_the_native_entry_and_back()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "abc" };
			Assert.Equal("abc", Native(box).Text);
			Native(box).Text = "typed";
			Assert.Equal("typed", box.Text);
		});
	}

	[Fact]
	public void Setting_the_same_text_raises_no_events()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "x" };
			var count = 0;
			box.TextChanged += (s, e) => count++;
			box.TextChanging += (s, e) => count++;
			box.Text = "x";
			Assert.Equal(0, count);
		});
	}

	[Fact]
	public void Each_user_edit_raises_the_three_events_in_order_with_the_new_text()
	{
		Run(() =>
		{
			var box = new TextBox();
			var log = new List<string>();
			box.BeforeTextChanging += (s, e) => log.Add("before:" + e.NewText);
			box.TextChanging += (s, e) => log.Add("changing:" + s.Text);
			box.TextChanged += (s, e) => log.Add("changed:" + ((TextBox)s).Text);
			Native(box).Text = "a";
			Native(box).Text = "ab";
			Assert.Equal(
				new[] { "before:a", "changing:a", "changed:a", "before:ab", "changing:ab", "changed:ab" }, log);
		});
	}

	[Fact]
	public void A_programmatic_change_skips_BeforeTextChanging_and_reports_IsContentChanging_false()
	{
		Run(() =>
		{
			var box = new TextBox();
			var changing = new List<bool>();
			var before = 0;
			box.BeforeTextChanging += (s, e) => before++;
			box.TextChanging += (s, e) => changing.Add(e.IsContentChanging);
			box.Text = "code";
			Assert.Equal(0, before);
			Assert.Equal(new[] { false }, changing);
		});
	}

	[Fact]
	public void TextChanged_sender_is_the_box()
	{
		Run(() =>
		{
			var box = new TextBox();
			object? sender = null;
			box.TextChanged += (s, e) => sender = s;
			box.Text = "x";
			Assert.Same(box, sender);
		});
	}

	[Fact]
	public void A_cancelled_edit_raises_no_TextChanged_and_keeps_the_text()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "keep" };
			box.BeforeTextChanging += (s, e) => e.Cancel = true;
			var changed = 0;
			box.TextChanged += (s, e) => changed++;
			Native(box).Text = "other";
			Assert.Equal("keep", box.Text);
			Assert.Equal("keep", Native(box).Text);
			Assert.Equal(0, changed);
		});
	}

	[Fact]
	public void BeforeTextChanging_may_rewrite_nothing_but_filter_digits()
	{
		Run(() =>
		{
			var box = new TextBox();
			box.BeforeTextChanging += (s, e) => e.Cancel = e.NewText.Any(c => !char.IsDigit(c));
			Native(box).Text = "12";
			Native(box).Text = "12a";
			Native(box).Text = "123";
			Assert.Equal("123", box.Text);
		});
	}

	[Fact]
	public void Null_Text_becomes_the_empty_string()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "x" };
			box.Text = null!;
			Assert.Equal(string.Empty, box.Text);
			Assert.Equal(string.Empty, Native(box).Text);
		});
	}

	[Fact]
	public void MaxLength_reaches_the_native_entry_and_zero_is_unlimited()
	{
		Run(() =>
		{
			var box = new TextBox { MaxLength = 4 };
			Assert.Equal(4, Native(box).MaxLength);
			box.MaxLength = 0;
			Assert.Equal(0, Native(box).MaxLength);
		});
	}

	[Fact]
	public void IsReadOnly_reaches_the_native_entry_and_text_set_in_code_still_works()
	{
		Run(() =>
		{
			var box = new TextBox { IsReadOnly = true };
			Assert.True(Native(box).IsReadOnly);
			box.Text = "set by code";
			Assert.Equal("set by code", Native(box).Text);
		});
	}

	[Fact]
	public void A_multi_line_box_keeps_its_line_breaks_and_honours_an_explicit_Height()
	{
		Run(() =>
		{
			var box = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 120 };
			box.Text = "one\ntwo\nthree";
			var panel = new StackPanel();
			panel.Children.Add(box);
			using var harness = new LayoutHarness(panel, 300, 300);
			Assert.IsAssignableFrom<Gtk.ScrolledWindow>(box.Peer.Widget);
			Assert.Equal(120, harness.Allocation(box).Height, 1);
			Assert.Equal("one\ntwo\nthree", box.Text);
			Native(box).Text = "a\nb";
			Assert.Equal("a\nb", box.Text);
		});
	}

	[Fact]
	public void A_single_line_box_is_a_GTK_entry()
	{
		Run(() =>
		{
			var box = new TextBox();
			using var harness = new LayoutHarness(Host(box), 300, 100);
			Assert.IsAssignableFrom<Gtk.Entry>(box.Peer.Widget);
		});
	}

	[Fact]
	public void Select_clamps_to_the_text_and_SelectedText_replaces_the_selection()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "hello world" };
			box.Select(0, 5);
			Assert.Equal("hello", box.SelectedText);
			box.SelectedText = "HOWDY";
			Assert.Equal("HOWDY world", box.Text);
			box.Select(6, 100);
			Assert.Equal("world", box.SelectedText);
		});
	}

	[Fact]
	public void SelectionStart_and_SelectionLength_are_settable()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "abcdef" };
			box.SelectionStart = 2;
			box.SelectionLength = 3;
			Assert.Equal("cde", box.SelectedText);
		});
	}

	[Fact]
	public void SelectionChanged_fires_when_the_selection_moves()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "abcdef" };
			var count = 0;
			box.SelectionChanged += (s, e) => count++;
			box.Select(1, 2);
			box.Select(2, 2);
			Assert.True(count >= 2, count.ToString());
		});
	}

	[Fact]
	public void Text_binds_two_way_and_pushes_on_commit()
	{
		Run(() =>
		{
			var model = new Model { Text = "start" };
			var box = new TextBox();
			box.SetBinding(TextBox.TextProperty, TwoWay(model, "Text", UpdateSourceTrigger.PropertyChanged));
			Assert.Equal("start", box.Text);
			Native(box).Text = "typed";
			Assert.Equal("typed", model.Text);
			model.Text = "from model";
			Assert.Equal("from model", Native(box).Text);
		});
	}

	[Fact]
	public void A_binding_with_Explicit_trigger_waits_for_UpdateSource()
	{
		Run(() =>
		{
			var model = new Model { Text = "start" };
			var box = new TextBox();
			var binding = TwoWay(model, "Text", UpdateSourceTrigger.Explicit);
			box.SetBinding(TextBox.TextProperty, binding);
			Native(box).Text = "typed";
			Assert.Equal("start", model.Text);
			box.GetBindingExpression(TextBox.TextProperty)!.UpdateSource();
			Assert.Equal("typed", model.Text);
		});
	}

	[Fact]
	public void A_disabled_box_disables_the_native_entry()
	{
		Run(() =>
		{
			var box = new TextBox { IsEnabled = false };
			Assert.False(Native(box).IsEnabled);
			box.IsEnabled = true;
			Assert.True(Native(box).IsEnabled);
		});
	}

	[Fact]
	public void The_foreground_takes_the_theme_colour_in_Light_and_Dark_and_after_a_switch()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "t" };
			var host = Host(ElementTheme.Light, box);
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Light), PeerColor(Native(box).Foreground));
			host.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Dark), PeerColor(Native(box).Foreground));
		});
	}

	[Fact]
	public void A_local_Foreground_wins_over_the_theme()
	{
		Run(() =>
		{
			var red = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 200, 0, 0));
			var box = new TextBox { Foreground = red };
			Host(ElementTheme.Dark, box);
			Assert.Same(red, box.Foreground);
		});
	}

	[Fact]
	public void The_peer_is_an_edit_with_the_Value_pattern_that_reads_and_writes_the_text()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "abc" };
			Host(box);
			var peer = PeerOf(box);
			Assert.IsType<TextBoxAutomationPeer>(peer);
			Assert.Equal(AutomationControlType.Edit, peer.GetAutomationControlType());
			Assert.Equal("TextBox", peer.GetClassName());
			var value = Assert.IsAssignableFrom<IValueProvider>(peer.GetPattern(PatternInterface.Value));
			Assert.Equal("abc", value.Value);
			Assert.False(value.IsReadOnly);
			value.SetValue("xyz");
			Assert.Equal("xyz", box.Text);
			box.IsReadOnly = true;
			Assert.True(value.IsReadOnly);
		});
	}

	[Fact]
	public void The_peer_name_comes_from_AutomationProperties_then_the_Header()
	{
		Run(() =>
		{
			var box = new TextBox { Header = "Name" };
			Host(box);
			Assert.Equal("Name", PeerOf(box).GetName());
			AutomationProperties.SetName(box, "Explicit");
			Assert.Equal("Explicit", PeerOf(box).GetName());
		});
	}

	[Fact]
	public void A_disabled_box_reports_a_disabled_peer()
	{
		Run(() =>
		{
			var box = new TextBox { IsEnabled = false };
			Host(box);
			Assert.False(PeerOf(box).IsEnabled());
			Assert.True(PeerOf(box).IsKeyboardFocusable() || !box.IsEnabled);
		});
	}

	[Fact]
	public void A_box_gets_a_real_GTK_size_and_grows_with_its_slot()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "text", HorizontalAlignment = HorizontalAlignment.Stretch };
			var panel = new StackPanel();
			panel.Children.Add(box);
			using var harness = new LayoutHarness(panel, 320, 100);
			var rect = harness.Allocation(box);
			Assert.True(rect.Width >= 319, rect.ToString());
			Assert.True(rect.Height >= 24 && rect.Height <= 60, rect.ToString());
		});
	}

	[Fact]
	public void PlaceholderText_reaches_the_native_entry_and_follows_changes()
	{
		Run(() =>
		{
			var box = new TextBox { PlaceholderText = "Type here" };
			using var harness = new LayoutHarness(Host(box), 200, 60);
			var entry = (Gtk.Entry)box.Peer.Widget;
			Assert.Equal("Type here", entry.PlaceholderText);
			box.PlaceholderText = null!;
			Assert.Equal(string.Empty, box.PlaceholderText);
		});
	}
}
