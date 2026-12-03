using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The item a page declares with IsSelected="True" raises SelectionChanged once the page is loaded.</summary>
public class NavigationViewDeclaredSelectionTests : GtkTestBase
{
	[Fact]
	public void A_declared_selection_is_the_SelectedItem_at_once_but_raises_SelectionChanged_when_loaded()
	{
		Run(() =>
		{
			var nav = new NavigationView { Content = new Frame() };
			int calls = 0;
			NavigationViewSelectionChangedEventArgs? args = null;
			nav.SelectionChanged += (s, e) => { calls++; args = e; };
			var home = new NavigationViewItem { Content = "Home", Tag = "home", IsSelected = true };
			nav.MenuItems.Add(home);
			nav.MenuItems.Add(new NavigationViewItem { Content = "About", Tag = "about" });

			Assert.Equal(0, calls);
			Assert.Same(home, nav.SelectedItem);

			var window = new Window { NoActivate = true, Content = nav };
			try
			{
				window.Activate();
				Assert.True(Pump(() => calls > 0), "SelectionChanged was not raised after loading.");
				Assert.Equal(1, calls);
				Assert.Same(home, args!.SelectedItem);
				Assert.False(args.IsSettingsSelected);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void A_selection_made_after_loading_still_raises_SelectionChanged_at_once()
	{
		Run(() =>
		{
			var nav = new NavigationView { Content = new Frame() };
			var home = new NavigationViewItem { Content = "Home", Tag = "home" };
			var about = new NavigationViewItem { Content = "About", Tag = "about" };
			nav.MenuItems.Add(home);
			nav.MenuItems.Add(about);
			var window = new Window { NoActivate = true, Content = nav };
			try
			{
				window.Activate();
				Assert.True(Pump(() => nav.IsLoaded));
				int calls = 0;
				nav.SelectionChanged += (s, e) => calls++;
				nav.SelectedItem = about;
				Assert.Equal(1, calls);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void A_selection_made_before_loading_drops_the_held_back_declared_selection_event()
	{
		Run(() =>
		{
			var nav = new NavigationView { Content = new Frame() };
			var home = new NavigationViewItem { Content = "Home", IsSelected = true };
			var other = new NavigationViewItem { Content = "Other" };
			nav.MenuItems.Add(home);
			nav.MenuItems.Add(other);
			var seen = new System.Collections.Generic.List<object?>();
			nav.SelectionChanged += (s, e) => seen.Add(e.SelectedItem);
			nav.SelectedItem = other;
			var window = new Window { NoActivate = true, Content = nav };
			try
			{
				window.Activate();
				Assert.True(Pump(() => nav.IsLoaded));
				Pump(() => false, 300);
				Assert.Equal(new object?[] { other }, seen);
				Assert.Same(other, nav.SelectedItem);
			}
			finally { window.Close(); }
		});
	}
}
