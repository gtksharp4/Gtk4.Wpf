using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Xunit;
using Windows.UI;

namespace Gtk4.WinUI.Tests;

/// <summary>ItemsRepeater, its layouts and the layout contexts, with the real GTK allocations of the elements.</summary>
public class ItemsRepeaterTests : GtkTestBase
{
	static DataTemplate Boxes(double width, double height) => new DataTemplate
	{
		TreeFactory = _ => new Border
		{
			Background = new SolidColorBrush(Color.FromArgb(255, 0, 120, 200)), Width = width, Height = height,
			HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
		},
	};

	static ItemsRepeater Repeater(int count, Layout? layout = null, double w = 50, double h = 30)
	{
		var repeater = new ItemsRepeater { ItemsSource = Enumerable.Range(0, count).ToList(), ItemTemplate = Boxes(w, h) };
		if (layout != null)
			repeater.Layout = layout;
		return repeater;
	}

	static void AssertRect(Rect r, double x, double y, double w, double h)
	{
		Assert.Equal(x, r.X, 1);
		Assert.Equal(y, r.Y, 1);
		Assert.Equal(w, r.Width, 1);
		Assert.Equal(h, r.Height, 1);
	}

	[Fact]
	public void The_default_layout_is_a_vertical_StackLayout_and_stacks_the_items()
	{
		Run(() =>
		{
			var repeater = Repeater(3);
			Assert.IsType<StackLayout>(repeater.Layout);
			using var harness = new LayoutHarness(repeater, 200, 300);
			for (int i = 0; i < 3; i++)
				AssertRect(harness.Allocation(repeater.TryGetElement(i)), 0, i * 30, 50, 30);
		});
	}

	[Fact]
	public void StackLayout_spacing_and_horizontal_orientation()
	{
		Run(() =>
		{
			var repeater = Repeater(3, new StackLayout { Orientation = Orientation.Horizontal, Spacing = 10 });
			using var harness = new LayoutHarness(repeater, 300, 100);
			for (int i = 0; i < 3; i++)
				AssertRect(harness.Allocation(repeater.TryGetElement(i)), i * 60, 0, 50, 30);
			((StackLayout)repeater.Layout).Orientation = Orientation.Vertical;
			Assert.True(LayoutHarness.Pump(() => Math.Abs(harness.Allocation(repeater.TryGetElement(1)).Y - 40) < 0.5));
			AssertRect(harness.Allocation(repeater.TryGetElement(2)), 0, 80, 50, 30);
		});
	}

	[Fact]
	public void The_desired_size_is_the_layout_extent()
	{
		Run(() =>
		{
			var repeater = Repeater(4, new StackLayout { Spacing = 5 });
			repeater.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(50, repeater.DesiredSize.Width, 1);
			Assert.Equal(4 * 30 + 3 * 5, repeater.DesiredSize.Height, 1);
		});
	}

	[Fact]
	public void UniformGridLayout_wraps_the_cells_and_spaces_them()
	{
		Run(() =>
		{
			var layout = new UniformGridLayout { MinColumnSpacing = 10, MinRowSpacing = 4 };
			var repeater = Repeater(7, layout);
			using var harness = new LayoutHarness(repeater, 190, 300);
			// 190 wide: three cells of 50 and two gaps of 10 fit (170), four do not (230).
			AssertRect(harness.Allocation(repeater.TryGetElement(0)), 0, 0, 50, 30);
			AssertRect(harness.Allocation(repeater.TryGetElement(2)), 120, 0, 50, 30);
			AssertRect(harness.Allocation(repeater.TryGetElement(3)), 0, 34, 50, 30);
			AssertRect(harness.Allocation(repeater.TryGetElement(6)), 0, 68, 50, 30);
		});
	}

