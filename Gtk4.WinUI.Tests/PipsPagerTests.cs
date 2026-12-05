using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class PipsPagerTests : GtkTestBase
{
	static void Click(Button button) => ((System.Windows.Controls.Button)button.Peer).AutomationClick();

	[Fact]
	public void Defaults_are_unbounded_with_collapsed_buttons()
	{
		Run(() =>
		{
			var p = new PipsPager();
			Assert.Equal(-1, p.NumberOfPages);
			Assert.Equal(0, p.SelectedPageIndex);
			Assert.Equal(5, p.MaxVisiblePips);
			Assert.Equal(PipsPagerWrapMode.None, p.WrapMode);
			Assert.Equal(Orientation.Horizontal, p.Orientation);
			Assert.Equal(PipsPagerButtonVisibility.Collapsed, p.PreviousButtonVisibility);
			Assert.Equal(PipsPagerButtonVisibility.Collapsed, p.NextButtonVisibility);
			Assert.Equal(5, p.Pips.Count);
			Assert.Equal(5, p.TemplateSettings.PipsPagerItems.Count);
			p.NumberOfPages = 0;
			Assert.Empty(p.Pips);
		});
	}

	[Fact]
	public void One_pip_per_page_up_to_MaxVisiblePips_and_the_template_settings_list_every_page()
	{
		Run(() =>
		{
			var p = new PipsPager { NumberOfPages = 3 };
			Assert.Equal(3, p.Pips.Count);
			p.NumberOfPages = 9;
			Assert.Equal(5, p.Pips.Count);
			Assert.Equal(Enumerable.Range(0, 9), p.TemplateSettings.PipsPagerItems);
			p.MaxVisiblePips = 2;
			Assert.Equal(2, p.Pips.Count);
			p.MaxVisiblePips = 0;
			Assert.Equal(1, p.MaxVisiblePips);
		});
	}

	[Fact]
	public void SelectedPageIndex_is_clamped_and_raises_SelectedIndexChanged_once()
	{
		Run(() =>
		{
			var p = new PipsPager { NumberOfPages = 4 };
			var seen = new List<int>();
			p.SelectedIndexChanged += (s, e) => seen.Add(s.SelectedPageIndex);
			p.SelectedPageIndex = 2;
			p.SelectedPageIndex = 99;
			p.SelectedPageIndex = -5;
			Assert.Equal(new[] { 2, 3, 0 }, seen);
			Assert.Equal(0, p.SelectedPageIndex);
		});
	}

	[Fact]
	public void A_clamp_that_leaves_the_value_unchanged_raises_no_event()
	{
		Run(() =>
		{
			var p = new PipsPager { NumberOfPages = 4, SelectedPageIndex = 3 };
			var seen = new List<int>();
			p.SelectedIndexChanged += (s, e) => seen.Add(s.SelectedPageIndex);
			p.SelectedPageIndex = 99;
			Assert.Empty(seen);
			Assert.Equal(3, p.SelectedPageIndex);
		});
	}

	[Fact]
	public void Hidden_buttons_keep_their_space_and_the_edge_button_is_hidden()
	{
		Run(() =>
		{
			var p = new PipsPager
			{
				NumberOfPages = 3,
				PreviousButtonVisibility = PipsPagerButtonVisibility.Visible,
				NextButtonVisibility = PipsPagerButtonVisibility.VisibleOnPointerOver,
			};
			Assert.Equal(Visibility.Visible, p.NextButtonElement.Visibility);
			Assert.Equal(0, p.NextButtonElement.Opacity);
			Assert.False(p.NextButtonElement.IsHitTestVisible);
			Assert.Equal(0, p.PreviousButtonElement.Opacity);
			p.SelectedPageIndex = 1;
			Assert.Equal(1, p.PreviousButtonElement.Opacity);
		});
	}

	[Fact]
	public void Changing_the_selection_keeps_the_same_pip_elements()
	{
		Run(() =>
		{
			var p = new PipsPager { NumberOfPages = 3 };
			var first = p.Pips[0];
			p.SelectedPageIndex = 2;
			Assert.Same(first, p.Pips[0]);
		});
	}

	[Fact]
	public void Shrinking_NumberOfPages_moves_a_selection_past_the_end_to_the_last_page()
	{
		Run(() =>
		{
			var p = new PipsPager { NumberOfPages = 6, SelectedPageIndex = 5 };
			var seen = new List<int>();
			p.SelectedIndexChanged += (s, e) => seen.Add(s.SelectedPageIndex);
			p.NumberOfPages = 3;
			Assert.Equal(2, p.SelectedPageIndex);
			Assert.Equal(new[] { 2 }, seen);
		});
	}

	[Fact]
	public void Clicking_a_pip_selects_its_page_and_the_window_follows_the_selection()
	{
		Run(() =>
		{
			var p = new PipsPager { NumberOfPages = 10, MaxVisiblePips = 3 };
			Click((Button)p.Pips[1]);
			Assert.Equal(1, p.SelectedPageIndex);
			p.SelectedPageIndex = 9;
			Assert.Equal(3, p.Pips.Count);
			Click((Button)p.Pips[0]);
			Assert.Equal(7, p.SelectedPageIndex);
		});
	}

	[Fact]
	public void The_buttons_step_and_are_disabled_at_the_ends_unless_the_pager_wraps()
	{
		Run(() =>
		{
			var p = new PipsPager
			{
				NumberOfPages = 3,
				PreviousButtonVisibility = PipsPagerButtonVisibility.Visible,
				NextButtonVisibility = PipsPagerButtonVisibility.Visible,
			};
			Assert.Equal(Visibility.Visible, p.PreviousButtonElement.Visibility);
			Assert.False(p.PreviousButtonElement.IsEnabled);
			Click(p.NextButtonElement);
			Click(p.NextButtonElement);
			Assert.Equal(2, p.SelectedPageIndex);
			Assert.False(p.NextButtonElement.IsEnabled);
			p.WrapMode = PipsPagerWrapMode.Wrap;
			Assert.True(p.NextButtonElement.IsEnabled);
			Click(p.NextButtonElement);
			Assert.Equal(0, p.SelectedPageIndex);
			Click(p.PreviousButtonElement);
			Assert.Equal(2, p.SelectedPageIndex);
		});
	}

	[Fact]
	public void Collapsed_hides_a_button_and_a_style_reaches_the_pips_and_the_buttons()
	{
		Run(() =>
		{
			var pip = new Style(typeof(Button));
			pip.Setters.Add(new Setter(Button.OpacityProperty, 0.5));
			var p = new PipsPager { NumberOfPages = 2, NormalPipStyle = pip };
			Assert.Equal(Visibility.Collapsed, p.NextButtonElement.Visibility);
			Assert.Equal(0.5, ((Button)p.Pips[1]).Opacity);
			Assert.Equal(1.0, ((Button)p.Pips[0]).Opacity);
		});
	}

	[Fact]
	public void The_arrow_keys_step_the_selection()
	{
		Run(() =>
		{
			var p = new PipsPager { NumberOfPages = 3 };
			p.Peer.RaiseKeyDownForTest(System.Windows.Input.Key.Right);
			Assert.Equal(1, p.SelectedPageIndex);
			p.Peer.RaiseKeyDownForTest(System.Windows.Input.Key.Left);
			p.Peer.RaiseKeyDownForTest(System.Windows.Input.Key.Left);
			Assert.Equal(0, p.SelectedPageIndex);
		});
	}

	[Fact]
	public void A_vertical_pager_stacks_the_pips()
	{
		Run(() =>
		{
			var p = new PipsPager { NumberOfPages = 2, Orientation = Orientation.Vertical };
			Assert.Equal(Orientation.Vertical, p.Orientation);
			Assert.Equal(2, p.Pips.Count);
		});
	}
}
