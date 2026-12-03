using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation.Collections;
using Windows.System;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>The ComboBox on the Selector: Fluent template parts and states, the popup list, keyboard and text.</summary>
public class ComboBoxTests : GtkTestBase
{
	static ComboBox Fruit() => new ComboBox { ItemsSource = new List<string> { "Apple", "Banana", "Cherry" } };

	static object? Part(Control control, string name) =>
		FrameworkElement.FindNameIn(control.TemplateRoot!, name);

	static string State(Control control, string group) =>
		VisualStateManager.GetVisualStateGroups(control.TemplateRoot!).First(g => g.Name == group).CurrentState?.Name ?? "";

	static System.Windows.Media.Color Rgb(object brush)
	{
		var c = ((SolidColorBrush)brush).Color;
		return System.Windows.Media.Color.FromArgb(c.A, c.R, c.G, c.B);
	}

	static Windows.UI.Color Theme(string key, ElementTheme theme)
	{
		Assert.True(FluentResources.TryGet(key, theme, out var brush));
		return ((SolidColorBrush)brush).Color;
	}

	static void Press(ComboBox box, VirtualKey key) =>
		box.Peer.RaiseKeyDownForTest(KeyMap.ToWpfKey(key));

	[Fact]
	public void The_default_template_has_the_WinUI_parts_and_state_groups()
	{
		Run(() =>
		{
			var box = Fruit();
			Assert.NotNull(box.TemplateRoot);
			foreach (var name in new[]
			{
				"LayoutRoot", "HeaderContentPresenter", "HighlightBackground", "Background", "Pill", "ContentPresenter",
				"EditableText", "DropDownOverlay", "DropDownGlyph", "DescriptionPresenter", "Popup", "PopupBorder",
				"ScrollViewer",
			})
				Assert.NotNull(Part(box, name));
			var groups = VisualStateManager.GetVisualStateGroups(box.TemplateRoot!).Select(g => g.Name).ToArray();
			Assert.Equal(new[] { "CommonStates", "FocusStates", "DropDownStates" }, groups);
			Assert.Equal("Normal", State(box, "CommonStates"));
			Assert.Equal("Unfocused", State(box, "FocusStates"));
			Assert.Equal("Closed", State(box, "DropDownStates"));
			Assert.IsType<ComboBoxItem>(box.ContainerFromIndex(0));
		});
	}

	[Fact]
	public void The_selection_box_shows_the_placeholder_then_the_selected_item()
	{
		Run(() =>
		{
			var box = Fruit();
			box.PlaceholderText = "Pick";
			var presenter = (ContentPresenter)Part(box, "ContentPresenter")!;
			Assert.IsType<TextBlock>(presenter.Content);
			Assert.Equal("Pick", ((TextBlock)presenter.Content).Text);
			box.SelectedIndex = 1;
			Assert.Equal("Banana", presenter.Content);
			Assert.Equal("Banana", box.SelectionBoxItem);
			Assert.Equal("Banana", box.Text);
			box.SelectedItem = null!;
			Assert.IsType<TextBlock>(presenter.Content);
		});
	}

