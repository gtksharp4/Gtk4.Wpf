using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Globalization.NumberFormatting;
using Windows.System;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>NumberBox: value and text, range, stepping, wrapping, expressions, spin buttons, header, formatter.</summary>
public class NumberBoxTests : GtkTestBase
{
	static NumberBox English() =>
		new NumberBox { NumberFormatter = new DecimalFormatter(new[] { "en-US" }, "US") };

	static object? Part(Control control, string name) => FrameworkElement.FindNameIn(control.TemplateRoot!, name);

	static string State(Control control, string group) =>
		VisualStateManager.GetVisualStateGroups(control.TemplateRoot!).First(g => g.Name == group).CurrentState?.Name ?? "";

	static void Enter(NumberBox box, string text)
	{
		box.InputBox!.Text = text;
		box.Commit();
	}

	[Fact]
	public void The_template_has_the_WinUI_parts_and_state_groups()
	{
		Run(() =>
		{
			var box = English();
			foreach (var name in new[]
			{
				"HeaderContentPresenter", "InputBox", "UpDownPopup", "PopupContentRoot", "PopupUpSpinButton",
				"PopupDownSpinButton", "UpSpinButton", "DownSpinButton", "DescriptionPresenter",
			})
				Assert.NotNull(Part(box, name));
			Assert.Equal(
				new[] { "CommonStates", "SpinButtonStates", "UpSpinButtonEnabledStates", "DownSpinButtonEnabledStates" },
				VisualStateManager.GetVisualStateGroups(box.TemplateRoot!).Select(g => g.Name).ToArray());
			Assert.True(double.IsNaN(box.Value));
			Assert.Equal(string.Empty, box.Text);
		});
	}

	[Fact]
	public void Value_formats_into_the_input_box_and_typed_text_parses_into_Value()
	{
		Run(() =>
		{
			var box = English();
			var changes = new List<(double Old, double New)>();
			box.ValueChanged += (s, e) => changes.Add((e.OldValue, e.NewValue));
			box.Value = 12.5;
			Assert.Equal("12.5", box.Text);
			Assert.Equal("12.5", box.InputBox!.Text);
			Enter(box, "40");
			Assert.Equal(40.0, box.Value);
			Assert.Equal("40", box.Text);
			Assert.Equal(new[] { (double.NaN, 12.5), (12.5, 40.0) }, changes.ToArray());
			Enter(box, "");
			Assert.True(double.IsNaN(box.Value));
			Assert.Equal(string.Empty, box.InputBox.Text);
		});
	}

	[Fact]
	public void Invalid_text_is_overwritten_or_kept_by_ValidationMode()
	{
		Run(() =>
		{
			var box = English();
			box.Value = 5;
			Enter(box, "abc");
			Assert.Equal(5.0, box.Value);
			Assert.Equal("5", box.Text);
			Assert.Equal("5", box.InputBox!.Text);
			box.ValidationMode = NumberBoxValidationMode.Disabled;
			Enter(box, "xyz");
			Assert.Equal(5.0, box.Value);
			Assert.Equal("xyz", box.Text);
		});
	}

	[Fact]
	public void Minimum_and_Maximum_clamp_the_value_and_the_text()
	{
		Run(() =>
		{
			var box = English();
			box.Minimum = 0;
			box.Maximum = 10;
			box.Value = 50;
			Assert.Equal(10.0, box.Value);
			Assert.Equal("10", box.Text);
			Enter(box, "-5");
			Assert.Equal(0.0, box.Value);
			box.Value = 8;
			box.Maximum = 6;
			Assert.Equal(6.0, box.Value);
		});
	}

	[Fact]
	public void The_keys_step_by_SmallChange_and_LargeChange_and_stop_at_the_range()
	{
		Run(() =>
		{
			var box = English();
			box.Minimum = 0;
			box.Maximum = 25;
			box.SmallChange = 2;
			box.Value = 20;
			box.Peer.RaiseKeyDownForTest(WpfInput.Key.Up);
			Assert.Equal(22.0, box.Value);
			box.Peer.RaiseKeyDownForTest(WpfInput.Key.PageUp);
			Assert.Equal(25.0, box.Value);
			box.Peer.RaiseKeyDownForTest(WpfInput.Key.Down);
			Assert.Equal(23.0, box.Value);
			box.Peer.RaiseKeyDownForTest(WpfInput.Key.PageDown);
			box.Peer.RaiseKeyDownForTest(WpfInput.Key.PageDown);
			Assert.Equal(3.0, box.Value);
			box.Peer.RaiseKeyDownForTest(WpfInput.Key.PageDown);
			Assert.Equal(0.0, box.Value);
		});
	}

	[Fact]
	public void IsWrapEnabled_wraps_between_the_ends()
	{
		Run(() =>
		{
			var box = English();
			box.Minimum = 1;
			box.Maximum = 3;
			box.IsWrapEnabled = true;
			box.Value = 3;
			box.Step(1);
			Assert.Equal(1.0, box.Value);
			box.Step(-1);
			Assert.Equal(3.0, box.Value);
		});
	}

	[Fact]
	public void Stepping_wraps_as_soon_as_a_bound_is_passed_and_does_nothing_on_an_empty_box()
	{
		Run(() =>
		{
			var box = English();
			box.Minimum = 0;
			box.Maximum = 10;
			box.IsWrapEnabled = true;
			box.Value = 8;
			box.Step(5);
			Assert.Equal(0.0, box.Value);
			box.Value = 2;
			box.Step(-5);
			Assert.Equal(10.0, box.Value);
			box.IsWrapEnabled = false;
			box.Step(5);
			Assert.Equal(10.0, box.Value);
			var empty = English();
			empty.Step(1);
			Assert.True(double.IsNaN(empty.Value));
		});
	}