	[Fact]
	public void UniformGridLayout_without_an_explicit_width_wraps_in_a_narrow_parent()
	{
		Run(() =>
		{
			var repeater = Repeater(7, new UniformGridLayout { MinColumnSpacing = 10, MinRowSpacing = 4 });
			var grid = new Microsoft.UI.Xaml.Controls.Grid();
			grid.Children.Add(repeater);
			using var harness = new LayoutHarness(grid, 190, 300);
			// One row would be 7 * 50 + 6 * 10 = 410: the repeater must not force its parent that wide.
			Assert.True(harness.Allocation(repeater).Width <= 190.5, "the repeater widened its parent");
			AssertRect(harness.Allocation(repeater.TryGetElement(3)), 0, 34, 50, 30);
		});
	}

	[Fact]
	public void UniformGridLayout_MaximumRowsOrColumns_limits_the_line()
	{
		Run(() =>
		{
			var repeater = Repeater(6, new UniformGridLayout { MaximumRowsOrColumns = 2 });
			using var harness = new LayoutHarness(repeater, 400, 300);
			AssertRect(harness.Allocation(repeater.TryGetElement(1)), 50, 0, 50, 30);
			AssertRect(harness.Allocation(repeater.TryGetElement(2)), 0, 30, 50, 30);
		});
	}

	[Fact]
	public void UniformGridLayout_vertical_orientation_fills_columns_first()
	{
		Run(() =>
		{
			var repeater = Repeater(5, new UniformGridLayout { Orientation = Orientation.Vertical });
			using var harness = new LayoutHarness(repeater, 400, 100);
			// 100 high: three 30 cells per column.
			AssertRect(harness.Allocation(repeater.TryGetElement(2)), 0, 60, 50, 30);
			AssertRect(harness.Allocation(repeater.TryGetElement(3)), 50, 0, 50, 30);
		});
	}

	[Fact]
	public void UniformGridLayout_stretch_Fill_shares_the_leftover_width_and_Uniform_scales_both()
	{
		Run(() =>
		{
			var fill = Repeater(4, new UniformGridLayout { ItemsStretch = UniformGridLayoutItemsStretch.Fill });
			using (var harness = new LayoutHarness(fill, 220, 200))
			{
				// Four cells of 50 fit in 220: each cell takes 55 (the element keeps its explicit width).
				AssertRect(harness.Allocation(fill.TryGetElement(1)), 55, 0, 50, 30);
			}
			var uniform = Repeater(8, new UniformGridLayout { ItemsStretch = UniformGridLayoutItemsStretch.Uniform });
			using (var harness = new LayoutHarness(uniform, 220, 200))
				{
				AssertRect(harness.Allocation(uniform.TryGetElement(1)), 55, 0, 50, 30);
				// The second row starts one scaled cell height (33) down.
				AssertRect(harness.Allocation(uniform.TryGetElement(4)), 0, 33, 50, 30);
			}
		});
	}

	[Fact]
	public void UniformGridLayout_justification_places_the_leftover()
	{
		Run(() =>
		{
			double X(UniformGridLayoutItemsJustification justification, int index)
			{
				var repeater = Repeater(3, new UniformGridLayout { ItemsJustification = justification });
				using var harness = new LayoutHarness(repeater, 200, 100);
				return harness.Allocation(repeater.TryGetElement(index)).X;
			}
			// Three 50 cells in 200: 50 left over.
			Assert.Equal(0, X(UniformGridLayoutItemsJustification.Start, 0), 1);
			Assert.Equal(25, X(UniformGridLayoutItemsJustification.Center, 0), 1);
			Assert.Equal(50, X(UniformGridLayoutItemsJustification.End, 0), 1);
			Assert.Equal(75, X(UniformGridLayoutItemsJustification.SpaceBetween, 1), 1);
			Assert.Equal(50 / 3.0 / 2 + 50 + 50 / 3.0, X(UniformGridLayoutItemsJustification.SpaceAround, 1), 1);
			Assert.Equal(12.5 + 62.5, X(UniformGridLayoutItemsJustification.SpaceEvenly, 1), 1);
		});
	}