	[Fact]
	public void The_selection_box_uses_the_item_template_and_the_display_member_path()
	{
		Run(() =>
		{
			var people = new List<Person> { new Person("Ada"), new Person("Linus") };
			var byPath = new ComboBox { ItemsSource = people, DisplayMemberPath = nameof(Person.Name), SelectedIndex = 1 };
			Assert.Equal("Linus", byPath.SelectionBoxItem);
			Assert.Equal("Linus", byPath.Text);
			var templated = new ComboBox
			{
				ItemsSource = people, SelectedIndex = 0,
				ItemTemplate = GtkTemplateRuntime.CreateDataTemplate(_ =>
				{
					var text = new TextBlock();
					text.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding
					{
						Path = new PropertyPath(nameof(Person.Name)),
					});
					return text;
				}),
			};
			var presenter = (ContentPresenter)Part(templated, "ContentPresenter")!;
			Assert.Same(templated.ItemTemplate, templated.SelectionBoxItemTemplate);
			Assert.Same(people[0], presenter.Content);
		});
	}

	sealed class Person
	{
		public Person(string name)
		{
			Name = name;
		}

		public string Name { get; }

		public override string ToString() => Name;
	}

	[Fact]
	public void Header_and_Description_show_only_when_set()
	{
		Run(() =>
		{
			var box = Fruit();
			var header = (ContentPresenter)Part(box, "HeaderContentPresenter")!;
			var description = (ContentPresenter)Part(box, "DescriptionPresenter")!;
			Assert.Equal(Visibility.Collapsed, header.Visibility);
			Assert.Equal(Visibility.Collapsed, description.Visibility);
			box.Header = "Fruit";
			box.Description = "Pick one";
			Assert.Equal(Visibility.Visible, header.Visibility);
			Assert.Equal(Visibility.Visible, description.Visibility);
			Assert.Equal("Fruit", header.Content);
			Assert.Equal("Pick one", description.Content);
			box.Header = null!;
			Assert.Equal(Visibility.Collapsed, header.Visibility);
		});
	}

	[Fact]
	public void The_drop_down_opens_in_a_popup_and_raises_the_events_in_order()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var box = Fruit();
			h.Root.Children.Add(box);
			var log = new List<string>();
			box.DropDownOpened += (s, e) => log.Add("opened:" + box.IsDropDownOpen);
			box.DropDownClosed += (s, e) => log.Add("closed:" + box.IsDropDownOpen);
			var popup = (Popup)Part(box, "Popup")!;
			box.IsDropDownOpen = true;
			Assert.True(popup.IsOpen);
			Assert.Equal("Opened", State(box, "DropDownStates"));
			box.IsDropDownOpen = false;
			Assert.False(popup.IsOpen);
			Assert.Equal("Closed", State(box, "DropDownStates"));
			Assert.Equal(new[] { "opened:True", "closed:False" }, log);
		});
	}

	[Fact]
	public void Opening_the_drop_down_keeps_keyboard_focus_on_the_box_so_its_keys_still_work()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var box = Fruit();
			box.SelectionChangedTrigger = ComboBoxSelectionChangedTrigger.Always;
			box.SelectedIndex = 0;
			h.Root.Children.Add(box);
			OverlayHarness.Pump(() => box.Peer.IsLoaded);
			box.Focus(FocusState.Programmatic);
			box.IsDropDownOpen = true;
			Assert.True(box.Peer.IsKeyboardFocusWithin);
			// A key goes to whatever has focus; it must reach the box's key handling.
			var focused = Assert.IsAssignableFrom<System.Windows.UIElement>(WpfInput.Keyboard.FocusedElement);
			focused.RaiseKeyDownForTest(WpfInput.Key.Down);
			Assert.Equal(1, box.SelectedIndex);
		});
	}

	[Fact]
	public void A_popup_closed_from_outside_resets_IsDropDownOpen()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var box = Fruit();
			h.Root.Children.Add(box);
			var closed = 0;
			box.DropDownClosed += (s, e) => closed++;
			box.IsDropDownOpen = true;
			((Popup)Part(box, "Popup")!).IsOpen = false;
			Assert.False(box.IsDropDownOpen);
			Assert.Equal(1, closed);
		});
	}

	[Fact]
	public void Tapping_an_item_selects_it_and_closes_the_drop_down()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var box = Fruit();
			h.Root.Children.Add(box);
			var changes = new List<object>();
			box.SelectionChanged += (s, e) => changes.Add(e.AddedItems[0]);
			box.IsDropDownOpen = true;
			var item = (ComboBoxItem)box.ContainerFromIndex(2);
			OverlayHarness.Pump(() => item.Peer.IsLoaded && item.Peer.ActualWidth > 0);
			item.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new System.Windows.Point(3, 3), 1, true);
			item.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new System.Windows.Point(3, 3), 1, false);
			Assert.Equal(2, box.SelectedIndex);
			Assert.False(box.IsDropDownOpen);
			Assert.Equal(new object[] { "Cherry" }, changes);
		});
	}

	[Fact]
	public void Arrow_keys_select_while_closed_and_stop_at_the_ends()
	{
		Run(() =>
		{
			var box = Fruit();
			Press(box, VirtualKey.Down);
			Assert.Equal(0, box.SelectedIndex);
			Press(box, VirtualKey.Down);
			Press(box, VirtualKey.Down);
			Press(box, VirtualKey.Down);
			Assert.Equal(2, box.SelectedIndex);
			Press(box, VirtualKey.Home);
			Assert.Equal(0, box.SelectedIndex);
			Press(box, VirtualKey.End);
			Assert.Equal(2, box.SelectedIndex);
			Press(box, VirtualKey.Up);
			Assert.Equal(1, box.SelectedIndex);
			Assert.False(box.IsDropDownOpen);
		});
	}

	[Fact]
	public void Space_Enter_and_F4_open_and_Escape_closes()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var box = Fruit();
			h.Root.Children.Add(box);
			Press(box, VirtualKey.Space);
			Assert.True(box.IsDropDownOpen);
			Press(box, VirtualKey.Escape);
			Assert.False(box.IsDropDownOpen);
			Press(box, VirtualKey.F4);
			Assert.True(box.IsDropDownOpen);
			Press(box, VirtualKey.F4);
			Assert.False(box.IsDropDownOpen);
			box.Peer.RaiseKeyDownForTest(WpfInput.Key.Down, WpfInput.ModifierKeys.Alt);
			Assert.True(box.IsDropDownOpen);
			Assert.Equal(-1, box.SelectedIndex);
		});
	}

	[Fact]
	public void While_open_the_arrows_move_the_highlight_and_Enter_commits_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var box = Fruit();
			h.Root.Children.Add(box);
			box.SelectedIndex = 0;
			box.IsDropDownOpen = true;
			Assert.Equal(0, box.HighlightIndex);
			Press(box, VirtualKey.Down);
			Press(box, VirtualKey.Down);
			Assert.Equal(2, box.HighlightIndex);
			Assert.Equal(0, box.SelectedIndex);
			Assert.True(((ComboBoxItem)box.ContainerFromIndex(2)).Highlighted);
			Assert.False(((ComboBoxItem)box.ContainerFromIndex(0)).Highlighted);
			Press(box, VirtualKey.Enter);
			Assert.Equal(2, box.SelectedIndex);
			Assert.False(box.IsDropDownOpen);
			Assert.Equal(-1, box.HighlightIndex);
		});
	}

	[Fact]
	public void Escape_closes_without_changing_the_selection()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var box = Fruit();
			h.Root.Children.Add(box);
			box.SelectedIndex = 1;
			box.IsDropDownOpen = true;
			Press(box, VirtualKey.Down);
			Press(box, VirtualKey.Escape);
			Assert.Equal(1, box.SelectedIndex);
			Assert.False(box.IsDropDownOpen);
		});
	}

	[Fact]
	public void With_trigger_Always_the_arrows_select_while_open()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var box = Fruit();
			box.SelectionChangedTrigger = ComboBoxSelectionChangedTrigger.Always;
			h.Root.Children.Add(box);
			box.IsDropDownOpen = true;
			Press(box, VirtualKey.Down);
			Press(box, VirtualKey.Down);
			Assert.Equal(2, box.SelectedIndex);
			Assert.True(box.IsDropDownOpen);
		});
	}

	[Fact]
	public void Typing_selects_the_item_with_that_prefix()
	{
		Run(() =>
		{
			var box = Fruit();
			Assert.True(box.HandleCharacter('c'));
			Assert.Equal(2, box.SelectedIndex);
			var other = Fruit();
			Assert.True(other.HandleCharacter('b'));
			Assert.Equal(1, other.SelectedIndex);
			Assert.False(box.HandleCharacter('z'));
			box.IsTextSearchEnabled = false;
			Assert.False(box.HandleCharacter('a'));
		});
	}

	[Fact]
	public void ComboBoxItem_children_work_as_items()
	{
		Run(() =>
		{
			var box = new ComboBox();
			box.Items.Add(new ComboBoxItem { Content = "One" });
			box.Items.Add(new ComboBoxItem { Content = "Two" });
			box.SelectedIndex = 1;
			Assert.IsType<ComboBoxItem>(box.SelectedItem);
			Assert.Equal("Two", box.SelectionBoxItem);
			Assert.Equal("Two", box.Text);
			var item = (ComboBoxItem)box.Items[1];
			Assert.True(item.IsSelected);
			Assert.Equal("Selected", State(item, "CommonStates"));
		});
	}

	[Fact]
	public void Item_states_follow_pointer_press_selection_and_enabled()
	{
		Run(() =>
		{
			var box = Fruit();
			box.SelectedIndex = 0;
			var first = (ComboBoxItem)box.ContainerFromIndex(0);
			var second = (ComboBoxItem)box.ContainerFromIndex(1);
			Assert.Equal("Selected", State(first, "CommonStates"));
			Assert.Equal("Normal", State(second, "CommonStates"));
			second.Peer.SimulateMouseEnterForTest();
			Assert.Equal("PointerOver", State(second, "CommonStates"));
			second.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new System.Windows.Point(3, 3), 1, true);
			Assert.Equal("Pressed", State(second, "CommonStates"));
			second.Peer.SimulateMouseLeaveForTest();
			Assert.Equal("Normal", State(second, "CommonStates"));
			first.Peer.SimulateMouseEnterForTest();
			Assert.Equal("SelectedPointerOver", State(first, "CommonStates"));
			first.IsEnabled = false;
			Assert.Equal("SelectedDisabled", State(first, "CommonStates"));
			var pill = (Microsoft.UI.Xaml.Shapes.Rectangle)Part(first, "Pill")!;
			Assert.Equal(1.0, pill.Opacity);
			Assert.Equal(0.0, ((Microsoft.UI.Xaml.Shapes.Rectangle)Part(second, "Pill")!).Opacity);
		});
	}

	[Fact]
	public void The_box_background_follows_the_pointer_state_and_the_theme()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var box = Fruit();
			panel.Children.Add(box);
			var background = (Border)Part(box, "Background")!;
			Assert.Equal(Theme("ControlFillColorDefaultBrush", ElementTheme.Light), ((SolidColorBrush)background.Background).Color);
			box.Peer.SimulateMouseEnterForTest();
			Assert.Equal("PointerOver", State(box, "CommonStates"));
			Assert.Equal(Theme("ControlFillColorSecondaryBrush", ElementTheme.Light), ((SolidColorBrush)background.Background).Color);
			panel.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Theme("ControlFillColorSecondaryBrush", ElementTheme.Dark), ((SolidColorBrush)background.Background).Color);
			box.Peer.SimulateMouseLeaveForTest();
			Assert.Equal(Theme("ControlFillColorDefaultBrush", ElementTheme.Dark), ((SolidColorBrush)background.Background).Color);
			Assert.NotEqual(
				Theme("ControlFillColorDefaultBrush", ElementTheme.Light), Theme("ControlFillColorDefaultBrush", ElementTheme.Dark));
			box.IsEnabled = false;
			Assert.Equal("Disabled", State(box, "CommonStates"));
		});
	}

	[Fact]
	public void A_Background_set_on_the_box_wins_over_the_theme_colour()
	{
		Run(() =>
		{
			var box = Fruit();
			var red = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 200, 0, 0));
			box.Background = red;
			var background = (Border)Part(box, "Background")!;
			Assert.Same(red, background.Background);
		});
	}

	[Fact]
	public void An_editable_box_edits_text_two_way_and_submits_it()
	{
		Run(() =>
		{
			var box = Fruit();
			box.IsEditable = true;
			var editor = (TextBox)Part(box, "EditableText")!;
			Assert.Equal(Visibility.Visible, editor.Visibility);
			Assert.Equal(Visibility.Collapsed, ((ContentPresenter)Part(box, "ContentPresenter")!).Visibility);
			box.SelectedIndex = 0;
			Assert.Equal("Apple", editor.Text);
			var submitted = new List<string>();
			box.TextSubmitted += (s, e) => submitted.Add(e.Text);
			// Typing does not select: the selection follows the text only when it is committed.
			editor.Text = "cherry";
			Assert.Equal("cherry", box.Text);
			Assert.Equal(0, box.SelectedIndex);
			// Enter on text that is an item selects it (with the item's own spelling) and submits nothing.
			editor.Peer.RaiseKeyDownForTest(WpfInput.Key.Return);
			Assert.Equal(2, box.SelectedIndex);
			Assert.Equal("Cherry", box.Text);
			Assert.Empty(submitted);
			// Text that is no item is submitted, once, on Enter and again not on leaving the box.
			editor.Text = "Durian";
			Assert.Equal("Durian", box.Text);
			Assert.Equal(2, box.SelectedIndex);
			editor.Peer.RaiseKeyDownForTest(WpfInput.Key.Return);
			Assert.Equal(new[] { "Durian" }, submitted);
			Assert.Equal(2, box.SelectedIndex);
			Assert.Equal("Durian", box.Text);
		});
	}

	[Fact]
	public void Leaving_an_editable_box_commits_its_text_the_same_way()
	{
		Run(() =>
		{
			var box = Fruit();
			box.IsEditable = true;
			var editor = (TextBox)Part(box, "EditableText")!;
			var other = new TextBox();
			var submitted = new List<string>();
			box.TextSubmitted += (s, e) => submitted.Add(e.Text);
			Assert.True(editor.Focus(FocusState.Programmatic));
			editor.Text = "cherry";
			Assert.Equal(-1, box.SelectedIndex);
			Assert.True(other.Focus(FocusState.Programmatic));
			Assert.Equal(2, box.SelectedIndex);
			Assert.Empty(submitted);
			Assert.True(editor.Focus(FocusState.Programmatic));
			editor.Text = "Durian";
			Assert.True(other.Focus(FocusState.Programmatic));
			Assert.Equal(new[] { "Durian" }, submitted);
			Assert.Equal(2, box.SelectedIndex);
			other.Peer.SetFocusedInternal(false);
		});
	}

	[Fact]
	public void The_items_follow_collection_changes_and_a_template_swap_keeps_the_list_working()
	{
		Run(() =>
		{
			var items = new System.Collections.ObjectModel.ObservableCollection<string> { "a", "b" };
			var box = new ComboBox { ItemsSource = items, SelectedIndex = 1 };
			items.Add("c");
			Assert.Equal(3, box.Items.Count);
			Assert.Equal("b", box.SelectedItem);
			var template = box.Template;
			box.Template = ComboBoxTemplates.Create();
			Assert.NotSame(template, box.Template);
			Assert.NotNull(Part(box, "Popup"));
			Assert.Equal("b", ((ContentPresenter)Part(box, "ContentPresenter")!).Content);
		});
	}
}
