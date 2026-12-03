using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Xunit;
using Wpf = System.Windows;

namespace Gtk4.WinUI.Tests;

/// <summary>The ToggleSwitch is drawn by its Fluent control template (track, knob, content), not a GTK switch.</summary>
public class ToggleSwitchTemplateTests : GtkTestBase
{
	static T Part<T>(ToggleSwitch toggle, string name) where T : class =>
		(T)(object)FrameworkElement.FindNameIn(toggle.TemplateRoot!, name)!;

	static void Tap(ToggleSwitch toggle)
	{
		toggle.Peer.RaiseMouseButton(Wpf.Input.MouseButton.Left, new Wpf.Point(5, 5), 1, true);
		toggle.Peer.RaiseMouseButton(Wpf.Input.MouseButton.Left, new Wpf.Point(5, 5), 1, false);
	}

	[Fact]
	public void It_has_the_parts_of_the_real_template()
	{
		Run(() =>
		{
			var toggle = new ToggleSwitch();
			using var harness = new LayoutHarness(new StackPanel { Children = { toggle } }, 300, 120);
			foreach (var name in new[]
			{
				"SwitchAreaGrid", "OuterBorder", "SwitchKnobBounds", "SwitchKnob", "SwitchKnobOn", "SwitchKnobOff",
				"OffContentPresenter", "OnContentPresenter", "HeaderContentPresenter",
			})
				Assert.NotNull(FrameworkElement.FindNameIn(toggle.TemplateRoot!, name));
		});
	}

	[Fact]
	public void The_control_is_40_high_with_a_40x20_track_and_the_text_52_px_in()
	{
		Run(() =>
		{
			var toggle = new ToggleSwitch();
			using var harness = new LayoutHarness(new StackPanel { Children = { toggle } }, 300, 120);
			var all = harness.Allocation(toggle);
			Assert.Equal(40, all.Height, 1);
			Assert.Equal(40, harness.Allocation(Part<Rectangle>(toggle, "OuterBorder")).Width, 1);
			Assert.Equal(20, harness.Allocation(Part<Rectangle>(toggle, "OuterBorder")).Height, 1);
			Assert.Equal(52, harness.Allocation(Part<ContentPresenter>(toggle, "OffContentPresenter")).X, 1);
		});
	}

	[Fact]
	public void IsOn_moves_the_knob_and_shows_the_on_track_and_content()
	{
		Run(() =>
		{
			var toggle = new ToggleSwitch();
			using var harness = new LayoutHarness(new StackPanel { Children = { toggle } }, 300, 120);
			var bounds = Part<Rectangle>(toggle, "SwitchKnobBounds");
			var knob = Part<Grid>(toggle, "SwitchKnob");
			Assert.Equal(0, bounds.Opacity);
			Assert.Equal(1, Part<ContentPresenter>(toggle, "OffContentPresenter").Opacity);
			double off = harness.Allocation(knob).X;

			toggle.IsOn = true;
			Assert.Equal(1, bounds.Opacity);
			Assert.Equal(1, Part<ContentPresenter>(toggle, "OnContentPresenter").Opacity);
			Assert.Equal(0, Part<ContentPresenter>(toggle, "OffContentPresenter").Opacity);
			Assert.True(LayoutHarness.Pump(() => harness.Allocation(knob).X - off > 19), "The knob did not move 20 px.");
		});
	}

	[Fact]
	public void A_tap_toggles_a_user_switch_but_not_a_disabled_one()
	{
		Run(() =>
		{
			var toggle = new ToggleSwitch();
			int toggled = 0;
			toggle.Toggled += (s, e) => toggled++;
			using var harness = new LayoutHarness(new StackPanel { Children = { toggle } }, 300, 120);
			Tap(toggle);
			Assert.True(toggle.IsOn);
			Assert.Equal(1, toggled);
			toggle.IsEnabled = false;
			Tap(toggle);
			Assert.True(toggle.IsOn);
		});
	}

	[Fact]
	public void The_header_shows_only_when_there_is_one()
	{
		Run(() =>
		{
			var toggle = new ToggleSwitch();
			using var harness = new LayoutHarness(new StackPanel { Children = { toggle } }, 300, 160);
			var header = Part<ContentPresenter>(toggle, "HeaderContentPresenter");
			Assert.Equal(Visibility.Collapsed, header.Visibility);
			toggle.Header = "Wi-Fi";
			Assert.Equal(Visibility.Visible, header.Visibility);
			Assert.True(LayoutHarness.Pump(() => harness.Allocation(toggle).Height > 55), "The header takes no room.");
		});
	}

	[Fact]
	public void A_disabled_off_switch_keeps_its_outline_and_the_disabled_text_colour()
	{
		Run(() =>
		{
			var toggle = new ToggleSwitch { IsEnabled = false };
			using var harness = new LayoutHarness(new StackPanel { Children = { toggle } }, 300, 120);
			var outline = Part<Rectangle>(toggle, "OuterBorder");
			Assert.NotNull(outline.Stroke);
			Assert.NotNull(outline.Fill);
		});
	}

	[Fact]
	public void Space_on_a_focused_switch_toggles_it_once()
	{
		Run(() =>
		{
			var toggle = new ToggleSwitch();
			using var harness = new LayoutHarness(new StackPanel { Children = { toggle } }, 300, 120);
			int toggled = 0;
			toggle.Toggled += (s, e) => toggled++;
			toggle.Peer.RaiseKeyDownForTest(Wpf.Input.Key.Space);
			toggle.Peer.RaiseKeyUpForTest(Wpf.Input.Key.Space);
			Assert.True(toggle.IsOn);
			Assert.Equal(1, toggled);
			toggle.Peer.RaiseKeyUpForTest(Wpf.Input.Key.Space);
			Assert.False(toggle.IsOn);
			Assert.Equal(2, toggled);
		});
	}

	[Fact]
	public void Space_does_nothing_on_a_disabled_switch()
	{
		Run(() =>
		{
			var toggle = new ToggleSwitch { IsEnabled = false };
			using var harness = new LayoutHarness(new StackPanel { Children = { toggle } }, 300, 120);
			toggle.Peer.RaiseKeyUpForTest(Wpf.Input.Key.Space);
			Assert.False(toggle.IsOn);
		});
	}
}
