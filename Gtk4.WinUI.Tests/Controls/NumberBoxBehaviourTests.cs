using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Windows.Globalization.NumberFormatting;
using Xunit;
using static Gtk4.WinUI.Tests.Behaviour;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>NumberBox beyond NumberBoxTests: defaults, binding, commit paths, theme, disabled, peer and layout.</summary>
public class NumberBoxBehaviourTests : GtkTestBase
{
	static NumberBox English() =>
		new NumberBox { NumberFormatter = new DecimalFormatter(new[] { "en-US" }, "US") };

	static AutomationPeer PeerOf(NumberBox box) => FrameworkElementAutomationPeer.CreatePeerForElement(box);

	[Fact]
	public void The_defaults_follow_WinUI()
	{
		Run(() =>
		{
			var box = new NumberBox();
			Assert.True(double.IsNaN(box.Value));
			Assert.Equal(double.MinValue, box.Minimum);
			Assert.Equal(double.MaxValue, box.Maximum);
			Assert.Equal(1, box.SmallChange);
			Assert.Equal(10, box.LargeChange);
			Assert.Equal(string.Empty, box.Text);
			Assert.Equal(string.Empty, box.PlaceholderText);
			Assert.False(box.AcceptsExpression);
			Assert.False(box.IsWrapEnabled);
			Assert.Equal(NumberBoxSpinButtonPlacementMode.Hidden, box.SpinButtonPlacementMode);
			Assert.Equal(NumberBoxValidationMode.InvalidInputOverwritten, box.ValidationMode);
			Assert.Null(box.Header);
			Assert.Null(box.Description);
			Assert.NotNull(box.NumberFormatter);
			Assert.False(typeof(NumberBox).IsSealed);
		});
	}

	[Fact]
	public void Value_binds_two_way_through_typed_text()
	{
		Run(() =>
		{
			var model = new Model { Level = 4 };
			var box = English();
			box.SetBinding(NumberBox.ValueProperty, TwoWay(model, "Level"));
			Assert.Equal("4", box.Text);
			box.InputBox!.Text = "9.5";
			box.Commit();
			Assert.Equal(9.5, model.Level);
			model.Level = 12;
			Assert.Equal("12", box.InputBox!.Text);
		});
	}

	[Fact]
	public void Clearing_the_text_makes_Value_NaN_and_raises_ValueChanged()
	{
		Run(() =>
		{
			var box = English();
			box.Value = 5;
			var seen = new List<(double Old, double New)>();
			box.ValueChanged += (s, e) => seen.Add((e.OldValue, e.NewValue));
			box.InputBox!.Text = string.Empty;
			box.Commit();
			Assert.True(double.IsNaN(box.Value));
			Assert.Single(seen);
			Assert.Equal(5, seen[0].Old);
			Assert.True(double.IsNaN(seen[0].New));
		});
	}

	[Fact]
	public void ValueChanged_sender_is_the_box()
	{
		Run(() =>
		{
			var box = English();
			object? sender = null;
			box.ValueChanged += (s, e) => sender = s;
			box.Value = 3;
			Assert.Same(box, sender);
		});
	}

	[Fact]
	public void Setting_the_same_Value_raises_nothing()
	{
		Run(() =>
		{
			var box = English();
			box.Value = 3;
			var count = 0;
			box.ValueChanged += (s, e) => count++;
			box.Value = 3;
			Assert.Equal(0, count);
		});
	}

	[Fact]
	public void NaN_is_not_clamped_by_the_range()
	{
		Run(() =>
		{
			var box = English();
			box.Minimum = 1;
			box.Maximum = 5;
			Assert.True(double.IsNaN(box.Value));
			box.Value = 3;
			box.Value = double.NaN;
			Assert.True(double.IsNaN(box.Value));
			Assert.Equal(string.Empty, box.Text);
		});
	}

	[Fact]
	public void Grouped_text_parses_with_the_formatter_culture()
	{
		Run(() =>
		{
			var box = English();
			box.InputBox!.Text = "1,234.5";
			box.Commit();
			Assert.Equal(1234.5, box.Value);
		});
	}

	[Fact]
	public void The_Enter_key_commits_the_typed_text()
	{
		Run(() =>
		{
			var box = English();
			box.InputBox!.Text = "42";
			box.Peer.RaiseKeyDownForTest(WpfInput.Key.Enter);
			Assert.Equal(42.0, box.Value);
		});
	}

	[Fact]
	public void The_Escape_key_restores_the_text_of_the_current_value()
	{
		Run(() =>
		{
			var box = English();
			box.Value = 7;
			box.InputBox!.Text = "99";
			box.Peer.RaiseKeyDownForTest(WpfInput.Key.Escape);
			Assert.Equal("7", box.InputBox!.Text);
			Assert.Equal(7.0, box.Value);
		});
	}

	[Fact]
	public void Losing_focus_commits_the_typed_text()
	{
		Run(() =>
		{
			var box = English();
			var other = new TextBox();
			Host(box, other);
			Assert.True(box.InputBox!.Focus(FocusState.Programmatic));
			box.InputBox!.Text = "31";
			Assert.True(double.IsNaN(box.Value));
			Assert.True(other.Focus(FocusState.Programmatic));
			Assert.Equal(31.0, box.Value);
			other.Peer.SetFocusedInternal(false);
		});
	}

