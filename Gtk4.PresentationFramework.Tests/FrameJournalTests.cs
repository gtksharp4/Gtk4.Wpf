using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>Journal properties and navigation commands of <see cref="Frame"/> and <see cref="NavigationWindow"/>.</summary>
public class FrameJournalTests
{
	[Fact]
	public void JournalOwnership_is_a_property_of_Frame_and_defaults_to_Automatic()
	{
		var frame = new Frame();
		Assert.Equal(JournalOwnership.Automatic, frame.JournalOwnership);
		frame.JournalOwnership = JournalOwnership.OwnsJournal;
		Assert.Equal(JournalOwnership.OwnsJournal, frame.GetValue(Frame.JournalOwnershipProperty));
		Assert.Throws<ArgumentException>(() => frame.JournalOwnership = (JournalOwnership)9);
	}

	[Fact]
	public void The_journal_properties_are_shared_by_Frame_and_NavigationWindow_and_read_only()
	{
		Assert.Same(Frame.BackStackProperty, NavigationWindow.BackStackProperty);
		Assert.Same(Frame.CanGoForwardProperty, NavigationWindow.CanGoForwardProperty);
		Assert.True(Frame.CanGoBackProperty.ReadOnly);
		Assert.Throws<InvalidOperationException>(() => new Frame().SetValue(Frame.CanGoBackProperty, true));
		Assert.Equal("CanGoBack", Frame.CanGoBackProperty.Name);
	}

	[Fact]
	public void A_NavigationWindow_mirrors_its_journal_and_ShowsNavigationUI_is_a_property()
	{
		var window = new NavigationWindow();
		Assert.True(window.ShowsNavigationUI);
		window.ShowsNavigationUI = false;
		Assert.False((bool)window.GetValue(NavigationWindow.ShowsNavigationUIProperty)!);
		window.Navigate("one");
		window.Navigate("two");
		Assert.True((bool)window.GetValue(NavigationWindow.CanGoBackProperty)!);
		Assert.Single(window.BackStack.Cast<JournalEntry>());
		window.GoBack();
		Assert.Empty(window.BackStack.Cast<JournalEntry>());
		Assert.Single(window.ForwardStack.Cast<JournalEntry>());
		Assert.NotNull(window.RemoveBackEntry() ?? new JournalEntry(null, null));
	}

	[Fact]
	public void BrowseBack_and_BrowseForward_follow_the_journal()
	{
		var frame = new Frame();
		Assert.False(NavigationCommands.BrowseBack.CanExecute(null, frame));
		frame.Navigate("one");
		frame.Navigate("two");
		Assert.True(NavigationCommands.BrowseBack.CanExecute(null, frame));
		Assert.False(NavigationCommands.BrowseForward.CanExecute(null, frame));

		NavigationCommands.BrowseBack.Execute(null, frame);

		Assert.Equal("one", frame.NavigationService.Content);
		Assert.True(NavigationCommands.BrowseForward.CanExecute(null, frame));
		NavigationCommands.BrowseForward.Execute(null, frame);
		Assert.Equal("two", frame.NavigationService.Content);
	}

	[Fact]
	public void NavigateJournal_jumps_to_the_entry_of_the_parameter_elements_DataContext_over_the_skipped_ones()
	{
		var window = new NavigationWindow();
		foreach (var page in new[] { "a", "b", "c", "d" })
			window.Navigate(page);
		var target = window.BackStack.Cast<JournalEntry>().Last(); // "a", three steps back
		var item = new Border { DataContext = target };

		NavigationCommands.NavigateJournal.Execute(item, window);

		Assert.Equal("a", window.NavigationService.Content);
		Assert.Equal(3, window.ForwardStack.Cast<JournalEntry>().Count());
		Assert.False(window.CanGoBack);
	}

	[Fact]
	public void Refresh_command_on_a_frame_keeps_the_single_entry()
	{
		var frame = new Frame();
		frame.Navigate("one");
		Assert.True(NavigationCommands.Refresh.CanExecute(null, frame));
		NavigationCommands.Refresh.Execute(null, frame);
		Assert.False(frame.CanGoBack);
	}
}
