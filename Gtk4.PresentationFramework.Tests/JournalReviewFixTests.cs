using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Navigation;
using Xunit;

[assembly: GtkFormsXamlRegistration("DupFolderA/SamePage.xaml", typeof(Gtk4.PresentationFramework.Tests.JournalReviewFixTests.PageA))]
[assembly: GtkFormsXamlRegistration("DupFolderB/SamePage.xaml", typeof(Gtk4.PresentationFramework.Tests.JournalReviewFixTests.PageB))]
[assembly: GtkFormsXamlRegistration("DupFolderA/OnlyOnce.xaml", typeof(Gtk4.PresentationFramework.Tests.JournalReviewFixTests.PageA))]

namespace Gtk4.PresentationFramework.Tests;

/// <summary>Review fixes of the navigation journal: kept instances, AddBackEntry, same-page Navigated, leaf lookup.</summary>
public class JournalReviewFixTests
{
	public sealed class PageA : Page
	{
		protected override Gtk.Widget CreateWidget() => throw new NotSupportedException("pure test");
	}

	public sealed class PageB : Page
	{
		protected override Gtk.Widget CreateWidget() => throw new NotSupportedException("pure test");
	}

	sealed class SameInstanceResolver : IContentResolver
	{
		public int Created;
		public object? Resolve(Uri uri) => new PageA { Tag = ++Created };
	}

	sealed class State : CustomContentState
	{
		public override void Replay(NavigationService navigationService, NavigationMode mode)
		{
		}
	}

	[Fact]
	public void A_URI_page_without_KeepAlive_keeps_its_instance_and_so_its_state_on_Back()
	{
		var resolver = new SameInstanceResolver();
		var svc = new NavigationService { Resolver = resolver };
		svc.Navigate(new Uri("a.xaml", UriKind.Relative));
		var first = (PageA)svc.Content!;
		first.Tag = "typed text";
		svc.Navigate(new Uri("b.xaml", UriKind.Relative));
		svc.GoBack();
		Assert.Same(first, svc.Content);
		Assert.Equal("typed text", first.Tag);
		Assert.Equal(2, resolver.Created);
	}

	[Fact]
	public void AddBackEntry_after_Back_discards_the_forward_stack()
	{
		var svc = new NavigationService();
		svc.Navigate(new PageA());
		svc.Navigate(new PageB());
		svc.GoBack();
		Assert.True(svc.CanGoForward);
		svc.AddBackEntry(new State());
		Assert.False(svc.CanGoForward);
		Assert.Empty(svc.ForwardStack);
		Assert.True(svc.CanGoBack);
	}

	[Fact]
	public void Replaying_a_state_on_the_same_page_raises_Navigated_then_LoadCompleted_with_the_current_page()
	{
		var svc = new NavigationService();
		var page = new PageA();
		svc.Navigate(page);
		svc.AddBackEntry(new State());
		var order = new System.Collections.Generic.List<string>();
		svc.Navigated += (_, e) => order.Add("Navigated:" + ReferenceEquals(e.Content, page));
		svc.LoadCompleted += (_, e) => order.Add("LoadCompleted:" + ReferenceEquals(e.Content, page));
		svc.GoBack();
		Assert.Equal(new[] { "Navigated:True", "LoadCompleted:True" }, order);
	}

	[Fact]
	public void A_leaf_name_registered_in_two_folders_is_not_guessed_but_a_unique_one_resolves()
	{
		Assert.Null(GtkFormsXamlRegistry.TryCreateByLeaf(new Uri("Sub/SamePage.xaml", UriKind.Relative)));
		Assert.IsType<PageA>(GtkFormsXamlRegistry.TryCreateByLeaf(new Uri("Sub/OnlyOnce.xaml", UriKind.Relative)));
	}
}
