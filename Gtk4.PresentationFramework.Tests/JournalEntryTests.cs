using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Navigation;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>Pure tests for the WPF journal model of <see cref="NavigationService"/>: entries, stacks, custom state.</summary>
public class JournalEntryTests
{
	sealed class TestPage : Page
	{
		protected override Gtk.Widget CreateWidget() => throw new NotSupportedException("pure test");
	}

	sealed class StatefulPage : Page, IProvideCustomContentState
	{
		public int Step;
		public CustomContentState? GetContentState() => new StepState(Step);
	}

	sealed class StepState : CustomContentState
	{
		public readonly int Step;
		public static readonly List<string> Replays = new List<string>();
		public StepState(int step) => Step = step;
		public override string? JournalEntryName => "Step " + Step;

		public override void Replay(NavigationService navigationService, NavigationMode mode) =>
			Replays.Add(Step + ":" + mode);
	}

	sealed class FreshResolver : IContentResolver
	{
		public int Created;
		public object? Resolve(Uri uri) => new TestPage { Title = uri.OriginalString + "#" + ++Created };
	}

	static string[] Names(System.Collections.IEnumerable stack) =>
		stack.Cast<JournalEntry>().Select(e => e.Name).ToArray();

	[Fact]
	public void BackStack_lists_the_most_recent_entry_first_and_ForwardStack_the_next_one_first()
	{
		var svc = new NavigationService();
		svc.Navigate(new TestPage { Title = "A" });
		svc.Navigate(new TestPage { Title = "B" });
		svc.Navigate(new TestPage { Title = "C" });
		Assert.Equal(new[] { "B", "A" }, Names(svc.BackStack));
		svc.GoBack();
		svc.GoBack();
		Assert.Empty(svc.BackStack);
		Assert.Equal(new[] { "B", "C" }, Names(svc.ForwardStack));
	}

	[Fact]
	public void An_entry_is_named_by_JournalEntry_Name_then_Page_Title_then_the_URI()
	{
		var svc = new NavigationService();
		svc.Resolver = new FreshResolver();
		var named = new TestPage { Title = "Title" };
		JournalEntry.SetName(named, "Explicit");
		svc.Navigate(named);
		svc.Navigate(new TestPage { Title = "Only a title" });
		svc.Navigate(new Uri("b.xaml", UriKind.Relative));
		svc.Navigate(new Uri("c.xaml", UriKind.Relative));
		// c is current; b has no explicit name or title set at the time it left, so it falls back to its title.
		Assert.Equal(new[] { "b.xaml#1", "Only a title", "Explicit" }, Names(svc.BackStack));
	}

	[Fact]
	public void An_entry_without_a_title_is_named_by_its_URI()
	{
		var svc = new NavigationService();
		svc.RegisterContent(new Uri("p.xaml", UriKind.Relative), new TestPage());
		svc.Navigate(new Uri("p.xaml", UriKind.Relative));
		svc.Navigate("next");
		Assert.Equal(new[] { "p.xaml" }, Names(svc.BackStack));
	}

	[Fact]
	public void RemoveBackEntry_drops_the_most_recent_back_entry_and_is_null_on_an_empty_stack()
	{
		var svc = new NavigationService();
		Assert.Null(svc.RemoveBackEntry());
		svc.Navigate(new TestPage { Title = "A" });
		Assert.Null(svc.RemoveBackEntry());
		svc.Navigate(new TestPage { Title = "B" });
		svc.Navigate(new TestPage { Title = "C" });
		var removed = svc.RemoveBackEntry();
		Assert.Equal("B", removed!.Name);
		Assert.Equal(new[] { "A" }, Names(svc.BackStack));
		Assert.True(svc.CanGoBack);
		svc.GoBack();
		Assert.Equal("A", ((TestPage)svc.Content!).Title);
	}

	[Fact]
	public void AddBackEntry_requires_content_and_a_state()
	{
		var svc = new NavigationService();
		Assert.Throws<ArgumentNullException>(() => svc.AddBackEntry(null!));
		Assert.Throws<InvalidOperationException>(() => svc.AddBackEntry(new StepState(1)));
	}

	[Fact]
	public void AddBackEntry_journals_the_current_page_and_GoBack_replays_the_state_in_place()
	{
		StepState.Replays.Clear();
		var svc = new NavigationService();
		var page = new StatefulPage();
		svc.Navigate(page);
		svc.AddBackEntry(new StepState(7));
		Assert.True(svc.CanGoBack);
		Assert.Equal(new[] { "Step 7" }, Names(svc.BackStack));
		var navigated = 0;
		svc.Navigated += (_, _) => navigated++;

		svc.GoBack();

		Assert.Same(page, svc.Content);
		Assert.Equal(new[] { "7:Back" }, StepState.Replays);
		Assert.Equal(0, navigated); // same page: replayed, not reloaded
		Assert.False(svc.CanGoBack);
		Assert.True(svc.CanGoForward);
	}