	[Fact]
	public void ElementPrepared_and_ElementClearing_fire_for_each_element()
	{
		Run(() =>
		{
			var data = new ObservableCollection<string> { "a", "b", "c" };
			var prepared = new List<(int Index, object? Context)>();
			var clearing = new List<UIElement>();
			var repeater = new ItemsRepeater { ItemTemplate = Boxes(10, 10) };
			repeater.ElementPrepared += (s, e) => prepared.Add((e.Index, ((FrameworkElement)e.Element).DataContext));
			repeater.ElementClearing += (s, e) => clearing.Add(e.Element);
			repeater.ItemsSource = data;
			Assert.Equal(new[] { 0, 1, 2 }, prepared.Select(p => p.Index));
			Assert.Equal(new object?[] { "a", "b", "c" }, prepared.Select(p => p.Context));
			var second = repeater.TryGetElement(1);

			data.RemoveAt(1);
			Assert.Equal(new[] { second }, clearing);
			Assert.Equal(2, repeater.ItemsSourceView.Count);
			Assert.Equal(-1, repeater.GetElementIndex(second));

			clearing.Clear();
			repeater.ItemsSource = null!;
			Assert.Equal(2, clearing.Count);
			Assert.Null(repeater.TryGetElement(0));
		});
	}

	[Fact]
	public void Inserting_and_removing_items_raises_ElementIndexChanged_for_the_elements_that_move()
	{
		Run(() =>
		{
			var data = new ObservableCollection<int> { 0, 1, 2 };
			var repeater = new ItemsRepeater { ItemsSource = data, ItemTemplate = Boxes(10, 10) };
			var moves = new List<(int Old, int New)>();
			repeater.ElementIndexChanged += (s, e) => moves.Add((e.OldIndex, e.NewIndex));
			var last = repeater.TryGetElement(2);

			data.Insert(1, 9);
			Assert.Equal(new[] { (1, 2), (2, 3) }, moves);
			Assert.Equal(3, repeater.GetElementIndex(last));
			Assert.Equal(4, repeater.ItemsSourceView.Count);

			moves.Clear();
			data.RemoveAt(0);
			Assert.Equal(new[] { (1, 0), (2, 1), (3, 2) }, moves);
			Assert.Equal(2, repeater.GetElementIndex(last));
		});
	}

	[Fact]
	public void Changing_the_items_relayouts_the_elements()
	{
		Run(() =>
		{
			var data = new ObservableCollection<int> { 0, 1 };
			var repeater = new ItemsRepeater { ItemsSource = data, ItemTemplate = Boxes(50, 30) };
			using var harness = new LayoutHarness(repeater, 200, 300);
			data.Insert(0, 7);
			var inserted = repeater.TryGetElement(0);
			Assert.True(LayoutHarness.Pump(() => harness.Allocation(repeater.TryGetElement(2)).Y > 59));
			AssertRect(harness.Allocation(inserted), 0, 0, 50, 30);
			AssertRect(harness.Allocation(repeater.TryGetElement(2)), 0, 60, 50, 30);
		});
	}

	[Fact]
	public void Elements_without_a_template_are_shown_as_they_are_and_other_items_as_text()
	{
		Run(() =>
		{
			var own = new Border { Width = 12, Height = 12 };
			var repeater = new ItemsRepeater { ItemsSource = new object[] { own, "plain text", 42 } };
			Assert.Same(own, repeater.TryGetElement(0));
			Assert.Equal("plain text", Assert.IsType<TextBlock>(repeater.TryGetElement(1)).Text);
			Assert.Equal("42", Assert.IsType<TextBlock>(repeater.TryGetElement(2)).Text);
		});
	}

	[Fact]
	public void A_template_selector_and_a_custom_factory_build_the_elements()
	{
		Run(() =>
		{
			var selector = new PickBySize { Small = Boxes(10, 10), Large = Boxes(40, 40) };
			var repeater = new ItemsRepeater { ItemsSource = new[] { 1, 100 }, ItemTemplate = selector };
			Assert.Equal(10, ((FrameworkElement)repeater.TryGetElement(0)).Width);
			Assert.Equal(40, ((FrameworkElement)repeater.TryGetElement(1)).Width);

			var factory = new CountingFactory();
			var custom = new ItemsRepeater { ItemsSource = new[] { 5, 6 }, ItemTemplate = factory };
			Assert.Equal(2, factory.Created);
			custom.ItemsSource = null!;
			Assert.Equal(2, factory.Recycled);
		});
	}

