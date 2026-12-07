using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using global::Windows.UI.Text;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class TextElementMembersTests : GtkTestBase
{
	[Fact]
	public void Run_with_character_spacing_is_wider_than_without()
	{
		Run(() =>
		{
			var plain = new TextBlock { FontSize = 20, HorizontalAlignment = HorizontalAlignment.Left };
			plain.Inlines.Add(new Run { Text = "WWWWWWWWWW" });
			var spaced = new TextBlock { FontSize = 20, HorizontalAlignment = HorizontalAlignment.Left };
			spaced.Inlines.Add(new Run { Text = "WWWWWWWWWW", CharacterSpacing = 500 });
			var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
			panel.Children.Add(plain);
			panel.Children.Add(spaced);
			var window = new Window { NoActivate = true, Content = panel };
			window.Activate();
			Assert.True(Pump(() => plain.ActualWidth > 0 && spaced.ActualWidth > 0));
			Assert.InRange(spaced.ActualWidth - plain.ActualWidth, 89, 101);
			window.Close();
		});
	}

	[Fact]
	public void Defaults_and_stored_values_of_the_text_element_members()
	{
		Run(() =>
		{
			var run = new Run { Language = "de-DE", FontStretch = FontStretch.Expanded, FlowDirection = FlowDirection.RightToLeft };
			Assert.Equal("de-DE", run.Language);
			Assert.Equal(FontStretch.Expanded, run.FontStretch);
			Assert.Equal(FlowDirection.RightToLeft, run.FlowDirection);
			Assert.True(run.IsTextScaleFactorEnabled);
			Assert.True(run.AllowFocusOnInteraction);
			Assert.Equal(string.Empty, run.Name);
			Assert.Null(run.XamlRoot);
			Assert.Null(run.FindName("x"));
		});
	}

	[Fact]
	public void Element_in_a_block_finds_names_and_the_xaml_root()
	{
		Run(() =>
		{
			var block = new TextBlock { Name = "host" };
			var run = new Run { Text = "a" };
			block.Inlines.Add(run);
			var window = new Window { NoActivate = true, Content = block };
			window.Activate();
			Assert.True(Pump(() => block.XamlRoot != null));
			Assert.Same(block.XamlRoot, run.XamlRoot);
			window.Close();
		});
	}

	[Fact]
	public void Block_alignment_properties_are_one_setting()
	{
		var paragraph = new Paragraph { HorizontalTextAlignment = TextAlignment.Center };
		Assert.Equal(TextAlignment.Center, paragraph.TextAlignment);
		paragraph.TextAlignment = TextAlignment.Right;
		Assert.Equal(TextAlignment.Right, paragraph.HorizontalTextAlignment);
		paragraph.Margin = new Thickness(1, 2, 3, 4);
		paragraph.LineHeight = 30;
		Assert.Equal(new Thickness(1, 2, 3, 4), paragraph.Margin);
		Assert.Equal(30, paragraph.LineHeight);
	}

	[Fact]
	public void PasswordBox_members_are_stored_and_SelectAll_does_not_throw()
	{
		Run(() =>
		{
			var box = new PasswordBox { Password = "secret", Description = "d", TextReadingOrder = TextReadingOrder.DetectFromContent };
			Assert.Equal("d", box.Description);
			Assert.Equal(TextReadingOrder.DetectFromContent, box.TextReadingOrder);
			box.SelectAll();
			Assert.False(box.PreventKeyboardDisplayOnProgrammaticFocus);
		});
	}

	[Fact]
	public void TextBlock_highlighter_splits_the_text_and_keeps_it()
	{
		Run(() =>
		{
			var block = new TextBlock { Text = "hello world" };
			var highlighter = new TextHighlighter { Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 255, 0, 0)) };
			highlighter.Ranges.Add(new TextRange(0, 5));
			block.TextHighlighters.Add(highlighter);
			Assert.Equal("hello world", block.Text);
			Assert.Single(block.TextHighlighters);
			block.TextHighlighters.Clear();
			Assert.Equal("hello world", block.Text);
		});
	}
}
