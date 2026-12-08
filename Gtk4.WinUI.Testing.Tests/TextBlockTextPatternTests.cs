using System.Linq;
using System.Windows.Automation;
using Gtk4.WinUI.Testing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Xunit;
using WinUIAutomation = Microsoft.UI.Xaml.Automation;
using WinUIPatternInterface = Microsoft.UI.Xaml.Automation.Peers.PatternInterface;

namespace Gtk4.WinUI.Testing.Tests;

/// <summary>The text pattern of TextBlock and RichTextBlock peers (served by their WinUI peers, via TextAdapter).</summary>
public class TextBlockTextPatternTests : WinUIUiWindowTest<ProviderBridgeWindow>
{
	ProviderBridgeWindow Page => (ProviderBridgeWindow)App.Window;

	ITextProvider TextOf(UIElement element) =>
		Assert.IsAssignableFrom<ITextProvider>(
			FrameworkElementAutomationPeer.CreatePeerForElement(element).GetPattern(WinUIPatternInterface.Text));

	[WinUIUiFact]
	public void A_TextBlock_serves_its_text_and_its_selection_model()
	{
		TextBlock block = null!;
		App.Invoke(() =>
		{
			block = new TextBlock { Text = "alpha beta gamma", IsTextSelectionEnabled = true };
			((StackPanel)Page.Content).Children.Add(block);
		});
		App.Invoke(() =>
		{
			var text = TextOf(block);
			Assert.Equal("alpha beta gamma", text.DocumentRange.GetText(-1));
			Assert.Equal(WinUIAutomation.SupportedTextSelection.Single, text.SupportedTextSelection);
			text.DocumentRange.FindText("beta", false, false).Select();
			Assert.Equal("beta", block.SelectedText);
			Assert.Equal("beta", Assert.Single(text.GetSelection()).GetText(-1));
			block.SelectAll();
			Assert.Equal("alpha beta gamma", Assert.Single(text.GetSelection()).GetText(-1));
		});
	}

	[WinUIUiFact]
	public void A_TextBlock_without_text_selection_supports_no_selection()
	{
		TextBlock block = null!;
		App.Invoke(() =>
		{
			block = new TextBlock { Text = "alpha" };
			((StackPanel)Page.Content).Children.Add(block);
		});
		App.Invoke(() =>
		{
			var text = TextOf(block);
			Assert.Equal(WinUIAutomation.SupportedTextSelection.None, text.SupportedTextSelection);
			Assert.Empty(text.GetSelection());
			Assert.Equal("alpha", text.DocumentRange.GetText(-1));
		});
	}

	[WinUIUiFact]
	public void The_text_pattern_of_a_TextBlock_follows_a_change_of_the_text()
	{
		TextBlock block = null!;
		App.Invoke(() =>
		{
			block = new TextBlock { Text = "one" };
			((StackPanel)Page.Content).Children.Add(block);
		});
		App.Invoke(() =>
		{
			var text = TextOf(block);
			Assert.Equal("one", text.DocumentRange.GetText(-1));
			block.Text = "one two";
			Assert.Equal("one two", text.DocumentRange.GetText(-1));
		});
	}

	[WinUIUiFact]
	public void A_RichTextBlock_serves_the_text_of_its_paragraphs()
	{
		RichTextBlock block = null!;
		App.Invoke(() =>
		{
			block = new RichTextBlock();
			var p = new Paragraph();
			p.Inlines.Add(new Run { Text = "first run " });
			p.Inlines.Add(new Run { Text = "second" });
			block.Blocks.Add(p);
			((StackPanel)Page.Content).Children.Add(block);
		});
		App.Invoke(() =>
		{
			var text = TextOf(block);
			Assert.Equal("first run second", text.DocumentRange.GetText(-1).Trim());
			Assert.Equal(WinUIAutomation.SupportedTextSelection.Single, text.SupportedTextSelection);
			text.DocumentRange.FindText("second", false, false).Select();
			Assert.Equal("second", block.SelectedText);
		});
	}

	[WinUIUiFact]
	public void An_in_process_client_reads_the_text_pattern_of_a_TextBlock()
	{
		App.Invoke(() =>
			((StackPanel)Page.Content).Children.Add(new TextBlock
			{
				Text = "client text",
				Name = "ReadMe",
			}));
		var element = App.Find(By.AutomationId("ReadMe"));
		Assert.True(element.TryGetCurrentPattern(TextPattern.Pattern, out object? pattern));
		Assert.Equal("client text", ((TextPattern)pattern!).DocumentRange.GetText(-1));
	}
}
