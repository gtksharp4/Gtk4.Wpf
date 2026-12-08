using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

public class HyperlinkFocusTests : GtkTestBase
{
	static Hyperlink Link(string uri, string text)
	{
		var link = new Hyperlink { NavigateUri = new Uri(uri) };
		link.Inlines.Add(new Run { Text = text });
		return link;
	}

	static (TextBlock Block, Hyperlink First, Hyperlink Second, Window Window) Show()
	{
		var block = new TextBlock { FontSize = 20, HorizontalAlignment = HorizontalAlignment.Left };
		var first = Link("https://a.example/?x=1&y=2", "first");
		var second = Link("https://b.example/", "second");
		block.Inlines.Add(new Run { Text = "Before <b> & " });
		block.Inlines.Add(first);
		block.Inlines.Add(new Run { Text = " middle " });
		block.Inlines.Add(second);
		// A text box first, so the window's initial focus is not the label (which would focus the first link).
		var panel = new StackPanel();
		panel.Children.Add(new TextBox { Text = "start" });
		panel.Children.Add(block);
		var window = new Window { NoActivate = true, Content = panel };
		window.Activate();
		Assert.True(Pump(() => block.ActualWidth > 0));
		return (block, first, second, window);
	}

	[Fact]
	public void Defaults_of_the_focus_members()
	{
		Run(() =>
		{
			var link = new Hyperlink();
			Assert.Equal(FocusState.Unfocused, link.FocusState);
			Assert.True(link.IsTabStop);
			Assert.Equal(int.MaxValue, link.TabIndex);
			Assert.Equal(ElementSoundMode.Default, link.ElementSoundMode);
			Assert.Equal(XYFocusNavigationStrategy.Auto, link.XYFocusUpNavigationStrategy);
			Assert.Null(link.XYFocusLeft);
			var target = new Hyperlink();
			link.XYFocusRight = target;
			link.TabIndex = 3;
			link.ElementSoundMode = ElementSoundMode.Off;
			Assert.Same(target, link.XYFocusRight);
			Assert.Equal(3, link.TabIndex);
			Assert.Equal(ElementSoundMode.Off, link.ElementSoundMode);
		});
	}

	[Fact]
	public void Focus_outside_a_text_block_is_refused()
	{
		Run(() =>
		{
			var link = new Hyperlink();
			Assert.False(link.Focus(FocusState.Programmatic));
			var block = new TextBlock();
			block.Inlines.Add(link);
			Assert.False(link.Focus(FocusState.Unfocused));
			Assert.Equal(FocusState.Unfocused, link.FocusState);
		});
	}

	[Fact]
	public void Focus_moves_between_the_links_of_a_block_and_raises_the_events()
	{
		Run(() =>
		{
			var (block, first, second, window) = Show();
			var log = new List<string>();
			first.GotFocus += (s, e) => log.Add("got1");
			first.LostFocus += (s, e) => log.Add("lost1");
			second.GotFocus += (s, e) => log.Add("got2");
			second.LostFocus += (s, e) => log.Add("lost2");

			Assert.True(second.Focus(FocusState.Programmatic));
			Assert.Equal(FocusState.Programmatic, second.FocusState);
			Assert.Equal(FocusState.Unfocused, first.FocusState);
			Assert.Equal(new[] { "got2" }, log);

			Assert.True(first.Focus(FocusState.Keyboard));
			Assert.Equal(FocusState.Keyboard, first.FocusState);
			Assert.Equal(FocusState.Unfocused, second.FocusState);
			Assert.Equal(new[] { "got2", "lost2", "got1" }, log);
			window.Close();
		});
	}

	[Fact]
	public void Tab_navigation_inside_the_label_is_reported_as_keyboard_focus()
	{
		Run(() =>
		{
			var (block, first, second, window) = Show();
			Assert.True(first.Focus(FocusState.Programmatic));
			var peer = (WpfC.TextBlock)block.Peer;
			// What Tab does inside the label (the key itself is never injected), then the idle refresh the key queues.
			Assert.True(peer.Widget.ChildFocus(Gtk.DirectionType.TabForward));
			peer.QueueLinkFocusRefresh();
			Assert.True(Pump(() => second.FocusState == FocusState.Keyboard));
			Assert.Equal(FocusState.Unfocused, first.FocusState);
			window.Close();
		});
	}

	[Fact]
	public void Rebuilding_the_inlines_under_a_focused_link_raises_no_focus_events()
	{
		Run(() =>
		{
			var (block, first, second, window) = Show();
			Assert.True(second.Focus(FocusState.Programmatic));
			var log = new List<string>();
			second.GotFocus += (s, e) => log.Add("got");
			second.LostFocus += (s, e) => log.Add("lost");
			var run = new Run { Text = "tail" };
			block.Inlines.Add(run);
			run.Text = "changed";
			((WpfC.TextBlock)block.Peer).QueueLinkFocusRefresh();
			Assert.True(Pump(() => block.ActualWidth > 0));
			Assert.True(log.Count == 0, string.Join(",", log) + " state " + second.FocusState);
			Assert.Equal(FocusState.Programmatic, second.FocusState);
			window.Close();
		});
	}

	[Fact]
	public void Moving_focus_to_a_text_box_loses_the_link_focus()
	{
		Run(() =>
		{
			var block = new TextBlock { FontSize = 20 };
			var link = Link("https://a.example/", "link");
			block.Inlines.Add(link);
			var box = new TextBox { Text = "b" };
			var panel = new StackPanel();
			panel.Children.Add(block);
			panel.Children.Add(box);
			var window = new Window { NoActivate = true, Content = panel };
			window.Activate();
			Assert.True(Pump(() => block.ActualWidth > 0 && box.ActualWidth > 0));
			int lost = 0;
			link.LostFocus += (s, e) => lost++;
			Assert.True(link.Focus(FocusState.Programmatic));
			Assert.True(box.Focus(FocusState.Programmatic));
			Assert.True(Pump(() => link.FocusState == FocusState.Unfocused));
			Assert.Equal(1, lost);
			window.Close();
		});
	}

	[Fact]
	public void A_block_without_tab_stop_links_leaves_the_tab_order_but_still_takes_Focus()
	{
		Run(() =>
		{
			var (block, first, second, window) = Show();
			var widget = ((WpfC.TextBlock)block.Peer).Widget;
			Assert.True(widget.Focusable);
			first.IsTabStop = false;
			Assert.True(widget.Focusable);
			second.IsTabStop = false;
			Assert.False(widget.Focusable);
			Assert.True(second.Focus(FocusState.Programmatic));
			Assert.Equal(FocusState.Programmatic, second.FocusState);
			second.IsTabStop = true;
			Assert.True(widget.Focusable);
			window.Close();
		});
	}

	[Fact]
	public void A_link_in_a_RichTextBlock_takes_focus()
	{
		Run(() =>
		{
			var rich = new RichTextBlock { FontSize = 20, HorizontalAlignment = HorizontalAlignment.Left };
			var one = new Paragraph();
			one.Inlines.Add(new Run { Text = "intro" });
			var two = new Paragraph();
			var link = Link("https://c.example/", "target");
			two.Inlines.Add(link);
			rich.Blocks.Add(one);
			rich.Blocks.Add(two);
			var window = new Window { NoActivate = true, Content = rich };
			window.Activate();
			Assert.True(Pump(() => rich.ActualWidth > 0));
			Assert.True(link.Focus(FocusState.Keyboard));
			Assert.Equal(FocusState.Keyboard, link.FocusState);
			window.Close();
		});
	}
}