	sealed class PickBySize : DataTemplateSelector
	{
		public DataTemplate Small { get; set; } = null!;

		public DataTemplate Large { get; set; } = null!;

		protected override DataTemplate SelectTemplateCore(object item) => (int)item > 50 ? Large : Small;
	}

	sealed class CountingFactory : IElementFactory
	{
		public int Created, Recycled;

		public UIElement GetElement(ElementFactoryGetArgs args)
		{
			Created++;
			return new TextBlock { Text = "item " + args.Data };
		}

		public void RecycleElement(ElementFactoryRecycleArgs args) => Recycled++;
	}

	[Fact]
	public void GetOrCreateElement_returns_the_element_and_rejects_a_bad_index()
	{
		Run(() =>
		{
			var repeater = Repeater(2);
			Assert.Same(repeater.TryGetElement(1), repeater.GetOrCreateElement(1));
			Assert.Equal(1, repeater.GetElementIndex(repeater.TryGetElement(1)));
			Assert.Throws<ArgumentOutOfRangeException>(() => repeater.GetOrCreateElement(2));
			Assert.Null(repeater.TryGetElement(-1));
		});
	}

	sealed class DiagonalLayout : NonVirtualizingLayout
	{
		public int Initialized, Uninitialized, ChildCount;

		protected override void InitializeForContextCore(NonVirtualizingLayoutContext context) => Initialized++;

		protected override void UninitializeForContextCore(NonVirtualizingLayoutContext context) => Uninitialized++;

		protected override Size MeasureOverride(NonVirtualizingLayoutContext context, Size availableSize)
		{
			ChildCount = context.Children.Count;
			double right = 0, bottom = 0;
			double step = 0;
			foreach (var child in context.Children)
			{
				child.Measure(availableSize);
				right = Math.Max(right, step + child.DesiredSize.Width);
				bottom = Math.Max(bottom, step + child.DesiredSize.Height);
				step += 20;
			}
			context.LayoutState = step;
			return new Size(right, bottom);
		}

		protected override Size ArrangeOverride(NonVirtualizingLayoutContext context, Size finalSize)
		{
			Assert.Equal(context.Children.Count * 20.0, context.LayoutState);
			double step = 0;
			foreach (var child in context.Children)
			{
				child.Arrange(new Rect(step, step, child.DesiredSize.Width, child.DesiredSize.Height));
				step += 20;
			}
			return finalSize;
		}

		public void Poke() => InvalidateMeasure();
	}

	[Fact]
	public void A_custom_NonVirtualizingLayout_arranges_the_children_of_its_context()
	{
		Run(() =>
		{
			var layout = new DiagonalLayout();
			var repeater = Repeater(3, layout, 30, 10);
			Assert.Equal(1, layout.Initialized);
			using var harness = new LayoutHarness(repeater, 200, 200);
			Assert.Equal(3, layout.ChildCount);
			AssertRect(harness.Allocation(repeater.TryGetElement(0)), 0, 0, 30, 10);
			AssertRect(harness.Allocation(repeater.TryGetElement(2)), 40, 40, 30, 10);

			repeater.Layout = new StackLayout();
			Assert.Equal(1, layout.Uninitialized);
		});
	}

	sealed class ReverseLayout : VirtualizingLayout
	{
		public readonly List<NotifyCollectionChangedAction> Changes = new List<NotifyCollectionChangedAction>();
		public Rect Realization;

		protected override Size MeasureOverride(VirtualizingLayoutContext context, Size availableSize)
		{
			Realization = context.RealizationRect;
			double y = 0;
			for (int i = context.ItemCount - 1; i >= 0; i--)
			{
				var element = context.GetOrCreateElementAt(i);
				element.Measure(availableSize);
				y += element.DesiredSize.Height;
			}
			return new Size(availableSize.Width, y);
		}

