using System;
using System.Collections.Generic;
using System.Windows.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Expander, SplitView and InfoBar.</summary>
public class NavigationControlsTests : GtkTestBase
{
	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	static void Click(Button button) => ((System.Windows.Controls.Button)button.Peer).AutomationClick();

	[Fact]
	public void Expander_toggles_from_its_header_and_raises_Expanding_and_Collapsed()
	{
		Run(() =>
		{
			var body = new Border { Name = "Body" };
			var expander = new Expander { Header = "Details", Content = body };
			var log = new List<string>();
			expander.Expanding += (s, e) => log.Add("expanding");
			expander.Collapsed += (s, e) => log.Add("collapsed");
			Assert.False(expander.IsExpanded);
			Tap(expander.HeaderRow);
			Assert.True(expander.IsExpanded);
			Tap(expander.HeaderRow);
			Assert.False(expander.IsExpanded);
			expander.IsExpanded = true;
			Assert.Equal(new[] { "expanding", "collapsed", "expanding" }, log);
			Assert.Same(body, expander.Content);
			Assert.Same(body, expander.FindName("Body"));
			Assert.Equal("Details", expander.Header);
		});
	}

	[Fact]
	public void Expander_shows_the_content_only_while_expanded_and_on_the_side_of_ExpandDirection()
	{
		Run(() =>
		{
			var body = new Border { Height = 30 };
			var expander = new Expander { Header = "H", Content = body, Width = 200 };
			using var h = new LayoutHarness(expander, 200, 200);
			Assert.False(body.Peer.Widget.IsMapped, "the collapsed content is shown");

			expander.IsExpanded = true;
			Assert.True(LayoutHarness.Pump(() => body.Peer.Widget.IsMapped && h.Allocation(body).Y >= 40),
				"content below the 48 px header: " + h.Allocation(body).Y);

			expander.ExpandDirection = ExpandDirection.Up;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(body).Y < 20), "content above the header");
		});
	}

	[Fact]
	public void SplitView_inline_open_closed_and_the_pane_events()
	{
		Run(() =>
		{
			var split = new SplitView
			{
				DisplayMode = SplitViewDisplayMode.Inline, OpenPaneLength = 200, Pane = new Border(),
				Content = new Border(),
			};
			var log = new List<string>();
			split.PaneOpening += (s, e) => log.Add("opening");
			split.PaneOpened += (s, e) => log.Add("opened");
			split.PaneClosing += (s, e) => log.Add("closing");
			split.PaneClosed += (s, e) => log.Add("closed");
			Assert.False(split.IsPaneOpen);
			Assert.Equal(0, split.PaneColumnWidth);
			split.IsPaneOpen = true;
			Assert.Equal(200, split.PaneColumnWidth);
			Assert.False(split.IsPaneOverlay);
			split.IsPaneOpen = false;
			Assert.Equal(0, split.PaneColumnWidth);
			Assert.Equal(new[] { "opening", "opened", "closing", "closed" }, log);
		});
	}

	[Fact]
	public void SplitView_PaneClosing_can_cancel_and_the_compact_modes_keep_a_strip()
	{
		Run(() =>
		{
			var split = new SplitView { DisplayMode = SplitViewDisplayMode.CompactInline, IsPaneOpen = true };
			bool cancel = true;
			split.PaneClosing += (s, e) => e.Cancel = cancel;
			split.IsPaneOpen = false;
			Assert.True(split.IsPaneOpen);
			cancel = false;
			split.IsPaneOpen = false;
			Assert.Equal(48, split.PaneColumnWidth);
			split.CompactPaneLength = 60;
			Assert.Equal(60, split.PaneColumnWidth);

			split.DisplayMode = SplitViewDisplayMode.CompactOverlay;
			Assert.Equal(60, split.PaneColumnWidth);
			split.IsPaneOpen = true;
			Assert.True(split.IsPaneOverlay);
			Assert.Equal(60, split.PaneColumnWidth);

			split.DisplayMode = SplitViewDisplayMode.Overlay;
			split.IsPaneOpen = false;
			Assert.Equal(0, split.PaneColumnWidth);
			split.PanePlacement = SplitViewPanePlacement.Right;
			split.DisplayMode = SplitViewDisplayMode.Inline;
			split.IsPaneOpen = true;
			Assert.Equal(320, split.PaneColumnWidth);
		});
	}

	[Fact]
	public void SplitView_lays_the_pane_and_content_out_in_a_real_window()
	{
		Run(() =>
		{
			var pane = new Border { Name = "P" };
			var content = new Border { Name = "C" };
			var split = new SplitView
			{
				DisplayMode = SplitViewDisplayMode.Inline, OpenPaneLength = 150, IsPaneOpen = true, Pane = pane,
				Content = content,
			};
			using var h = new LayoutHarness(split, 500, 200);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(content).Width > 0));
			var p = h.Allocation(pane);
			var c = h.Allocation(content);
			Assert.InRange(pane.ActualWidth, 146, 150);
			Assert.InRange(content.ActualWidth, 346, 354);
			Assert.InRange(c.X - p.X, 147, 153);

			split.PanePlacement = SplitViewPanePlacement.Right;
			Assert.True(LayoutHarness.Pump(() => Math.Abs(h.Allocation(pane).X - 350) < 3), "the pane did not move right");
			Assert.InRange(content.ActualWidth, 346, 354);

			split.DisplayMode = SplitViewDisplayMode.Overlay;
			Assert.True(LayoutHarness.Pump(() => Math.Abs(h.Allocation(content).Width - 500) < 3), "the overlay pane took space");
		});
	}

	[Fact]
	public void An_Overlay_pane_with_Right_placement_is_laid_out_at_the_right_edge()
	{
		Run(() =>
		{
			var pane = new Border { Name = "Pane" };
			var split = new SplitView
			{
				DisplayMode = SplitViewDisplayMode.Overlay, PanePlacement = SplitViewPanePlacement.Right,
				OpenPaneLength = 150, IsPaneOpen = true, Pane = pane, Content = new Border(),
			};
			using var h = new LayoutHarness(split, 500, 200);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(h.Allocation(pane).X - 350) < 3), "the pane is not at the right");
			Assert.InRange(h.Allocation(pane).Width, 147, 153);
		});
	}

	[Fact]
	public void InfoBar_Content_is_laid_out_inside_the_bar()
	{
		Run(() =>
		{
			var extra = new Border { Height = 20, Width = 100 };
			var bar = new InfoBar { IsOpen = true, Title = "T", Content = extra };
			using var h = new LayoutHarness(bar, 500, 200);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(extra).Width > 0), "the content has no allocation");
		});
	}

	[Fact]
	public void InfoBar_opens_closes_and_reports_why()
	{
		Run(() =>
		{
			var bar = new InfoBar { Title = "Saved", Message = "All good", Severity = InfoBarSeverity.Success };
			var log = new List<string>();
			bar.Closing += (s, e) => log.Add("closing:" + e.Reason);
			bar.Closed += (s, e) => log.Add("closed:" + e.Reason);
			bar.CloseButtonClick += (s, e) => log.Add("button");
			Assert.False(bar.IsOpen);
			Assert.Equal(Visibility.Collapsed, bar.Frame.Visibility);
			bar.IsOpen = true;
			Assert.Equal(Visibility.Visible, bar.Frame.Visibility);

			Click(bar.CloseButton);
			Assert.False(bar.IsOpen);
			Assert.Equal(new[] { "button", "closing:CloseButton", "closed:CloseButton" }, log);

			log.Clear();
			bar.IsOpen = true;
			bar.IsOpen = false;
			Assert.Equal(new[] { "closing:Programmatic", "closed:Programmatic" }, log);
		});
	}

	[Fact]
	public void InfoBar_Closing_can_cancel_and_IsClosable_hides_the_close_button()
	{
		Run(() =>
		{
			var bar = new InfoBar { IsOpen = true };
			bool cancel = true;
			var closed = 0;
			bar.Closing += (s, e) => e.Cancel = cancel;
			bar.Closed += (s, e) => closed++;
			bar.IsOpen = false;
			Assert.True(bar.IsOpen);
			Assert.Equal(0, closed);
			cancel = false;
			Click(bar.CloseButton);
			Assert.False(bar.IsOpen);
			Assert.Equal(1, closed);

			Assert.Equal(Visibility.Visible, bar.CloseButton.Visibility);
			bar.IsClosable = false;
			Assert.Equal(Visibility.Collapsed, bar.CloseButton.Visibility);
		});
	}

	[Fact]
	public void InfoBar_CloseButtonCommand_runs_and_the_severity_follows_the_theme_brushes()
	{
		Run(() =>
		{
			object? received = null;
			var bar = new InfoBar
			{
				IsOpen = true, CloseButtonCommand = new Command(p => received = p), CloseButtonCommandParameter = "p",
			};
			Click(bar.CloseButton);
			Assert.Equal("p", received);

			var seen = new List<object?>();
			foreach (var severity in new[] { InfoBarSeverity.Informational, InfoBarSeverity.Success,
				InfoBarSeverity.Warning, InfoBarSeverity.Error })
			{
				bar.Severity = severity;
				seen.Add(bar.Frame.Background);
			}
			Assert.Equal(4, new HashSet<object?>(seen).Count);
		});
	}

	[Fact]
	public void InfoBar_shows_title_message_content_and_action_button_in_a_real_window()
	{
		Run(() =>
		{
			var action = new Button { Content = "Undo" };
			var bar = new InfoBar { Title = "Title", Message = "Message", IsOpen = true, ActionButton = action };
			using var h = new LayoutHarness(bar, 400, 100);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(action).Width > 0), "the action button was not laid out");
			Assert.True(h.Allocation(action).X > 100);
		});
	}

	sealed class Command : ICommand
	{
		readonly Action<object?> _run;

		public Command(Action<object?> run)
		{
			_run = run;
		}

		public event EventHandler? CanExecuteChanged
		{
			add { }
			remove { }
		}

		public bool CanExecute(object? parameter) => true;

		public void Execute(object? parameter) => _run(parameter);
	}
}