	[Fact]
	public void ValueChanged_reports_the_value_before_the_set_and_the_coerced_one_once()
	{
		Run(() =>
		{
			var box = English();
			box.Minimum = 0;
			box.Maximum = 100;
			box.Value = 5;
			var events = new List<(double Old, double New)>();
			box.ValueChanged += (s, e) => events.Add((e.OldValue, e.NewValue));
			box.Value = 150;
			Assert.Equal(100.0, box.Value);
			Assert.Equal(new[] { (5.0, 100.0) }, events);
			box.Value = 150;
			Assert.Equal(100.0, box.Value);
			Assert.Single(events);
			box.Value = -3;
			Assert.Equal(new[] { (5.0, 100.0), (100.0, 0.0) }, events);
		});
	}

	[Fact]
	public void Stepping_commits_pending_text_first()
	{
		Run(() =>
		{
			var box = English();
			box.Value = 1;
			box.InputBox!.Text = "20";
			box.Step(1);
			Assert.Equal(21.0, box.Value);
		});
	}

	[Fact]
	public void The_spin_buttons_step_and_follow_the_placement_mode()
	{
		Run(() =>
		{
			var box = English();
			var up = (RepeatButton)Part(box, "UpSpinButton")!;
			var down = (RepeatButton)Part(box, "DownSpinButton")!;
			Assert.Equal("SpinButtonsCollapsed", State(box, "SpinButtonStates"));
			Assert.Equal(Visibility.Collapsed, up.Visibility);
			box.SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline;
			Assert.Equal("SpinButtonsVisible", State(box, "SpinButtonStates"));
			Assert.Equal(Visibility.Visible, up.Visibility);
			Assert.Equal(Visibility.Visible, down.Visibility);
			box.Value = 5;
			typeof(System.Windows.Controls.Primitives.ButtonBase).GetMethod(
				"OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
				.Invoke(up.Peer, null);
			Assert.Equal(6.0, box.Value);
			box.SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact;
			Assert.Equal("SpinButtonsPopup", State(box, "SpinButtonStates"));
			Assert.Equal(Visibility.Collapsed, up.Visibility);
		});
	}

	[Fact]
	public void A_spin_button_is_disabled_at_its_end_unless_wrapping()
	{
		Run(() =>
		{
			var box = English();
			box.Minimum = 0;
			box.Maximum = 3;
			box.SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline;
			box.Value = 3;
			var up = (RepeatButton)Part(box, "UpSpinButton")!;
			Assert.Equal("UpSpinButtonDisabled", State(box, "UpSpinButtonEnabledStates"));
			Assert.False(up.IsEnabled);
			Assert.Equal("DownSpinButtonEnabled", State(box, "DownSpinButtonEnabledStates"));
			box.IsWrapEnabled = true;
			Assert.Equal("UpSpinButtonEnabled", State(box, "UpSpinButtonEnabledStates"));
			Assert.True(up.IsEnabled);
		});
	}

	[Fact]
	public void AcceptsExpression_evaluates_arithmetic()
	{
		Run(() =>
		{
			var box = English();
			Enter(box, "2+3*4");
			Assert.True(double.IsNaN(box.Value));
			box.AcceptsExpression = true;
			Enter(box, "2+3*4");
			Assert.Equal(14.0, box.Value);
			Enter(box, "(1+2)*(4-1)^2");
			Assert.Equal(27.0, box.Value);
			Enter(box, "-8/2");
			Assert.Equal(-4.0, box.Value);
			Enter(box, "1/0");
			Assert.Equal(-4.0, box.Value);
		});
	}

	[Fact]
	public void A_custom_formatter_shapes_the_text()
	{
		Run(() =>
		{
			var box = new NumberBox
			{
				NumberFormatter = new DecimalFormatter(new[] { "en-US" }, "US") { FractionDigits = 2, IsGrouped = true },
			};
			box.Value = 1234.5;
			Assert.Equal("1,234.50", box.Text);
			Enter(box, "9,999.99");
			Assert.Equal(9999.99, box.Value);
		});
	}

	[Fact]
	public void Header_Description_and_Placeholder_reach_the_template()
	{
		Run(() =>
		{
			var box = English();
			var header = (ContentPresenter)Part(box, "HeaderContentPresenter")!;
			var description = (ContentPresenter)Part(box, "DescriptionPresenter")!;
			Assert.Equal(Visibility.Collapsed, header.Visibility);
			box.Header = "Quantity";
			box.Description = "Whole numbers";
			box.PlaceholderText = "0";
			Assert.Equal(Visibility.Visible, header.Visibility);
			Assert.Equal("Quantity", header.Content);
			Assert.Equal(Visibility.Visible, description.Visibility);
			Assert.Equal("0", box.InputBox!.PlaceholderText);
		});
	}

	[Fact]
	public void Setting_Text_in_code_parses_it_and_a_disabled_box_enters_the_Disabled_state()
	{
		Run(() =>
		{
			var box = English();
			box.Text = "7.25";
			Assert.Equal(7.25, box.Value);
			box.IsEnabled = false;
			Assert.Equal("Disabled", State(box, "CommonStates"));
		});
	}
}