		protected override Size ArrangeOverride(VirtualizingLayoutContext context, Size finalSize)
		{
			double y = 0;
			for (int i = context.ItemCount - 1; i >= 0; i--)
			{
				var element = context.GetOrCreateElementAt(i);
				Assert.Equal((int)context.GetItemAt(i), i);
				element.Arrange(new Rect(0, y, finalSize.Width, element.DesiredSize.Height));
				y += element.DesiredSize.Height;
			}
			return finalSize;
		}

		protected override void OnItemsChangedCore(
			VirtualizingLayoutContext context, object source, NotifyCollectionChangedEventArgs args) =>
			Changes.Add(args.Action);
	}

	[Fact]
	public void A_custom_VirtualizingLayout_uses_the_item_index_API_and_hears_about_item_changes()
	{
		Run(() =>
		{
			var data = new ObservableCollection<int> { 0, 1, 2 };
			var layout = new ReverseLayout();
			var repeater = new ItemsRepeater { ItemsSource = data, ItemTemplate = Boxes(50, 30), Layout = layout };
			using var harness = new LayoutHarness(repeater, 200, 200);
			AssertRect(harness.Allocation(repeater.TryGetElement(2)), 0, 0, 50, 30);
			AssertRect(harness.Allocation(repeater.TryGetElement(0)), 0, 60, 50, 30);
			Assert.True(double.IsPositiveInfinity(layout.Realization.Width));

			data.Add(3);
			Assert.Equal(new[] { NotifyCollectionChangedAction.Add }, layout.Changes);
		});
	}

	[Fact]
	public void A_layout_of_the_wrong_kind_is_rejected_by_its_context()
	{
		Run(() =>
		{
			var layout = new StackLayout();
			Assert.Throws<ArgumentException>(() => layout.Measure(new NonVirtualizingLayoutContext(), default));
		});
	}

	[Fact]
	public void Replacing_the_ItemsSource_stops_the_old_view_following_the_collection()
	{
		Run(() =>
		{
			var list = new ObservableCollection<string> { "x" };
			var repeater = new ItemsRepeater { ItemsSource = list };
			var first = repeater.ItemsSourceView;
			int raised = 0;
			first.CollectionChanged += (s, e) => raised++;
			repeater.ItemsSource = new List<string> { "y" };
			list.Add("z");
			Assert.Equal(0, raised);

			var shared = new ItemsSourceView(list);
			int sharedRaised = 0;
			shared.CollectionChanged += (s, e) => sharedRaised++;
			repeater.ItemsSource = shared;
			repeater.ItemsSource = null!;
			list.Add("w");
			Assert.Equal(1, sharedRaised);
		});
	}

	[Fact]
	public void ItemsSourceView_reads_lists_enumerables_and_forwards_changes()
	{
		Run(() =>
		{
			var list = new ObservableCollection<string> { "x", "y" };
			var view = new ItemsSourceView(list);
			Assert.Equal(2, view.Count);
			Assert.Equal("y", view.GetAt(1));
			Assert.Equal(1, view.IndexOf("y"));
			Assert.False(view.HasKeyIndexMapping);
			Assert.Throws<NotSupportedException>(() => view.KeyFromIndex(0));
			NotifyCollectionChangedAction? seen = null;
			view.CollectionChanged += (s, e) => seen = e.Action;
			list.Add("z");
			Assert.Equal(NotifyCollectionChangedAction.Add, seen);
			Assert.Equal(3, view.Count);

			var lazy = new ItemsSourceView(Enumerable.Range(0, 4).Select(i => (object)i));
			Assert.Equal(4, lazy.Count);
			Assert.Throws<ArgumentNullException>(() => new ItemsSourceView(null!));
			Assert.Throws<ArgumentException>(() => new ItemsSourceView(5));
		});
	}

	[Fact]
	public void The_Background_paints_the_repeater()
	{
		Run(() =>
		{
			var repeater = Repeater(1);
			repeater.Background = new SolidColorBrush(Color.FromArgb(255, 10, 20, 30));
			Assert.NotNull(repeater.Background);
			using var harness = new LayoutHarness(repeater, 100, 100);
			Assert.True(repeater.Peer.ActualWidth > 0);
		});
	}
}
