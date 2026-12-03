using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Members the corpus projects use: TextBox.InputScope, AllowFocusOnInteraction, AutomationProperties.HeadingLevel.</summary>
public class CorpusMemberTests : GtkTestBase
{
	[Fact]
	public void TextBox_InputScope_holds_its_names()
	{
		Run(() =>
		{
			var box = new TextBox();
			Assert.Null(box.InputScope);
			var scope = new InputScope();
			scope.Names.Add(new InputScopeName(InputScopeNameValue.Number));
			scope.Names.Add(new InputScopeName { NameValue = InputScopeNameValue.Url });
			box.InputScope = scope;
			Assert.Same(scope, box.InputScope);
			Assert.Equal(new[] { InputScopeNameValue.Number, InputScopeNameValue.Url },
				System.Linq.Enumerable.Select(box.InputScope.Names, n => n.NameValue));
			Assert.Equal(InputScopeNameValue.Default, new InputScopeName().NameValue);
			Assert.Equal(63, (int)InputScopeNameValue.NumericPassword);
		});
	}

	[Fact]
	public void AllowFocusOnInteraction_defaults_to_true_and_reaches_the_widget_before_and_after_it_exists()
	{
		Run(() =>
		{
			var before = new StackPanel { AllowFocusOnInteraction = false };
			Assert.True(new StackPanel().AllowFocusOnInteraction);
			Assert.False(new StackPanel().AllowFocusWhenDisabled);
			var after = new StackPanel();
			var host = new StackPanel();
			host.Children.Add(before);
			host.Children.Add(after);
			using var harness = new LayoutHarness(host, 200, 100);
			Assert.False(before.Peer.Widget.FocusOnClick);
			Assert.True(after.Peer.Widget.FocusOnClick);
			after.AllowFocusOnInteraction = false;
			Assert.False(after.Peer.Widget.FocusOnClick);
			after.AllowFocusOnInteraction = true;
			Assert.True(after.Peer.Widget.FocusOnClick);
		});
	}

	[Fact]
	public void HeadingLevel_is_an_attached_property_the_automation_peer_reports()
	{
		Run(() =>
		{
			var text = new TextBlock { Text = "Title" };
			Assert.Equal(AutomationHeadingLevel.None, AutomationProperties.GetHeadingLevel(text));
			AutomationProperties.SetHeadingLevel(text, AutomationHeadingLevel.Level2);
			Assert.Equal(AutomationHeadingLevel.Level2, AutomationProperties.GetHeadingLevel(text));
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(text);
			Assert.Equal(AutomationHeadingLevel.Level2, peer.GetHeadingLevel());
		});
	}

	[Fact]
	public void ContentPresenter_TextWrapping_is_a_stored_property()
	{
		Run(() =>
		{
			var presenter = new ContentPresenter();
			Assert.Equal(TextWrapping.NoWrap, presenter.TextWrapping);
			presenter.TextWrapping = TextWrapping.Wrap;
			Assert.Equal(TextWrapping.Wrap, presenter.GetValue(ContentPresenter.TextWrappingProperty));
		});
	}

	[Fact]
	public void Paragraph_TextIndent_is_a_stored_property()
	{
		Run(() =>
		{
			var paragraph = new Microsoft.UI.Xaml.Documents.Paragraph();
			Assert.Equal(0.0, paragraph.TextIndent);
			paragraph.TextIndent = 12;
			Assert.Equal(12.0, paragraph.GetValue(Microsoft.UI.Xaml.Documents.Paragraph.TextIndentProperty));
		});
	}
}