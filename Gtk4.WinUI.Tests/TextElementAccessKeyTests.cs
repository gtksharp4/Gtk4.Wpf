using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>The access keys of text elements: shown, narrowed and invoked with those of the elements, a link clicks.</summary>
public class TextElementAccessKeyTests : GtkTestBase
{
	static void Press(UIElement root, WpfInput.Key key, WpfInput.ModifierKeys modifiers = WpfInput.ModifierKeys.None)
	{
		try
		{
			root.Peer.RaiseKeyDownForTest(key, modifiers);
		}
		finally
		{
			WpfInput.Keyboard.Modifiers = WpfInput.ModifierKeys.None;
			WpfInput.Keyboard.SetKeyUp(key);
		}
	}

	static void TapAlt(UIElement root)
	{
		Press(root, WpfInput.Key.LeftAlt, WpfInput.ModifierKeys.Alt);
		root.Peer.RaiseKeyUpForTest(WpfInput.Key.LeftAlt);
	}

	static void Reset()
	{
		AccessKeyManager.ExitDisplayMode();
		AccessKeyManager.AreKeyTipsEnabled = true;
	}

	static void Track(TextElement element, string name, List<string> log)
	{
		element.AccessKeyDisplayRequested += (s, e) => log.Add(name + ":show:" + e.PressedKeys);
		element.AccessKeyDisplayDismissed += (s, e) => log.Add(name + ":hide");
		element.AccessKeyInvoked += (s, e) => log.Add(name + ":invoked");
	}

	[Fact]
	public void Defaults_follow_WinUI()
	{
		Run(() =>
		{
			var run = new Run();
			Assert.Equal(string.Empty, run.AccessKey);
			Assert.False(run.IsAccessKeyScope);
			Assert.True(run.ExitDisplayModeOnAccessKeyInvoked);
			Assert.Equal(KeyTipPlacementMode.Auto, run.KeyTipPlacementMode);
			Assert.Equal(0.0, run.KeyTipHorizontalOffset);
			Assert.Equal(0.0, run.KeyTipVerticalOffset);
			Assert.Null(run.AccessKeyScopeOwner);
		});
	}

