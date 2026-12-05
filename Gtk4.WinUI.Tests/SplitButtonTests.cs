using System;
using System.Collections.Generic;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.System;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

public class SplitButtonTests : GtkTestBase
{
	sealed class Relay : ICommand
	{
		public List<object?> Calls { get; } = new List<object?>();

		public bool Can { get; set; } = true;

		public event EventHandler? CanExecuteChanged;

		public bool CanExecute(object? parameter) => Can;

		public void Execute(object? parameter) => Calls.Add(parameter);

		public void Raise() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
	}

	static void Click(Microsoft.UI.Xaml.Controls.Primitives.ButtonBase button) =>
		((WpfC.Primitives.ButtonBase)button.Peer).AutomationClick();

	[Fact]
	public void Clicking_the_primary_part_raises_Click_and_runs_the_Command()
	{
		Run(() =>
		{
			var command = new Relay();
			var b = new SplitButton { Content = "Save", Command = command, CommandParameter = "p" };
			SplitButton? sender = null;
			b.Click += (s, e) => sender = s;
			Click(b.Primary);
			Assert.Same(b, sender);
			Assert.Equal(new object?[] { "p" }, command.Calls);
		});
	}

	[Fact]
	public void The_content_is_shown_in_the_primary_part_through_the_content_template()
	{
		Run(() =>
		{
			var b = new SplitButton { Content = 7 };
			Assert.Equal(7, b.Primary.Content);
			b.ContentTemplate = new DataTemplate { TreeFactory = _ => new TextBlock { Text = "t" } };
			b.Content = 8;
			Assert.Equal(8, b.Primary.Content);
			Assert.NotNull(b.Primary.ContentTemplate);
		});
	}

	[Fact]
	public void The_secondary_part_and_the_Down_arrow_open_the_flyout_under_the_control()
	{
		Run(() =>
		{
			var b = new SplitButton { Content = "Go", Flyout = new Flyout { Content = new Border { Width = 80, Height = 30 } } };
			using var h = new LayoutHarness(b, 200, 40);
			Click(b.Secondary);
			Assert.True(b.Flyout.IsOpen);
			Assert.Same(b, b.Flyout.Target);
			b.Flyout.Hide();
			b.Peer.RaiseKeyDownForTest(System.Windows.Input.Key.Down);
			Assert.False(b.Flyout.IsOpen, "a plain Down does not open it");
			b.Peer.RaiseKeyDownForTest(System.Windows.Input.Key.Down, System.Windows.Input.ModifierKeys.Alt);
			Assert.True(b.Flyout.IsOpen);
			b.Flyout.Hide();
			Click(b.Primary);
			Assert.False(b.Flyout.IsOpen);
		});
	}

	[Fact]
	public void A_command_that_cannot_run_disables_the_primary_part_only()
	{
		Run(() =>
		{
			var command = new Relay { Can = false };
			var b = new SplitButton { Command = command };
			Assert.False(b.Primary.IsEnabled);
			Assert.True(b.Secondary.IsEnabled);
			command.Can = true;
			command.Raise();
			Assert.True(b.Primary.IsEnabled);
		});
	}

	[Fact]
	public void IsEnabled_false_disables_both_parts()
	{
		Run(() =>
		{
			var b = new SplitButton { IsEnabled = false };
			Assert.False(b.Primary.IsEnabled);
			Assert.False(b.Secondary.IsEnabled);
		});
	}

	[Fact]
	public void The_two_parts_sit_side_by_side_and_the_secondary_is_narrow()
	{
		Run(() =>
		{
			var b = new SplitButton { Content = "Share" };
			using var h = new LayoutHarness(b, 200, 40);
			var p = h.Allocation(b.Primary);
			var s = h.Allocation(b.Secondary);
			Assert.True(s.X >= p.X + p.Width - 1);
			Assert.True(s.Width >= 30 && s.Width < p.Width);
		});
	}

	[Fact]
	public void ToggleSplitButton_flips_IsChecked_and_raises_IsCheckedChanged_then_Click()
	{
		Run(() =>
		{
			var b = new ToggleSplitButton { Content = "Bold" };
			int changed = 0, clicked = 0;
			bool orderOk = true;
			b.IsCheckedChanged += (s, e) => changed++;
			b.Click += (s, e) =>
			{
				clicked++;
				orderOk &= changed == clicked;
			};
			Assert.False(b.IsChecked);
			Click(b.Primary);
			Assert.True(b.IsChecked);
			Click(b.Primary);
			Assert.False(b.IsChecked);
			Assert.Equal(2, changed);
			Assert.Equal(2, clicked);
			Assert.True(orderOk, "IsCheckedChanged comes before Click");
		});
	}

	[Fact]
	public void ToggleSplitButton_IsChecked_set_from_code_checks_the_primary_and_raises_the_event()
	{
		Run(() =>
		{
			var b = new ToggleSplitButton();
			int changed = 0;
			b.IsCheckedChanged += (s, e) => changed++;
			b.IsChecked = true;
			Assert.Equal(true, ((Microsoft.UI.Xaml.Controls.Primitives.ToggleButton)b.Primary).IsChecked);
			Assert.Equal(1, changed);
			b.IsChecked = false;
			Assert.Equal(2, changed);
			Assert.IsAssignableFrom<SplitButton>(b);
		});
	}

	[Fact]
	public void DropDownButton_opens_its_flyout_on_a_click_and_shows_a_chevron_after_the_content()
	{
		Run(() =>
		{
			var d = new DropDownButton { Content = "Menu", Flyout = new Flyout { Content = new Border { Width = 50, Height = 20 } } };
			using var h = new LayoutHarness(d, 160, 40);
			Click(d);
			Assert.True(d.Flyout.IsOpen);
			Assert.Same(d, d.Flyout.Target);
			Assert.IsAssignableFrom<Button>(d);
			var plain = new Button { Content = "Menu" };
			using var h2 = new LayoutHarness(plain, 160, 40);
			plain.Width = double.NaN;
			d.Width = double.NaN;
			Assert.True(LayoutHarness.Pump(() => d.Peer.ActualWidth > plain.Peer.ActualWidth + 8), "the chevron widens the button");
		});
	}
}
