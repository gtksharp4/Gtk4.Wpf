using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class AutoSuggestBoxTests : GtkTestBase
{
	static readonly string[] Fruit = { "apple", "apricot", "banana" };

	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	static void Key(AutoSuggestBox box, WpfInput.Key key) => box.InnerTextBox.Peer.RaiseKeyDownForTest(key);

	/// <summary>A box in a shown window whose TextChanged fills the suggestions with the matching fruit.</summary>
	static AutoSuggestBox Shown(OverlayHarness h, List<string> log)
	{
		var box = new AutoSuggestBox
		{
			Width = 240, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(20, 20, 0, 0),
		};
		box.TextChanged += (s, e) =>
		{
			log.Add("text:" + s.Text + ":" + e.Reason);
			if (e.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
				s.ItemsSource = Fruit.Where(f => f.StartsWith(s.Text) && s.Text.Length > 0).ToList();
		};
		h.Root.Children.Add(box);
		OverlayHarness.Settle(box);
		return box;
	}

	[Fact]
	public void Typing_raises_TextChanged_with_UserInput_and_code_changes_are_programmatic()
	{
		Run(() =>
		{
			var box = new AutoSuggestBox();
			var log = new List<string>();
			AutoSuggestBoxTextChangedEventArgs? first = null;
			box.TextChanged += (s, e) =>
			{
				first ??= e;
				log.Add(e.Reason + ":" + s.Text);
			};
			box.InnerTextBox.Text = "ap";
			Assert.Equal("ap", box.Text);
			Assert.True(first!.CheckCurrent());
			box.Text = "code";
			Assert.Equal("code", box.InnerTextBox.Text);
			Assert.False(first.CheckCurrent());
			Assert.Equal(new[] { "UserInput:ap", "ProgrammaticChange:code" }, log);
		});
	}

	[Fact]
	public void Suggestions_set_in_TextChanged_open_a_list_below_the_box_and_clearing_them_closes_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			var log = new List<string>();
			var box = Shown(h, log);
			Assert.False(box.IsSuggestionListOpen);
			box.InnerTextBox.Text = "ap";
			Assert.Equal(2, box.Items.Count);
			Assert.True(box.IsSuggestionListOpen);
			Assert.True(box.SuggestionPopup.IsOpen);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, box.SuggestionPopup.Surface!.Card!)));
			var card = OverlayAssert.Bounds(h.Window, box.SuggestionPopup.Surface!.Card!);
			var field = OverlayAssert.Bounds(h.Window, box.InnerTextBox.Peer);
			Assert.True(card.Y >= field.Y + field.Height - 2, $"below the box: {card} {field}");
			Assert.True(card.Width >= 200, "as wide as the box: " + card);
			Assert.Equal(2, box.Containers.Count);
			Assert.True(box.Containers.All(c => ((UIElement)c).Peer.Widget.IsMapped));

			box.InnerTextBox.Text = "zz";
			Assert.Empty(box.Items);
			Assert.False(box.IsSuggestionListOpen);
			Assert.False(box.SuggestionPopup.IsOpen);
		});
	}

	[Fact]
	public void Tapping_a_suggestion_raises_SuggestionChosen_updates_the_text_and_submits_the_query()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			var log = new List<string>();
			var box = Shown(h, log);
			box.SuggestionChosen += (s, e) => log.Add("chosen:" + e.SelectedItem);
			box.QuerySubmitted += (s, e) => log.Add("query:" + e.QueryText + ":" + e.ChosenSuggestion);
			box.InnerTextBox.Text = "a";
			log.Clear();
			Tap((UIElement)box.Containers[1]);
			Assert.Equal(new[] { "chosen:apricot", "text:apricot:SuggestionChosen", "query:apricot:apricot" }, log);
			Assert.Equal("apricot", box.InnerTextBox.Text);
			Assert.False(box.IsSuggestionListOpen);
			Assert.False(box.SuggestionPopup.IsOpen);
		});
	}

	[Fact]
	public void UpdateTextOnSelect_false_keeps_the_typed_text_when_a_suggestion_is_chosen()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			var log = new List<string>();
			var box = Shown(h, log);
			box.UpdateTextOnSelect = false;
			string? query = null;
			box.QuerySubmitted += (s, e) => query = e.QueryText + ":" + e.ChosenSuggestion;
			box.InnerTextBox.Text = "a";
			Tap((UIElement)box.Containers[0]);
			Assert.Equal("a", box.Text);
			Assert.Equal("a:apple", query);
		});
	}

	[Fact]
	public void Enter_submits_the_typed_text_and_arrow_keys_walk_the_suggestions()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			var log = new List<string>();
			var box = Shown(h, log);
			var events = new List<string>();
			box.SuggestionChosen += (s, e) => events.Add("chosen:" + e.SelectedItem);
			box.QuerySubmitted += (s, e) => events.Add("query:" + e.QueryText + ":" + (e.ChosenSuggestion ?? "none"));
			box.InnerTextBox.Text = "ap";

			Key(box, WpfInput.Key.Down);
			Assert.Equal(0, box.HighlightedIndex);
			Assert.Equal("apple", box.Text);
			Key(box, WpfInput.Key.Down);
			Assert.Equal("apricot", box.Text);
			Assert.True(((Microsoft.UI.Xaml.Controls.Primitives.SelectorItem)box.Containers[1]).IsSelected);
			Assert.False(((Microsoft.UI.Xaml.Controls.Primitives.SelectorItem)box.Containers[0]).IsSelected);
			Key(box, WpfInput.Key.Down);
			Assert.Equal(-1, box.HighlightedIndex);
			Assert.Equal("ap", box.Text);
			Key(box, WpfInput.Key.Up);
			Assert.Equal("apricot", box.Text);
			Key(box, WpfInput.Key.Enter);
			Assert.Equal(new[] { "chosen:apple", "chosen:apricot", "chosen:apricot", "query:apricot:apricot" }, events);
			Assert.False(box.IsSuggestionListOpen);

			events.Clear();
			box.InnerTextBox.Text = "b";
			Key(box, WpfInput.Key.Enter);
			Assert.Equal(new[] { "query:b:none" }, events);
		});
	}

	[Fact]
	public void Escape_closes_the_list_and_restores_the_typed_text()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			var box = Shown(h, new List<string>());
			box.InnerTextBox.Text = "ap";
			Key(box, WpfInput.Key.Down);
			Assert.Equal("apple", box.Text);
			Key(box, WpfInput.Key.Escape);
			Assert.Equal("ap", box.Text);
			Assert.False(box.IsSuggestionListOpen);
			Assert.False(box.SuggestionPopup.IsOpen);
		});
	}

	[Fact]
	public void QueryIcon_shows_a_button_that_submits_the_query()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			var box = Shown(h, new List<string>());
			Assert.False(box.QueryButton.Peer.IsLoaded && box.QueryButton.Peer.Widget.IsMapped);
			box.QueryIcon = new SymbolIcon(Symbol.Find);
			Assert.True(OverlayHarness.Pump(() => box.QueryButton.Peer.Widget.IsMapped));
			string? query = null;
			box.QuerySubmitted += (s, e) => query = e.QueryText + ":" + (e.ChosenSuggestion == null);
			box.Text = "find";
			Tap(box.QueryButton);
			Assert.Equal("find:True", query);
			Assert.IsType<SymbolIcon>(box.QueryIcon);
		});
	}

	public sealed class Entry
	{
		public string Label { get; set; } = "";

		public string Other { get; set; } = "";
	}

	[Fact]
	public void TextMemberPath_gives_the_text_and_an_ItemTemplate_shapes_the_rows()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			var box = Shown(h, new List<string>());
			box.TextMemberPath = "Label";
			box.ItemsSource = new List<Entry> { new Entry { Label = "one", Other = "x" }, new Entry { Label = "two" } };
			string? chosen = null;
			box.QuerySubmitted += (s, e) => chosen = ((Entry)e.ChosenSuggestion).Other;
			box.Choose(box.Items[0]);
			Assert.Equal("one", box.Text);
			Assert.Equal("x", chosen);
			Assert.Equal("one", ((ContentControl)box.Containers[0]).Content);

			var template = new DataTemplate();
			template.TreeFactory = _ =>
			{
				var text = new TextBlock();
				text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Other") });
				return text;
			};
			box.ItemTemplate = template;
			Assert.IsType<Entry>(((ContentControl)box.Containers[0]).Content);
		});
	}

	[Fact]
	public void Header_PlaceholderText_and_the_observable_source_follow_changes()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			var box = Shown(h, new List<string>());
			box.Header = "Search";
			box.PlaceholderText = "type here";
			Assert.Equal("type here", box.InnerTextBox.PlaceholderText);
			var source = new ObservableCollection<string> { "x" };
			box.InnerTextBox.Text = "q";
			box.ItemsSource = source;
			Assert.True(box.IsSuggestionListOpen);
			source.Clear();
			Assert.False(box.IsSuggestionListOpen);
			source.Add("y");
			Assert.True(box.IsSuggestionListOpen, "items arriving while the user edits open the list");
		});
	}

	[Fact]
	public void NavigationView_AutoSuggestBox_is_shown_in_the_open_pane()
	{
		Run(() =>
		{
			var box = new AutoSuggestBox();
			var view = new NavigationView
			{
				PaneDisplayMode = NavigationViewPaneDisplayMode.Left, IsPaneOpen = true, AutoSuggestBox = box,
			};
			view.MenuItems.Add(new NavigationViewItem { Content = "A" });
			using var h = new LayoutHarness(view, 800, 400);
			Assert.True(LayoutHarness.Pump(() => box.Peer.IsLoaded && box.Peer.Widget.IsMapped && h.Allocation(box).Width > 50));
			var item = (NavigationViewItem)view.MenuPanel.Children[0];
			Assert.True(h.Allocation(box).Y < h.Allocation(item).Y, "the box is above the menu items");
			Assert.Same(box, view.AutoSuggestBox);
		});
	}
}