	[Fact]
	public void A_hyperlink_with_an_access_key_is_shown_in_display_mode_and_clicked_when_typed()
	{
		Run(() =>
		{
			try
			{
				var log = new List<string>();
				var link = new Hyperlink { AccessKey = "L" };
				link.Inlines.Add(new Run { Text = "more" });
				Track(link, "link", log);
				link.Click += (s, e) => log.Add("link:click");
				var text = new TextBlock();
				text.Inlines.Add(new Run { Text = "see " });
				text.Inlines.Add(link);
				var root = new StackPanel();
				root.Children.Add(text);
				var window = new Window { NoActivate = true, Content = root };

				TapAlt(root);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Equal(new[] { "link:show:" }, log);
				log.Clear();
				Press(root, WpfInput.Key.L);
				Assert.Equal(new[] { "link:invoked", "link:click", "link:hide" }, log);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
				window.Close();
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void A_handled_AccessKeyInvoked_skips_the_click()
	{
		Run(() =>
		{
			try
			{
				var clicks = 0;
				var link = new Hyperlink { AccessKey = "H" };
				link.AccessKeyInvoked += (s, e) => e.Handled = true;
				link.Click += (s, e) => clicks++;
				var text = new TextBlock();
				text.Inlines.Add(link);
				var window = new Window { NoActivate = true, Content = text };
				Press(text, WpfInput.Key.H, WpfInput.ModifierKeys.Alt);
				Assert.Equal(0, clicks);
				window.Close();
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void Alt_with_the_key_invokes_a_link_nested_in_a_span_of_a_RichTextBlock_and_other_elements_only_raise_the_event()
	{
		Run(() =>
		{
			try
			{
				var log = new List<string>();
				var link = new Hyperlink { AccessKey = "N" };
				link.Click += (s, e) => log.Add("click");
				var bold = new Bold { AccessKey = "B" };
				Track(bold, "bold", log);
				bold.Inlines.Add(link);
				var paragraph = new Paragraph();
				paragraph.Inlines.Add(bold);
				var rich = new RichTextBlock();
				rich.Blocks.Add(paragraph);
				var window = new Window { NoActivate = true, Content = rich };

				Press(rich, WpfInput.Key.B, WpfInput.ModifierKeys.Alt);
				Assert.Equal(new[] { "bold:show:", "bold:invoked", "bold:hide" }, log);
				log.Clear();
				Press(rich, WpfInput.Key.N, WpfInput.ModifierKeys.Alt);
				Assert.Contains("click", log);
				Assert.DoesNotContain("bold:invoked", log);
				window.Close();
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void Typed_characters_narrow_the_text_elements_with_the_others_and_a_scope_element_enters_its_scope()
	{
		Run(() =>
		{
			try
			{
				var log = new List<string>();
				var ab = new Run { Text = "ab", AccessKey = "AB" };
				var ac = new Run { Text = "ac", AccessKey = "AC" };
				var scope = new Span { AccessKey = "S", IsAccessKeyScope = true, ExitDisplayModeOnAccessKeyInvoked = false };
				var inner = new Run { Text = "in", AccessKey = "X" };
				scope.Inlines.Add(inner);
				Track(ab, "ab", log);
				Track(ac, "ac", log);
				Track(scope, "scope", log);
				Track(inner, "inner", log);
				var text = new TextBlock();
				text.Inlines.Add(ab);
				text.Inlines.Add(ac);
				text.Inlines.Add(scope);
				var window = new Window { NoActivate = true, Content = text };

				TapAlt(text);
				Assert.Equal(new[] { "ab:show:", "ac:show:", "scope:show:" }, log);
				log.Clear();
				Press(text, WpfInput.Key.A);
				Assert.Equal(new[] { "scope:hide", "ab:show:A", "ac:show:A" }, log);
				log.Clear();
				Press(text, WpfInput.Key.C);
				Assert.Equal(new[] { "ac:invoked", "ab:hide", "ac:hide" }, log);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);

				log.Clear();
				TapAlt(text);
				log.Clear();
				Press(text, WpfInput.Key.S);
				// The scope is entered: only its member is shown now.
				Assert.Contains("scope:invoked", log);
				Assert.Contains("inner:show:", log);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				window.Close();
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void Setting_an_access_key_does_not_rebuild_the_inlines()
	{
		Run(() =>
		{
			var link = new Hyperlink();
			link.Inlines.Add(new Run { Text = "x" });
			var text = new TextBlock();
			text.Inlines.Add(link);
			var paragraph = new Paragraph();
			paragraph.Inlines.Add(new Run { Text = "y" });
			var rich = new RichTextBlock();
			rich.Blocks.Add(paragraph);
			var panel = new StackPanel();
			panel.Children.Add(text);
			panel.Children.Add(rich);
			var window = new Window { NoActivate = true, Content = panel };

			int inlineRebuilds = 0;
			var inlineOwner = link.Owner;
			link.Owner = () =>
			{
				inlineRebuilds++;
				inlineOwner?.Invoke();
			};
			int hostRebuilds = 0;
			var host = paragraph.Host;
			paragraph.Host = () =>
			{
				hostRebuilds++;
				host?.Invoke();
			};

			link.AccessKey = "Q";
			link.IsAccessKeyScope = true;
			link.KeyTipPlacementMode = KeyTipPlacementMode.Top;
			paragraph.AccessKey = "P";
			paragraph.IsAccessKeyScope = true;
			paragraph.KeyTipPlacementMode = KeyTipPlacementMode.Top;
			Assert.Equal(0, inlineRebuilds);
			Assert.Equal(0, hostRebuilds);

			// The same hooks do rebuild for a member the text control draws.
			link.FontSize = 20;
			paragraph.FontSize = 20;
			Assert.True(inlineRebuilds > 0);
			Assert.True(hostRebuilds > 0);
			window.Close();
		});
	}

	[Fact]
	public void A_text_element_with_a_scope_owner_is_shown_only_inside_that_scope()
	{
		Run(() =>
		{
			try
			{
				var log = new List<string>();
				var owner = new Button { Content = "o", AccessKey = "O", IsAccessKeyScope = true,
					ExitDisplayModeOnAccessKeyInvoked = false };
				var run = new Run { Text = "r", AccessKey = "R", AccessKeyScopeOwner = owner };
				Track(run, "run", log);
				var text = new TextBlock();
				text.Inlines.Add(run);
				var panel = new StackPanel();
				panel.Children.Add(owner);
				panel.Children.Add(text);
				var window = new Window { NoActivate = true, Content = panel };

				TapAlt(panel);
				Assert.DoesNotContain("run:show:", log);
				Press(panel, WpfInput.Key.O);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Contains("run:show:", log);
				window.Close();
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void An_element_whose_scope_owner_is_a_text_element_is_shown_only_inside_that_scope()
	{
		Run(() =>
		{
			try
			{
				var shown = new List<string>();
				var span = new Span { AccessKey = "S", IsAccessKeyScope = true, ExitDisplayModeOnAccessKeyInvoked = false };
				span.Inlines.Add(new Run { Text = "s" });
				var text = new TextBlock();
				text.Inlines.Add(span);
				var button = new Button { Content = "b", AccessKey = "B", AccessKeyScopeOwner = span };
				button.AccessKeyDisplayRequested += (s, e) => shown.Add("button");
				var panel = new StackPanel();
				panel.Children.Add(text);
				panel.Children.Add(button);
				var window = new Window { NoActivate = true, Content = panel };

				TapAlt(panel);
				Assert.DoesNotContain("button", shown);
				Press(panel, WpfInput.Key.S);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Contains("button", shown);
				window.Close();
			}
			finally
			{
				Reset();
			}
		});
	}
}
