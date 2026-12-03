using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Xunit;
using static Gtk4.WinUI.Tests.Behaviour;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>Slider: defaults, range and coercion, ValueChanged, snapping, orientation, binding, peer and layout.</summary>
public class SliderBehaviourTests : GtkTestBase
{
	static WpfC.Slider Native(Slider s) => (WpfC.Slider)s.Peer;

	static SliderAutomationPeer PeerOf(Slider s) =>
		(SliderAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(s);

	[Fact]
	public void The_defaults_follow_WinUI()
	{
		Run(() =>
		{
			var s = new Slider();
			Assert.Equal(0, s.Minimum);
			Assert.Equal(100, s.Maximum);
			Assert.Equal(0, s.Value);
			Assert.Equal(1, s.StepFrequency);
			Assert.Equal(0, s.TickFrequency);
			Assert.Equal(TickPlacement.Inline, s.TickPlacement);
			Assert.Equal(SliderSnapsTo.StepValues, s.SnapsTo);
			Assert.Equal(Orientation.Horizontal, s.Orientation);
			Assert.False(s.IsDirectionReversed);
			Assert.True(s.IsThumbToolTipEnabled);
			Assert.Null(s.Header);
			Assert.False(typeof(Slider).IsSealed);
		});
	}

	[Fact]
	public void Value_is_coerced_into_the_range()
	{
		Run(() =>
		{
			var s = new Slider { Minimum = 10, Maximum = 20 };
			s.Value = 5;
			Assert.Equal(10, s.Value);
			s.Value = 50;
			Assert.Equal(20, s.Value);
			s.Value = 15.5;
			Assert.Equal(15.5, s.Value);
		});
	}

	[Fact]
	public void Raising_Minimum_above_Value_moves_Value_up()
	{
		Run(() =>
		{
			var s = new Slider { Value = 5 };
			s.Minimum = 20;
			Assert.Equal(20, s.Value);
		});
	}

	[Fact]
	public void Lowering_Maximum_below_Value_moves_Value_down_and_raises_ValueChanged()
	{
		Run(() =>
		{
			var s = new Slider { Value = 80 };
			var seen = new List<(double, double)>();
			s.ValueChanged += (sender, e) => seen.Add((e.OldValue, e.NewValue));
			s.Maximum = 50;
			Assert.Equal(50, s.Value);
			Assert.Equal(new[] { (80.0, 50.0) }, seen);
		});
	}

	[Fact]
	public void ValueChanged_reports_old_new_and_the_slider_as_sender()
	{
		Run(() =>
		{
			var s = new Slider();
			object? sender = null;
			var seen = new List<(double, double)>();
			s.ValueChanged += (x, e) =>
			{
				sender = x;
				seen.Add((e.OldValue, e.NewValue));
			};
			s.Value = 10;
			s.Value = 25;
			Assert.Same(s, sender);
			Assert.Equal(new[] { (0.0, 10.0), (10.0, 25.0) }, seen);
		});
	}

	[Fact]
	public void Setting_the_same_Value_raises_nothing()
	{
		Run(() =>
		{
			var s = new Slider { Value = 10 };
			var count = 0;
			s.ValueChanged += (x, e) => count++;
			s.Value = 10;
			Assert.Equal(0, count);
		});
	}

	[Fact]
	public void A_value_coerced_to_the_same_value_raises_nothing()
	{
		Run(() =>
		{
			var s = new Slider { Value = 100 };
			var count = 0;
			s.ValueChanged += (x, e) => count++;
			s.Value = 500;
			Assert.Equal(0, count);
			Assert.Equal(100, s.Value);
		});
	}

	[Fact]
	public void The_peer_receives_range_and_value()
	{
		Run(() =>
		{
			var s = new Slider { Minimum = 5, Maximum = 25, Value = 12 };
			Assert.Equal(5, Native(s).Minimum);
			Assert.Equal(25, Native(s).Maximum);
			Assert.Equal(12, Native(s).Value);
		});
	}

	[Fact]
	public void A_user_drag_to_a_fraction_snaps_to_the_step_and_reports_once()
	{
		Run(() =>
		{
			var s = new Slider { StepFrequency = 5 };
			var seen = new List<(double, double)>();
			s.ValueChanged += (x, e) => seen.Add((e.OldValue, e.NewValue));
			Native(s).Value = 37;
			Assert.Equal(35, s.Value);
			Assert.Equal(new[] { (0.0, 35.0) }, seen);
		});
	}

	[Fact]
	public void SnapsTo_Ticks_snaps_to_TickFrequency_and_ignores_StepFrequency()
	{
		Run(() =>
		{
			var s = new Slider { SnapsTo = SliderSnapsTo.Ticks, TickFrequency = 25, StepFrequency = 1 };
			Native(s).Value = 40;
			Assert.Equal(50, Native(s).Value);
			Assert.Equal(50, s.Value);
		});
	}

	[Fact]
	public void Orientation_and_IsDirectionReversed_reach_the_peer()
	{
		Run(() =>
		{
			var s = new Slider { Orientation = Orientation.Vertical, IsDirectionReversed = true };
			Assert.Equal(WpfC.Orientation.Vertical, Native(s).Orientation);
			Assert.True(Native(s).IsDirectionReversed);
			s.Orientation = Orientation.Horizontal;
			Assert.Equal(WpfC.Orientation.Horizontal, Native(s).Orientation);
		});
	}

	[Fact]
	public void TickPlacement_and_TickFrequency_reach_the_peer_with_SnapsTo_Ticks()
	{
		Run(() =>
		{
			var s = new Slider { SnapsTo = SliderSnapsTo.Ticks, TickFrequency = 10, TickPlacement = TickPlacement.TopLeft };
			Assert.Equal(System.Windows.Controls.Primitives.TickPlacement.TopLeft, Native(s).TickPlacement);
			Assert.Equal(10, Native(s).TickFrequency);
			s.TickPlacement = TickPlacement.None;
			Assert.Equal(System.Windows.Controls.Primitives.TickPlacement.None, Native(s).TickPlacement);
		});
	}

	[Fact]
	public void Value_binds_two_way_through_the_peer_and_the_source()
	{
		Run(() =>
		{
			var model = new Model { Level = 30 };
			var s = new Slider();
			s.SetBinding(RangeBase.ValueProperty, TwoWay(model, "Level"));
			Assert.Equal(30, s.Value);
			Native(s).Value = 70;
			Assert.Equal(70, model.Level);
			model.Level = 5;
			Assert.Equal(5, Native(s).Value);
		});
	}

	[Fact]
	public void A_bound_source_beyond_the_range_is_coerced_and_pushed_back()
	{
		Run(() =>
		{
			var model = new Model { Level = 500 };
			var s = new Slider();
			s.SetBinding(RangeBase.ValueProperty, TwoWay(model, "Level"));
			Assert.Equal(100, s.Value);
		});
	}

	[Fact]
	public void A_disabled_slider_disables_the_peer()
	{
		Run(() =>
		{
			var s = new Slider { IsEnabled = false };
			Assert.False(Native(s).IsEnabled);
		});
	}

	[Fact]
	public void The_foreground_follows_the_theme()
	{
		Run(() =>
		{
			var s = new Slider();
			var host = Host(ElementTheme.Light, s);
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Light), PeerColor(Native(s).Foreground));
			host.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Dark), PeerColor(Native(s).Foreground));
		});
	}

	[Fact]
	public void The_peer_is_a_slider_with_the_RangeValue_pattern()
	{
		Run(() =>
		{
			var s = new Slider { Minimum = 0, Maximum = 50, Value = 20, SmallChange = 2, LargeChange = 5 };
			Host(s);
			var peer = PeerOf(s);
			Assert.Equal(AutomationControlType.Slider, peer.GetAutomationControlType());
			var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer.GetPattern(PatternInterface.RangeValue));
			Assert.Equal(0, range.Minimum);
			Assert.Equal(50, range.Maximum);
			Assert.Equal(20, range.Value);
			Assert.Equal(2, range.SmallChange);
			Assert.Equal(5, range.LargeChange);
			Assert.False(range.IsReadOnly);
		});
	}

	[Fact]
	public void SetValue_on_the_peer_moves_the_slider()
	{
		Run(() =>
		{
			var s = new Slider();
			Host(s);
			PeerOf(s).SetValue(42);
			Assert.Equal(42, s.Value);
			Assert.Equal(42, PeerOf(s).Value);
		});
	}

	[Fact]
	public void AutomationProperties_Name_wins_over_the_header()
	{
		Run(() =>
		{
			var s = new Slider { Header = "Volume" };
			Host(s);
			Assert.Equal("Volume", PeerOf(s).GetName());
			AutomationProperties.SetName(s, "Level");
			Assert.Equal("Level", PeerOf(s).GetName());
		});
	}

	[Fact]
	public void A_horizontal_slider_fills_the_width_and_a_vertical_one_the_height()
	{
		Run(() =>
		{
			var h = new Slider { HorizontalAlignment = HorizontalAlignment.Stretch };
			var panel = new StackPanel();
			panel.Children.Add(h);
			using var harness = new LayoutHarness(panel, 300, 150);
			var a = harness.Allocation(h);
			Assert.True(a.Width >= 299 && a.Height < 80, a.ToString());

			var v = new Slider { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Stretch };
			var row = new StackPanel { Orientation = Orientation.Horizontal };
			row.Children.Add(v);
			using var harness2 = new LayoutHarness(row, 150, 300);
			var b = harness2.Allocation(v);
			Assert.True(b.Height >= 150 && b.Width < 80, b.ToString());
		});
	}

	[Fact]
	public void Minimum_and_Maximum_changes_raise_the_virtual_hooks_of_a_subclass()
	{
		Run(() =>
		{
			var s = new HookedSlider();
			s.Minimum = 5;
			s.Maximum = 40;
			s.Value = 12;
			Assert.Contains("min:0->5", s.Log);
			Assert.Contains("max:100->40", s.Log);
			Assert.Contains("value:5->12", s.Log);
		});
	}

	sealed class HookedSlider : Slider
	{
		public List<string> Log { get; } = new List<string>();

		protected override void OnMinimumChanged(double oldMinimum, double newMinimum) =>
			Log.Add($"min:{oldMinimum}->{newMinimum}");

		protected override void OnMaximumChanged(double oldMaximum, double newMaximum) =>
			Log.Add($"max:{oldMaximum}->{newMaximum}");

		protected override void OnValueChanged(double oldValue, double newValue) =>
			Log.Add($"value:{oldValue}->{newValue}");
	}
}
