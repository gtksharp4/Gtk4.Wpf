using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Controls;

public class GroupItemTests : WpfGtkTestBase
{
	sealed record City(string Name, string State);

	static readonly City[] Cities =
	{
		new("Seattle", "WA"), new("Portland", "OR"), new("Tacoma", "WA"), new("Salem", "OR"), new("Boise", "ID"),
		new("Eugene", "OR"), new("Spokane", "WA"),
	};

	static ICollectionView GroupedByState()
	{
		var view = new CollectionViewSource { Source = Cities }.View!;
		view.GroupDescriptions.Add(new PropertyGroupDescription("State"));
		return view;
	}

	// A view that adds an empty group after the first one.
	sealed class EmptyGroupView : CollectionView
	{
		readonly ReadOnlyObservableCollection<object> _groups;

		public EmptyGroupView(IEnumerable<City> cities) : base(cities)
		{
			GroupDescriptions.Add(new PropertyGroupDescription("State"));
			var real = base.Groups!.Cast<object>().ToList();
			real.Insert(1, new CollectionViewGroup("Empty"));
			_groups = new ReadOnlyObservableCollection<object>(new ObservableCollection<object>(real));
		}

		public override ReadOnlyObservableCollection<object>? Groups => _groups;
	}

	static DataTemplate NameHeader() => new DataTemplate
	{
		ItemFactory = g => new TextBlock { Text = ((CollectionViewGroup)g!).Name?.ToString() ?? "" },
	};

