using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Tab stays inside a modal overlay: a dialog or flyout cycles its own controls.</summary>
public class OverlayFocusTests : GtkTestBase
{
	[Fact]
	public void Tab_cycles_inside_a_ContentDialog_instead_of_reaching_the_page()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = new ContentDialog
			{
				XamlRoot = h.XamlRoot,
				Title = "Title",
				Content = new TextBlock { Text = "Body" },
				PrimaryButtonText = "Yes",
				SecondaryButtonText = "No",
				CloseButtonText = "Cancel",
			};
			var task = dialog.ShowAsync().AsTask();
			var primary = dialog.PrimaryButtonPeer!;
			var close = dialog.CloseButtonPeer!;
			Assert.Equal(WpfInput.KeyboardNavigationMode.Cycle,
				WpfInput.KeyboardNavigation.GetTabNavigation(dialog.CardPeer!));
			Assert.True(close.Focus());
			Assert.True(close.MoveFocus(new WpfInput.TraversalRequest(WpfInput.FocusNavigationDirection.Next)));
			Assert.Same(primary, WpfInput.Keyboard.FocusedElement);
			Assert.True(primary.MoveFocus(new WpfInput.TraversalRequest(WpfInput.FocusNavigationDirection.Previous)));
			Assert.Same(close, WpfInput.Keyboard.FocusedElement);
			dialog.Hide();
			Assert.True(task.IsCompleted);
		});
	}

	[Fact]
	public void A_light_dismiss_flyout_cycles_Tab_inside_its_card()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new Flyout { Content = new Border { Width = 50, Height = 20 } };
			flyout.ShowAt(h.Target);
			Assert.Equal(WpfInput.KeyboardNavigationMode.Cycle,
				WpfInput.KeyboardNavigation.GetTabNavigation(flyout.Surface!.Card!));
			flyout.Hide();
		});
	}
}