	[Fact]
	public void Content_that_provides_custom_state_has_it_stored_when_navigated_away_and_replayed_on_return()
	{
		StepState.Replays.Clear();
		var svc = new NavigationService();
		var first = new StatefulPage { Step = 3 };
		svc.Navigate(first);
		svc.Navigate(new TestPage { Title = "Other" });
		Assert.Equal(new[] { "Step 3" }, Names(svc.BackStack));
		Assert.IsType<StepState>(svc.BackStack.Cast<JournalEntry>().Single().CustomContentState);

		svc.GoBack();

		Assert.Same(first, svc.Content);
		Assert.Equal(new[] { "3:Back" }, StepState.Replays);
	}

	[Fact]
	public void The_CanGoBack_and_CanGoForward_properties_of_a_Frame_follow_the_journal_and_notify()
	{
		var frame = new Frame();
		var probe = new TestPage();
		BindingOperations.SetBinding(probe, Page.KeepAliveProperty, new Binding(nameof(Frame.CanGoBack)) { Source = frame });
		Assert.False(frame.CanGoBack);
		frame.Navigate("one");
		Assert.False(frame.CanGoBack);
		frame.Navigate("two");
		Assert.True(frame.CanGoBack);
		Assert.True(probe.KeepAlive);
		Assert.True((bool)frame.GetValue(Frame.CanGoBackProperty)!);
		frame.GoBack();
		Assert.False(probe.KeepAlive);
		Assert.True((bool)frame.GetValue(Frame.CanGoForwardProperty)!);
		Assert.Single(frame.ForwardStack.Cast<JournalEntry>());
	}

	[Fact]
	public void A_URI_page_without_KeepAlive_is_created_again_on_Back_and_one_with_KeepAlive_is_not()
	{
		var resolver = new FreshResolver();
		var svc = new NavigationService { Resolver = resolver };
		svc.Navigate(new Uri("a.xaml", UriKind.Relative));
		var first = svc.Content;
		svc.Navigate(new Uri("b.xaml", UriKind.Relative));
		svc.GoBack();
		Assert.NotSame(first, svc.Content);
		Assert.Equal(3, resolver.Created);

		var alive = new NavigationService { Resolver = new FreshResolver() };
		alive.Navigate(new Uri("a.xaml", UriKind.Relative));
		var keep = (TestPage)alive.Content!;
		keep.KeepAlive = true;
		alive.Navigate(new Uri("b.xaml", UriKind.Relative));
		alive.GoBack();
		Assert.Same(keep, alive.Content);
	}

	[Fact]
	public void KeepAlive_is_the_attached_property_of_JournalEntry()
	{
		Assert.Same(JournalEntry.KeepAliveProperty, Page.KeepAliveProperty);
		var page = new TestPage();
		JournalEntry.SetKeepAlive(page, true);
		Assert.True(page.KeepAlive);
		Assert.Throws<ArgumentNullException>(() => JournalEntry.SetName(null!, "x"));
	}

	[Fact]
	public void The_unified_view_lists_forward_current_then_back_with_positions()
	{
		var svc = new NavigationService();
		foreach (var title in new[] { "A", "B", "C", "D" })
			svc.Navigate(new TestPage { Title = title });
		svc.GoBack();
		svc.GoBack();

		var converter = new JournalEntryUnifiedViewConverter();
		var view = ((IEnumerable<object?>)converter.Convert(
			new object?[] { svc.BackStack, svc.ForwardStack }, typeof(object), null!, CultureInfo.InvariantCulture)!)
			.Cast<DependencyObject>().ToList();

		Assert.Equal(new[] { "D", "C", "Current Page", "A" }, view.Select(JournalEntry.GetName).ToArray());
		Assert.Equal(
			new[] { JournalEntryPosition.Forward, JournalEntryPosition.Forward, JournalEntryPosition.Current,
				JournalEntryPosition.Back },
			view.Select(JournalEntryUnifiedViewConverter.GetJournalEntryPosition).ToArray());
		Assert.Null(converter.Convert(new object?[] { null, null }, typeof(object), null!, CultureInfo.InvariantCulture));
		Assert.Throws<NotSupportedException>(() => converter.ConvertBack(null, null!, null!, CultureInfo.InvariantCulture));
	}

	[Fact]
	public void The_list_converter_limits_a_stack_to_nine_entries()
	{
		var list = (List<object?>)new JournalEntryListConverter()
			.Convert(Enumerable.Range(0, 20).Cast<object>(), typeof(object), null!, CultureInfo.InvariantCulture)!;
		Assert.Equal(9, list.Count);
	}
}