	static GroupStyle Alternating(int count)
	{
		var converter = new AlternationConverter();
		converter.Values.Add(Brushes.Red);
		converter.Values.Add(Brushes.Blue);
		return new GroupStyle
		{
			AlternationCount = count,
			HeaderTemplate = new DataTemplate
			{
				ItemFactory = g =>
				{
					var text = new TextBlock { Text = ((CollectionViewGroup)g!).Name?.ToString() ?? "" };
					text.SetBinding(TextBlock.BackgroundProperty, new Binding
					{
						RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GroupItem), 1),
						Path = new PropertyPath("(ItemsControl.AlternationIndex)"),
						Converter = converter,
					});
					return text;
				},
			},
		};
	}

	static T? Ancestor<T>(UIElement element) where T : class
	{
		DependencyObject? current = element.LogicalParent;
		while (current != null)
		{
			if (current is T match) return match;
			current = (current as UIElement)?.LogicalParent;
		}
		return null;
	}

	static Panel? FindPanel(UIElement root)
	{
		if (root is Panel p) return p;
		foreach (var child in root.VisualChildren)
		{
			var found = FindPanel(child);
			if (found != null) return found;
		}
		return null;
	}

	static int CountChildren(Gtk.Widget parent)
	{
		int n = 0;
		for (var c = parent.FirstChild; c != null; c = c.NextSibling) n++;
		return n;
	}

	[Fact]
	public void Headers_find_their_GroupItem_and_alternate_by_GroupStyle_AlternationCount() => Run(() =>
	{
		var lb = new ListBox { ItemsSource = GroupedByState() };
		lb.GroupStyle.Add(Alternating(2));
		_ = lb.Widget;

		var items = lb.GroupHeaders.Cast<GroupItem>().ToList();
		Assert.Equal(3, items.Count);
		Assert.Equal(new[] { 0, 1, 0 }, items.Select(i => ItemsControl.GetAlternationIndex(i)));
		var brushes = items.Select(i => ((TextBlock)i.HostedElement!).Background).ToList();
		Assert.Equal(Colors.Red, ((SolidColorBrush)brushes[0]!).Color);
		Assert.Equal(Colors.Blue, ((SolidColorBrush)brushes[1]!).Color);
		Assert.Equal(Colors.Red, ((SolidColorBrush)brushes[2]!).Color);
	});

	[Fact]
	public void The_header_ancestor_GroupItem_holds_the_CollectionViewGroup() => Run(() =>
	{
		var lb = new ListBox { ItemsSource = GroupedByState() };
		lb.GroupStyle.Add(new GroupStyle { HeaderTemplate = NameHeader() });
		_ = lb.Widget;

		foreach (GroupItem item in lb.GroupHeaders)
		{
			var header = item.HostedElement!;
			Assert.Same(item, Ancestor<GroupItem>(header));
			var group = Assert.IsType<CollectionViewGroup>(item.Content);
			Assert.Same(group, item.DataContext);
			Assert.Same(lb, item.LogicalParent);
		}
	});

	[Fact]
	public void ListBox_item_alternation_restarts_in_each_group() => Run(() =>
	{
		var lb = new ListBox { ItemsSource = GroupedByState(), AlternationCount = 3 };
		lb.GroupStyle.Add(new GroupStyle { HeaderTemplate = NameHeader() });
		_ = lb.Widget;

		// WA: Seattle, Tacoma, Spokane; OR: Portland, Salem, Eugene; ID: Boise.
		var indexes = Enumerable.Range(0, 7).Select(i => ItemsControl.GetAlternationIndex(lb.ContainerAt(i)!)).ToList();
		Assert.Equal(new[] { 0, 1, 2, 0, 1, 2, 0 }, indexes);
	});

	[Fact]
	public void Ungrouped_alternation_still_runs_across_all_items() => Run(() =>
	{
		var lb = new ListBox { ItemsSource = Cities, AlternationCount = 3 };
		_ = lb.Widget;

		Assert.Equal(new[] { 0, 1, 2, 0, 1, 2, 0 },
			Enumerable.Range(0, 7).Select(i => ItemsControl.GetAlternationIndex(lb.ContainerAt(i)!)));
	});

	sealed class FixedStyleSelector : StyleSelector
	{
		readonly Style _style;

		public FixedStyleSelector(Style style) => _style = style;

		public override Style? SelectStyle(object? item, DependencyObject? container) => _style;
	}

	[Fact]
	public void ContainerStyle_is_applied_to_every_GroupItem_and_the_selector_wins() => Run(() =>
	{
		var style = new Style(typeof(GroupItem));
		style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(7)));
		var lb = new ListBox { ItemsSource = GroupedByState() };
		var groupStyle = new GroupStyle { HeaderTemplate = NameHeader(), ContainerStyle = style };
		lb.GroupStyle.Add(groupStyle);
		_ = lb.Widget;

		Assert.All(lb.GroupHeaders.Cast<GroupItem>(), i => Assert.Equal(new Thickness(7), i.Margin));

		var other = new Style(typeof(GroupItem));
		other.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(3)));
		groupStyle.ContainerStyleSelector = new FixedStyleSelector(other);

		Assert.Equal(3, lb.GroupHeaders.Count);
		Assert.All(lb.GroupHeaders.Cast<GroupItem>(), i => Assert.Equal(new Thickness(3), i.Margin));
	});

	static Style ExpanderContainerStyle()
	{
		var style = new Style(typeof(GroupItem));
		style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate
		{
			Factory = () =>
			{
				var expander = new Expander { IsExpanded = true, Content = new ItemsPresenter() };
				expander.SetBinding(HeaderedContentControl.HeaderProperty, new Binding("Name"));
				return expander;
			},
		}));
		return style;
	}

	[Fact]
	public void An_Expander_container_template_shows_the_group_items_inside_it() => Run(() =>
	{
		var ic = new ItemsControl { ItemsSource = GroupedByState() };
		ic.GroupStyle.Add(new GroupStyle { ContainerStyle = ExpanderContainerStyle() });
		_ = ic.Widget;

		Assert.Equal(3, ic.GroupHeaders.Count);
		// The items are inside the group items, not siblings of them.
		Assert.Equal(3, CountChildren(ic.Widget));
		var first = (GroupItem)ic.GroupHeaders[0];
		var expander = Assert.IsType<Expander>(first.TemplateRootInternal);
		Assert.Equal("WA", expander.Header);
		Assert.IsType<ItemsPresenter>(expander.Content);
		Assert.Equal(new[] { 3, 3, 1 }, ic.GroupHeaders.Cast<GroupItem>().Select(g => FindPanel(g)!.Children.Count));

		// The panel of the items hangs under the native expander, so collapsing hides them.
		for (var w = FindPanel(first)!.Widget; ; w = w.Parent!)
		{
			Assert.NotNull(w);
			if (ReferenceEquals(w, expander.Widget)) break;
		}

		// Collapsing the expander collapses the native widget that holds the items.
		expander.IsExpanded = false;
		Assert.False(((Gtk.Expander)expander.Widget).Expanded);
	});

	[Fact]
	public void GroupStyle_Panel_lays_the_items_of_each_group_out_horizontally() => Run(() =>
	{
		var ic = new ItemsControl { ItemsSource = GroupedByState() };
		ic.GroupStyle.Add(new GroupStyle
		{
			HeaderTemplate = NameHeader(),
			Panel = new ItemsPanelTemplate(() => new StackPanel { Orientation = Orientation.Horizontal }),
		});
		_ = ic.Widget;

		Assert.Equal(3, ic.GroupHeaders.Count);
		Assert.Equal(3, CountChildren(ic.Widget));
		foreach (GroupItem item in ic.GroupHeaders)
		{
			// The header is a TextBlock, not a Panel, so the first panel is the items panel.
			var panel = Assert.IsType<StackPanel>(FindPanel(item));
			Assert.Equal(Orientation.Horizontal, panel.Orientation);
		}
		Assert.Equal(new[] { 3, 3, 1 }, ic.GroupHeaders.Cast<GroupItem>().Select(g => FindPanel(g)!.Children.Count));
	});

	[Fact]
	public void HidesIfEmpty_hides_an_empty_group_and_the_default_shows_its_header() => Run(() =>
	{
		var ic = new ItemsControl { ItemsSource = new EmptyGroupView(Cities) };
		var style = new GroupStyle { HeaderTemplate = NameHeader() };
		ic.GroupStyle.Add(style);
		_ = ic.Widget;

		Assert.Equal(4, ic.GroupHeaders.Count);
		Assert.Equal("Empty", ((CollectionViewGroup)((GroupItem)ic.GroupHeaders[1]).Content!).Name);

		style.HidesIfEmpty = true;

		Assert.Equal(3, ic.GroupHeaders.Count);
		Assert.DoesNotContain(ic.GroupHeaders.Cast<GroupItem>(), g => ((CollectionViewGroup)g.Content!).ItemCount == 0);
	});

	[Fact]
	public void Changing_a_GroupStyle_property_or_the_groups_rebuilds_the_GroupItems_and_releases_the_old() => Run(() =>
	{
		var view = GroupedByState();
		var ic = new ItemsControl { ItemsSource = view };
		var style = new GroupStyle { HeaderTemplate = NameHeader(), AlternationCount = 2 };
		ic.GroupStyle.Add(style);
		_ = ic.Widget;
		var before = ic.GroupHeaders.Cast<GroupItem>().ToList();

		style.AlternationCount = 3;

		var after = ic.GroupHeaders.Cast<GroupItem>().ToList();
		Assert.Equal(3, after.Count);
		Assert.All(after, a => Assert.DoesNotContain(a, before));
		Assert.All(before, b => Assert.Null(b.LogicalParent));
		Assert.All(before, b => Assert.Null(b.Content));

		view.GroupDescriptions.Clear();
		view.GroupDescriptions.Add(new PropertyGroupDescription("Name"));

		Assert.NotEmpty(ic.GroupHeaders);
		Assert.All(after, a => Assert.Null(a.LogicalParent));
	});

	sealed class TrailingEmptyGroupView : CollectionView
	{
		readonly ReadOnlyObservableCollection<object> _groups;

		public TrailingEmptyGroupView(IEnumerable<City> cities) : base(cities)
		{
			GroupDescriptions.Add(new PropertyGroupDescription("State"));
			var real = base.Groups!.Cast<object>().ToList();
			real.Add(new CollectionViewGroup("Empty"));
			_groups = new ReadOnlyObservableCollection<object>(new ObservableCollection<object>(real));
		}

		public override ReadOnlyObservableCollection<object>? Groups => _groups;
	}

	[Fact]
	public void A_trailing_empty_group_shows_its_header() => Run(() =>
	{
		var ic = new ItemsControl { ItemsSource = new TrailingEmptyGroupView(Cities) };
		ic.GroupStyle.Add(new GroupStyle { HeaderTemplate = NameHeader() });
		_ = ic.Widget;

		Assert.Equal(4, ic.GroupHeaders.Count);
		Assert.Equal("Empty", ((CollectionViewGroup)((GroupItem)ic.GroupHeaders[3]).Content!).Name);
	});

	[Fact]
	public void A_view_with_only_an_empty_group_shows_its_header() => Run(() =>
	{
		var ic = new ItemsControl { ItemsSource = new TrailingEmptyGroupView(Array.Empty<City>()) };
		ic.GroupStyle.Add(new GroupStyle { HeaderTemplate = NameHeader() });
		_ = ic.Widget;

		Assert.Single(ic.GroupHeaders);
	});

	[Fact]
	public void Alternation_runs_across_all_items_when_the_grouped_control_has_no_GroupStyle() => Run(() =>
	{
		var lb = new ListBox { ItemsSource = GroupedByState(), AlternationCount = 3 };
		_ = lb.Widget;

		Assert.Empty(lb.GroupHeaders);
		Assert.Equal(new[] { 0, 1, 2, 0, 1, 2, 0 },
			Enumerable.Range(0, 7).Select(i => ItemsControl.GetAlternationIndex(lb.ContainerAt(i)!)));
	});

	[Fact]
	public void A_single_instance_panel_template_does_not_steal_the_panel_between_groups() => Run(() =>
	{
		var shared = new StackPanel();
		var ic = new ItemsControl { ItemsSource = GroupedByState() };
		ic.GroupStyle.Add(new GroupStyle { HeaderTemplate = NameHeader(), Panel = new ItemsPanelTemplate(() => shared) });
		_ = ic.Widget;

		Assert.Equal(3, ic.GroupHeaders.Count);
		Assert.Equal(new[] { 3, 3, 1 }.Sum(), ic.GroupHeaders.Cast<GroupItem>().Sum(g => FindPanel(g)!.Children.Count));
	});

	[Fact]
	public void A_FindAncestor_binding_is_not_re_pushed_when_the_ancestor_is_unchanged() => Run(() =>
	{
		var near = new Border { Tag = "a" };
		var outer = new Border { Child = near };
		var text = new TextBlock();
		near.Child = text;
		text.SetBinding(TextBlock.TextProperty, new Binding("Tag")
		{
			Mode = BindingMode.OneTime,
			RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Border), 1),
		});
		Assert.Equal("a", text.Text);

		near.Tag = "b";
		var host = new Border { Child = outer };
		GC.KeepAlive(host);

		Assert.Equal("a", text.Text);
	});
}