	[Fact]
	public void A_disabled_box_ignores_the_keys()
	{
		Run(() =>
		{
			var box = English();
			using var harness = new LayoutHarness(Host(box), 300, 100);
			box.Value = 5;
			box.IsEnabled = false;
			box.Peer.RaiseKeyDownForTest(WpfInput.Key.Up);
			Assert.Equal(5.0, box.Value);
			Assert.False(box.InputBox!.IsEnabled);
		});
	}

	[Fact]
	public void A_disabled_parent_disables_the_input_box_and_the_states()
	{
		Run(() =>
		{
			var box = English();
			var parent = new ContentControl { Content = box };
			Host(parent);
			parent.IsEnabled = false;
			Assert.False(box.IsEnabled);
			Assert.Equal("Disabled", VisualStateManager.GetVisualStateGroups(box.TemplateRoot!)
				.First(g => g.Name == "CommonStates").CurrentState?.Name);
		});
	}

	[Fact]
	public void The_input_box_text_colour_follows_a_theme_switch()
	{
		Run(() =>
		{
			var box = English();
			var host = Host(ElementTheme.Light, box);
			using var harness = new LayoutHarness(host, 300, 100);
			var input = (System.Windows.Controls.Control)box.InputBox!.Peer;
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Light), PeerColor(input.Foreground));
			host.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Dark), PeerColor(input.Foreground));
		});
	}

	[Fact]
	public void The_peer_is_a_spinner_with_the_RangeValue_pattern()
	{
		Run(() =>
		{
			var box = English();
			box.Minimum = 0;
			box.Maximum = 50;
			box.SmallChange = 2;
			box.LargeChange = 5;
			box.Value = 20;
			Host(box);
			var peer = PeerOf(box);
			Assert.IsType<NumberBoxAutomationPeer>(peer);
			Assert.Equal(AutomationControlType.Spinner, peer.GetAutomationControlType());
			Assert.Equal("NumberBox", peer.GetClassName());
			var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer.GetPattern(PatternInterface.RangeValue));
			Assert.Equal((0.0, 50.0, 20.0, 2.0, 5.0), (range.Minimum, range.Maximum, range.Value, range.SmallChange, range.LargeChange));
			Assert.False(range.IsReadOnly);
			Assert.Null(peer.GetPattern(PatternInterface.Toggle));
		});
	}

	[Fact]
	public void SetValue_on_the_peer_pattern_moves_the_box_and_is_clamped()
	{
		Run(() =>
		{
			var box = English();
			box.Minimum = 0;
			box.Maximum = 10;
			Host(box);
			var range = (IRangeValueProvider)PeerOf(box).GetPattern(PatternInterface.RangeValue)!;
			range.SetValue(4);
			Assert.Equal(4.0, box.Value);
			Assert.Equal("4", box.InputBox!.Text);
			range.SetValue(50);
			Assert.Equal(10.0, box.Value);
		});
	}

	[Fact]
	public void SetValue_on_a_disabled_box_throws()
	{
		Run(() =>
		{
			var box = English();
			box.IsEnabled = false;
			Host(box);
			var range = (IRangeValueProvider)PeerOf(box).GetPattern(PatternInterface.RangeValue)!;
			Assert.Throws<System.Windows.Automation.ElementNotEnabledException>(() => range.SetValue(1));
		});
	}

	[Fact]
	public void The_peer_name_comes_from_AutomationProperties_then_the_Header()
	{
		Run(() =>
		{
			var box = English();
			box.Header = "Quantity";
			Host(box);
			Assert.Equal("Quantity", PeerOf(box).GetName());
			AutomationProperties.SetName(box, "Count");
			Assert.Equal("Count", PeerOf(box).GetName());
		});
	}

	[Fact]
	public void A_stretched_box_fills_the_width_and_inline_spin_buttons_sit_at_the_right_edge()
	{
		Run(() =>
		{
			var plain = English();
			plain.HorizontalAlignment = HorizontalAlignment.Stretch;
			var spun = English();
			spun.HorizontalAlignment = HorizontalAlignment.Stretch;
			spun.SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline;
			var panel = new StackPanel { Spacing = 4 };
			panel.Children.Add(plain);
			panel.Children.Add(spun);
			using var harness = new LayoutHarness(panel, 320, 200);
			var a = harness.Allocation(plain);
			var b = harness.Allocation(spun);
			Assert.True(a.Width >= 319 && b.Width >= 319, a + " " + b);
			var up = harness.Allocation((RepeatButton)FrameworkElement.FindNameIn(spun.TemplateRoot!, "UpSpinButton")!);
			Assert.True(up.Width > 10 && up.X > b.Width / 2, up.ToString());
		});
	}

	[Fact]
	public void Description_and_Header_make_the_box_taller()
	{
		Run(() =>
		{
			var plain = English();
			var full = English();
			full.Header = "Header";
			full.Description = "Description";
			var panel = new StackPanel { Spacing = 4 };
			panel.Children.Add(plain);
			panel.Children.Add(full);
			using var harness = new LayoutHarness(panel, 320, 300);
			Assert.True(harness.Allocation(full).Height > harness.Allocation(plain).Height + 10);
		});
	}
}
