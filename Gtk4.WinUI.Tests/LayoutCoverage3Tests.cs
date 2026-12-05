using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>VariableSizedWrapGrid, ParallaxView, LinedFlowLayout, item transitions and the scroll host, with real GTK allocations.</summary>
public class LayoutCoverage3Tests : GtkTestBase
{
	static Border Box(double width = double.NaN, double height = double.NaN) => new Border
	{
		Background = new SolidColorBrush(Color.FromArgb(255, 0, 120, 200)), Width = width, Height = height,
	};

	static void AssertRect(Rect r, double x, double y, double w, double h)
	{
		Assert.Equal(x, r.X, 1);
		Assert.Equal(y, r.Y, 1);
		Assert.Equal(w, r.Width, 1);
		Assert.Equal(h, r.Height, 1);
	}

	// GTK allocates whole pixels.
	static void AssertNear(Rect r, double x, double y, double w, double h)
	{
		Assert.InRange(r.X, x - 1, x + 1);
		Assert.InRange(r.Y, y - 1, y + 1);
		Assert.InRange(r.Width, w - 1, w + 1);
		Assert.InRange(r.Height, h - 1, h + 1);
	}

	// The element's rectangle in the coordinate space of an ancestor, from the real widgets.
	static Rect In(UIElement ancestor, UIElement element)
	{
		Assert.True(element.Peer.Widget.ComputeBounds(ancestor.Peer.Widget, out var b), "no bounds");
		return new Rect(b.X, b.Y, b.Width, b.Height);
	}

	static VariableSizedWrapGrid Grid(int count, double itemWidth = 50, double itemHeight = 40)
	{
		var grid = new VariableSizedWrapGrid { ItemWidth = itemWidth, ItemHeight = itemHeight };
		for (int i = 0; i < count; i++)
			grid.Children.Add(Box());
		return grid;
	}

	[Fact]
	public void VariableSizedWrapGrid_defaults_and_attached_spans()
	{
		Run(() =>
		{
			var grid = new VariableSizedWrapGrid();
			Assert.Equal(Orientation.Vertical, grid.Orientation);
			Assert.True(double.IsNaN(grid.ItemWidth));
			Assert.True(double.IsNaN(grid.ItemHeight));
			Assert.Equal(-1, grid.MaximumRowsOrColumns);
			Assert.Equal(HorizontalAlignment.Left, grid.HorizontalChildrenAlignment);
			Assert.Equal(VerticalAlignment.Top, grid.VerticalChildrenAlignment);
			var box = Box();
			Assert.Equal(1, VariableSizedWrapGrid.GetRowSpan(box));
			Assert.Equal(1, VariableSizedWrapGrid.GetColumnSpan(box));
			VariableSizedWrapGrid.SetRowSpan(box, 3);
			VariableSizedWrapGrid.SetColumnSpan(box, 2);
			Assert.Equal(3, VariableSizedWrapGrid.GetRowSpan(box));
			Assert.Equal(2, VariableSizedWrapGrid.GetColumnSpan(box));
			Assert.Throws<ArgumentNullException>(() => VariableSizedWrapGrid.GetRowSpan(null!));
		});
	}

	[Fact]
	public void VariableSizedWrapGrid_vertical_flow_wraps_into_columns_at_the_height_that_fits()
	{
		Run(() =>
		{
			var grid = Grid(7);
			using var harness = new LayoutHarness(grid, 300, 130);
			for (int i = 0; i < 7; i++)
				AssertRect(harness.Allocation(grid.Children[i]), i / 3 * 50, i % 3 * 40, 50, 40);
		});
	}

	[Fact]
	public void VariableSizedWrapGrid_spans_take_several_cells_and_later_children_fill_the_first_free_spot()
	{
		Run(() =>
		{
			var grid = Grid(5);
			VariableSizedWrapGrid.SetRowSpan(grid.Children[1], 2);
			VariableSizedWrapGrid.SetColumnSpan(grid.Children[3], 2);
			using var harness = new LayoutHarness(grid, 300, 160);
			AssertRect(harness.Allocation(grid.Children[0]), 0, 0, 50, 40);
			AssertRect(harness.Allocation(grid.Children[1]), 0, 40, 50, 80);
			AssertRect(harness.Allocation(grid.Children[2]), 0, 120, 50, 40);
			AssertRect(harness.Allocation(grid.Children[3]), 50, 0, 100, 40);
			AssertRect(harness.Allocation(grid.Children[4]), 50, 40, 50, 40);
		});
	}

	[Fact]
	public void VariableSizedWrapGrid_horizontal_orientation_flows_along_rows()
	{
		Run(() =>
		{
			var grid = Grid(5);
			grid.Orientation = Orientation.Horizontal;
			VariableSizedWrapGrid.SetColumnSpan(grid.Children[1], 2);
			using var harness = new LayoutHarness(grid, 160, 300);
			AssertRect(harness.Allocation(grid.Children[0]), 0, 0, 50, 40);
			AssertRect(harness.Allocation(grid.Children[1]), 50, 0, 100, 40);
			AssertRect(harness.Allocation(grid.Children[2]), 0, 40, 50, 40);
			AssertRect(harness.Allocation(grid.Children[3]), 50, 40, 50, 40);
			AssertRect(harness.Allocation(grid.Children[4]), 100, 40, 50, 40);
		});
	}

	[Fact]
	public void VariableSizedWrapGrid_MaximumRowsOrColumns_limits_the_line()
	{
		Run(() =>
		{
			var grid = Grid(5);
			grid.MaximumRowsOrColumns = 2;
			using var harness = new LayoutHarness(grid, 300, 400);
			for (int i = 0; i < 5; i++)
				AssertRect(harness.Allocation(grid.Children[i]), i / 2 * 50, i % 2 * 40, 50, 40);
			grid.MaximumRowsOrColumns = 4;
			Assert.True(LayoutHarness.Pump(() => harness.Allocation(grid.Children[4]).X < 60));
			AssertRect(harness.Allocation(grid.Children[4]), 50, 0, 50, 40);
		});
	}

	[Fact]
	public void VariableSizedWrapGrid_a_NaN_cell_is_the_largest_single_cell_child_and_alignment_places_the_block()
	{
		Run(() =>
		{
			var grid = new VariableSizedWrapGrid();
			grid.Children.Add(Box(30, 20));
			var wide = Box(80, 30);
			VariableSizedWrapGrid.SetColumnSpan(wide, 2);
			grid.Children.Add(wide);
			using var harness = new LayoutHarness(grid, 400, 100);
			// The cell is 40 wide (the wide child needs 80 over two columns) and 30 high; a fixed size child is centred in it.
			AssertRect(harness.Allocation(grid.Children[0]), 5, 5, 30, 20);
			AssertRect(harness.Allocation(grid.Children[1]), 0, 30, 80, 30);

			grid.HorizontalChildrenAlignment = HorizontalAlignment.Right;
			grid.VerticalChildrenAlignment = VerticalAlignment.Bottom;
			Assert.True(LayoutHarness.Pump(() => harness.Allocation(grid.Children[0]).X > 100));
			AssertRect(harness.Allocation(grid.Children[0]), 325, 45, 30, 20);
		});
	}

	[Fact]
	public void VariableSizedWrapGrid_changing_a_span_relayouts_and_collapsed_children_take_no_cell()
	{
		Run(() =>
		{
			var grid = Grid(3);
			using var harness = new LayoutHarness(grid, 300, 130);
			AssertRect(harness.Allocation(grid.Children[2]), 0, 80, 50, 40);
			VariableSizedWrapGrid.SetRowSpan(grid.Children[0], 2);
			Assert.True(LayoutHarness.Pump(() => harness.Allocation(grid.Children[2]).X > 40));
			AssertRect(harness.Allocation(grid.Children[2]), 50, 0, 50, 40);
			grid.Children[1].Visibility = Visibility.Collapsed;
			Assert.True(LayoutHarness.Pump(() => harness.Allocation(grid.Children[2]).X < 40));
			AssertRect(harness.Allocation(grid.Children[2]), 0, 80, 50, 40);
		});
	}

	static ScrollViewer ParallaxHost(out ParallaxView parallax, double childHeight = 160)
	{
		parallax = new ParallaxView { Height = 100, Child = Box(double.NaN, childHeight) };
		var stack = new StackPanel();
		stack.Children.Add(parallax);
		stack.Children.Add(Box(double.NaN, 1000));
		var scroll = new ScrollViewer { Content = stack };
		parallax.Source = scroll;
		return scroll;
	}

	[Fact]
	public void ParallaxView_defaults()
	{
		Run(() =>
		{
			var view = new ParallaxView();
			Assert.Null(view.Child);
			Assert.Null(view.Source);
			Assert.Equal(0, view.VerticalShift);
			Assert.Equal(0, view.HorizontalShift);
			Assert.True(view.IsVerticalShiftClamped);
			Assert.True(view.IsHorizontalShiftClamped);
			Assert.Equal(1, view.MaxVerticalShiftRatio);
			Assert.Equal(1, view.MaxHorizontalShiftRatio);
			Assert.Equal(ParallaxSourceOffsetKind.Relative, view.VerticalSourceOffsetKind);
			Assert.Equal(ParallaxSourceOffsetKind.Relative, view.HorizontalSourceOffsetKind);
			Assert.Equal(0, view.VerticalSourceStartOffset);
			Assert.Equal(0, view.VerticalSourceEndOffset);
			view.RefreshAutomaticHorizontalOffsets();
			view.RefreshAutomaticVerticalOffsets();
		});
	}

	[Fact]
	public void ParallaxView_moves_its_child_as_the_source_scrolls_over_the_range_and_holds_at_the_ends()
	{
		Run(() =>
		{
			var scroll = ParallaxHost(out var parallax);
			parallax.VerticalShift = 50;
			using var harness = new LayoutHarness(scroll, 300, 200);
			var child = parallax.Child;
			Assert.Equal(0, In(parallax, child).Y, 1);
			Assert.Equal(160, In(parallax, child).Height, 1);

			var peer = (System.Windows.Controls.ScrollViewer)scroll.Peer;
			peer.ScrollToVerticalOffset(50);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(In(parallax, child).Y + 25) < 0.5));
			peer.ScrollToVerticalOffset(100);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(In(parallax, child).Y + 50) < 0.5));
			peer.ScrollToVerticalOffset(400);
			Assert.True(LayoutHarness.Pump(() => peer.VerticalOffset > 399));
			Assert.Equal(-50, In(parallax, child).Y, 1);
			peer.ScrollToVerticalOffset(0);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(In(parallax, child).Y) < 0.5));
		});
	}

	[Fact]
	public void ParallaxView_is_limited_by_the_child_excess_and_by_the_shift_ratio_unless_unclamped()
	{
		Run(() =>
		{
			var scroll = ParallaxHost(out var parallax, childHeight: 120);
			parallax.VerticalShift = 50;
			using var harness = new LayoutHarness(scroll, 300, 200);
			var peer = (System.Windows.Controls.ScrollViewer)scroll.Peer;
			peer.ScrollToVerticalOffset(100);
			// The child is only 20 taller than the view: the shift is clamped to that.
			Assert.True(LayoutHarness.Pump(() => Math.Abs(In(parallax, parallax.Child).Y + 20) < 0.5));
			parallax.IsVerticalShiftClamped = false;
			Assert.True(LayoutHarness.Pump(() => Math.Abs(In(parallax, parallax.Child).Y + 50) < 0.5));
			parallax.MaxVerticalShiftRatio = 0.1;
			// At most 0.1 of the 100 the source scrolled over the range.
			Assert.True(LayoutHarness.Pump(() => Math.Abs(In(parallax, parallax.Child).Y + 10) < 0.5));
		});
	}

	[Fact]
	public void ParallaxView_absolute_offsets_define_the_range_and_the_kind_can_change()
	{
		Run(() =>
		{
			var scroll = ParallaxHost(out var parallax);
			parallax.VerticalShift = 40;
			parallax.VerticalSourceOffsetKind = ParallaxSourceOffsetKind.Absolute;
			parallax.VerticalSourceStartOffset = 100;
			parallax.VerticalSourceEndOffset = 300;
			using var harness = new LayoutHarness(scroll, 300, 200);
			var peer = (System.Windows.Controls.ScrollViewer)scroll.Peer;
			peer.ScrollToVerticalOffset(50);
			Assert.True(LayoutHarness.Pump(() => peer.VerticalOffset > 49));
			Assert.Equal(0, In(parallax, parallax.Child).Y, 1);
			peer.ScrollToVerticalOffset(200);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(In(parallax, parallax.Child).Y + 20) < 0.5));
			peer.ScrollToVerticalOffset(300);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(In(parallax, parallax.Child).Y + 40) < 0.5));
		});
	}

	[Fact]
	public void ParallaxView_without_a_shift_or_a_source_does_not_move_and_follows_a_new_source()
	{
		Run(() =>
		{
			var scroll = ParallaxHost(out var parallax);
			using var harness = new LayoutHarness(scroll, 300, 200);
			var peer = (System.Windows.Controls.ScrollViewer)scroll.Peer;
			peer.ScrollToVerticalOffset(60);
			Assert.True(LayoutHarness.Pump(() => peer.VerticalOffset > 59));
			Assert.Equal(0, In(parallax, parallax.Child).Y, 1);

			parallax.VerticalShift = 50;
			Assert.True(LayoutHarness.Pump(() => In(parallax, parallax.Child).Y < -20));
			parallax.Source = null!;
			Assert.True(LayoutHarness.Pump(() => Math.Abs(In(parallax, parallax.Child).Y) < 0.5));
		});
	}

	// Items that have no size of their own: the layout decides it from the aspect ratio the handler gives.
	static ItemsRepeater LinedRepeater(int count, LinedFlowLayout layout, double aspect = 2)
	{
		layout.ItemsInfoRequested += (s, e) =>
			e.SetDesiredAspectRatios(Enumerable.Repeat(aspect, e.ItemsRangeRequestedLength).ToArray());
		return NaturalRepeater(count, layout, double.NaN, double.NaN);
	}

	static ItemsRepeater NaturalRepeater(int count, LinedFlowLayout layout, double w, double h) => new ItemsRepeater
	{
		ItemsSource = Enumerable.Range(0, count).ToList(),
		ItemTemplate = new DataTemplate { TreeFactory = _ => Box(w, h) },
		Layout = layout,
	};

	[Fact]
	public void LinedFlowLayout_defaults()
	{
		Run(() =>
		{
			var layout = new LinedFlowLayout();
			Assert.True(double.IsNaN(layout.LineHeight));
			Assert.Equal(0, layout.LineSpacing);
			Assert.Equal(0, layout.MinItemSpacing);
			Assert.Equal(0, layout.ActualLineHeight);
			Assert.Equal(LinedFlowLayoutItemsJustification.Start, layout.ItemsJustification);
			Assert.Equal(LinedFlowLayoutItemsStretch.None, layout.ItemsStretch);
			Assert.Equal(IndexBasedLayoutOrientation.LeftToRight, layout.IndexBasedLayoutOrientation);
			Assert.Throws<ArgumentOutOfRangeException>(() => layout.LockItemToLine(0));
		});
	}

	[Fact]
	public void LinedFlowLayout_scales_items_to_the_line_height_and_wraps_lines()
	{
		Run(() =>
		{
			// 100x50 elements have aspect 2: at a line height of 25 each is 50 wide.
			var layout = new LinedFlowLayout { LineHeight = 25, MinItemSpacing = 10, LineSpacing = 5 };
			var repeater = LinedRepeater(7, layout);
			using var harness = new LayoutHarness(repeater, 190, 400);
			// 3 items per line: 3 * 50 + 2 * 10 = 170, a fourth would need 230.
			for (int i = 0; i < 7; i++)
				AssertRect(harness.Allocation(repeater.TryGetElement(i)), i % 3 * 60, i / 3 * 30, 50, 25);
			Assert.Equal(25, layout.ActualLineHeight);
			var free = LinedRepeater(7, new LinedFlowLayout { LineHeight = 25, MinItemSpacing = 10, LineSpacing = 5 });
			free.Measure(new Size(190, double.PositiveInfinity));
			Assert.Equal(3 * 25 + 2 * 5, free.DesiredSize.Height, 1);
		});
	}

	[Fact]
	public void LinedFlowLayout_without_a_line_height_uses_the_first_item_and_an_unbounded_width_gives_one_line()
	{
		Run(() =>
		{
			var layout = new LinedFlowLayout { MinItemSpacing = 4 };
			var repeater = NaturalRepeater(4, layout, 100, 50);
			using var harness = new LayoutHarness(repeater, 250, 200);
			Assert.Equal(50, layout.ActualLineHeight);
			// 100 + 4 + 100 = 204 fits 250, the third item starts a new line.
			AssertRect(harness.Allocation(repeater.TryGetElement(1)), 104, 0, 100, 50);
			AssertRect(harness.Allocation(repeater.TryGetElement(2)), 0, 50, 100, 50);
			var free = NaturalRepeater(4, new LinedFlowLayout { MinItemSpacing = 4 }, 100, 50);
			free.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(4 * 100 + 3 * 4, free.DesiredSize.Width, 1);
			Assert.Equal(50, free.DesiredSize.Height, 1);
		});
	}

	[Fact]
	public void LinedFlowLayout_Fill_stretches_every_line_but_the_last_and_justification_places_the_rest()
	{
		Run(() =>
		{
			var layout = new LinedFlowLayout
			{
				LineHeight = 25, MinItemSpacing = 10, ItemsStretch = LinedFlowLayoutItemsStretch.Fill,
			};
			var repeater = LinedRepeater(4, layout);
			using var harness = new LayoutHarness(repeater, 190, 200);
			// The first line holds three items scaled from 50 to (190 - 20) / 3 wide.
			double w = (190 - 20) / 3.0;
			AssertNear(harness.Allocation(repeater.TryGetElement(0)), 0, 0, w, 25);
			AssertNear(harness.Allocation(repeater.TryGetElement(2)), 2 * (w + 10), 0, w, 25);
			// The last line keeps its proportions.
			AssertRect(harness.Allocation(repeater.TryGetElement(3)), 0, 25, 50, 25);

			layout.ItemsStretch = LinedFlowLayoutItemsStretch.None;
			layout.ItemsJustification = LinedFlowLayoutItemsJustification.Center;
			Assert.True(LayoutHarness.Pump(() => Math.Abs(harness.Allocation(repeater.TryGetElement(3)).X - 70) < 0.5));
			layout.ItemsJustification = LinedFlowLayoutItemsJustification.End;
			Assert.True(LayoutHarness.Pump(() => Math.Abs(harness.Allocation(repeater.TryGetElement(3)).X - 140) < 0.5));
			layout.ItemsJustification = LinedFlowLayoutItemsJustification.SpaceBetween;
			Assert.True(LayoutHarness.Pump(() => Math.Abs(harness.Allocation(repeater.TryGetElement(2)).X - 140) < 0.5));
		});
	}

	[Fact]
	public void LinedFlowLayout_ItemsInfoRequested_supplies_aspect_ratios_and_width_limits()
	{
		Run(() =>
		{
			var layout = new LinedFlowLayout { LineHeight = 40 };
			var requests = new List<(int Start, int Length)>();
			layout.ItemsInfoRequested += (s, e) =>
			{
				requests.Add((e.ItemsRangeStartIndex, e.ItemsRangeRequestedLength));
				e.SetDesiredAspectRatios(new[] { 1.0, 2.0, 3.0 });
				e.SetMinWidths(new[] { 0.0, 0.0, 0.0, 70.0 });
				e.MaxWidth = 100;
			};
			var repeater = NaturalRepeater(4, layout, double.NaN, double.NaN);
			using var harness = new LayoutHarness(repeater, 400, 200);
			Assert.Single(requests);
			Assert.Equal((0, 4), requests[0]);
			Assert.Equal(0, layout.RequestedRangeStartIndex);
			Assert.Equal(4, layout.RequestedRangeLength);
			// Aspect ratios 1, 2 and 3 at 40 high give 40, 80 and 120 (limited to the maximum of 100); the fourth item has
			// no ratio, so its measured one (1, the element has no size) gives 40, raised to its minimum width of 70.
			AssertRect(harness.Allocation(repeater.TryGetElement(0)), 0, 0, 40, 40);
			AssertRect(harness.Allocation(repeater.TryGetElement(1)), 40, 0, 80, 40);
			AssertRect(harness.Allocation(repeater.TryGetElement(2)), 120, 0, 100, 40);
			AssertRect(harness.Allocation(repeater.TryGetElement(3)), 220, 0, 70, 40);

			layout.InvalidateItemsInfo();
			Assert.True(LayoutHarness.Pump(() => requests.Count == 2));
		});
	}

	[Fact]
	public void LinedFlowLayout_args_validate_their_arrays()
	{
		Run(() =>
		{
			var layout = new LinedFlowLayout { LineHeight = 40 };
			Exception? error = null;
			layout.ItemsInfoRequested += (s, e) =>
			{
				try
				{
					e.SetDesiredAspectRatios(new double[10]);
				}
				catch (Exception ex)
				{
					error = ex;
				}
				Assert.Throws<ArgumentNullException>(() => e.SetMinWidths(null!));
			};
			var repeater = LinedRepeater(2, layout);
			using var harness = new LayoutHarness(repeater, 200, 100);
			Assert.IsType<ArgumentException>(error);
		});
	}

	[Fact]
	public void LinedFlowLayout_LockItemToLine_reports_the_line_and_ItemsUnlocked_follows_a_change()
	{
		Run(() =>
		{
			var layout = new LinedFlowLayout { LineHeight = 25 };
			var items = new ObservableCollection<int>(Enumerable.Range(0, 7));
			var repeater = new ItemsRepeater
			{
				ItemsSource = items, ItemTemplate = new DataTemplate { TreeFactory = _ => Box(100, 50) }, Layout = layout,
			};
			using var harness = new LayoutHarness(repeater, 190, 300);
			Assert.Equal(0, layout.LockItemToLine(0));
			Assert.Equal(1, layout.LockItemToLine(4));
			Assert.Equal(2, layout.LockItemToLine(6));
			Assert.Throws<ArgumentOutOfRangeException>(() => layout.LockItemToLine(7));
			int unlocked = 0;
			layout.ItemsUnlocked += (s, e) => unlocked++;
			items.Add(7);
			Assert.Equal(1, unlocked);
			items.Add(8);
			Assert.Equal(1, unlocked);
			layout.LockItemToLine(0);
			layout.InvalidateItemsInfo();
			Assert.Equal(2, unlocked);
		});
	}

	[Fact]
	public void LinedFlowLayout_works_in_an_ItemsView_and_the_transition_provider_can_be_set()
	{
		Run(() =>
		{
			var view = new ItemsView
			{
				ItemsSource = Enumerable.Range(0, 3).ToList(),
				Layout = new LinedFlowLayout { LineHeight = 25 },
				ItemTemplate = new DataTemplate { TreeFactory = _ => Box(100, 50) },
				ItemTransitionProvider = new LinedFlowLayoutItemCollectionTransitionProvider(),
			};
			Assert.IsType<LinedFlowLayout>(view.Layout);
			Assert.IsType<LinedFlowLayoutItemCollectionTransitionProvider>(view.ItemTransitionProvider);
			using var harness = new LayoutHarness(view, 300, 200);
			Assert.NotNull(view);
		});
	}

	sealed class Recorder : ItemCollectionTransitionProvider
	{
		public List<ItemCollectionTransition> Started = new List<ItemCollectionTransition>();
		public List<ItemCollectionTransition> Asked = new List<ItemCollectionTransition>();
		public Func<ItemCollectionTransition, bool> Accept = _ => true;
		public bool Complete;

		protected override bool ShouldAnimateCore(ItemCollectionTransition transition)
		{
			Asked.Add(transition);
			return Accept(transition);
		}

		protected override void StartTransitions(IList<ItemCollectionTransition> transitions)
		{
			Started.AddRange(transitions);
			if (Complete)
				base.StartTransitions(transitions);
		}
	}

	static ItemsRepeater Transitioning(ObservableCollection<int> items, Recorder provider) => new ItemsRepeater
	{
		ItemsSource = items,
		ItemTemplate = new DataTemplate { TreeFactory = _ => Box(60, 30) },
		ItemTransitionProvider = provider,
	};

	[Fact]
	public void ItemTransitionProvider_is_not_asked_for_the_first_population()
	{
		Run(() =>
		{
			var provider = new Recorder();
			var repeater = Transitioning(new ObservableCollection<int> { 0, 1, 2 }, provider);
			Assert.Same(provider, repeater.ItemTransitionProvider);
			using var harness = new LayoutHarness(repeater, 200, 300);
			Assert.Empty(provider.Asked);
			Assert.Empty(provider.Started);
		});
	}

	[Fact]
	public void ItemTransitionProvider_gets_an_Add_for_the_new_element_and_Moves_for_the_elements_it_pushed()
	{
		Run(() =>
		{
			var provider = new Recorder();
			var items = new ObservableCollection<int> { 0, 1, 2 };
			var repeater = Transitioning(items, provider);
			using var harness = new LayoutHarness(repeater, 200, 300);

			items.Insert(1, 9);
			Assert.True(LayoutHarness.Pump(() => provider.Started.Count >= 3));
			var add = provider.Started.Single(t => t.Operation == ItemCollectionTransitionOperation.Add);
			Assert.Equal(ItemCollectionTransitionTriggers.CollectionChangeAdd, add.Triggers);
			AssertRect(add.NewBounds, 0, 30, 200, 30);
			Assert.False(add.HasStarted);
			var moves = provider.Started.Where(t => t.Operation == ItemCollectionTransitionOperation.Move).ToList();
			Assert.Equal(2, moves.Count);
			Assert.All(moves, m => Assert.Equal(ItemCollectionTransitionTriggers.LayoutTransition, m.Triggers));
			Assert.Contains(moves, m => m.OldBounds.Y == 30 && m.NewBounds.Y == 60);
			Assert.Contains(moves, m => m.OldBounds.Y == 60 && m.NewBounds.Y == 90);
		});
	}

	[Fact]
	public void ItemTransitionProvider_gets_a_Remove_with_the_last_bounds()
	{
		Run(() =>
		{
			var provider = new Recorder();
			var items = new ObservableCollection<int> { 0, 1, 2 };
			var repeater = Transitioning(items, provider);
			using var harness = new LayoutHarness(repeater, 200, 300);
			items.RemoveAt(0);
			Assert.True(LayoutHarness.Pump(() => provider.Started.Count >= 3));
			var remove = provider.Started.Single(t => t.Operation == ItemCollectionTransitionOperation.Remove);
			Assert.Equal(ItemCollectionTransitionTriggers.CollectionChangeRemove, remove.Triggers);
			AssertRect(remove.OldBounds, 0, 0, 200, 30);
			Assert.Equal(2, provider.Started.Count(t => t.Operation == ItemCollectionTransitionOperation.Move));
		});
	}

	[Fact]
	public void ItemTransitionProvider_gets_no_Add_for_an_element_removed_before_the_next_arrange()
	{
		Run(() =>
		{
			var provider = new Recorder();
			var items = new ObservableCollection<int> { 0, 1, 2 };
			var repeater = Transitioning(items, provider);
			using var harness = new LayoutHarness(repeater, 200, 300);
			items.Add(7);
			items.RemoveAt(3);
			LayoutHarness.Pump(() => false, 300);
			Assert.DoesNotContain(provider.Started, t => t.Operation == ItemCollectionTransitionOperation.Add);
			Assert.DoesNotContain(provider.Asked, t => t.Operation == ItemCollectionTransitionOperation.Add);
		});
	}

	[Fact]
	public void ItemTransitionProvider_Reset_and_filtering_by_ShouldAnimateCore()
	{
		Run(() =>
		{
			var provider = new Recorder { Accept = t => t.Operation == ItemCollectionTransitionOperation.Add };
			var items = new ObservableCollection<int> { 0, 1, 2 };
			var repeater = Transitioning(items, provider);
			using var harness = new LayoutHarness(repeater, 200, 300);
			items.Clear();
			Assert.True(LayoutHarness.Pump(() => provider.Asked.Count >= 3));
			Assert.Equal(3, provider.Asked.Count);
			Assert.All(provider.Asked, t => Assert.Equal(ItemCollectionTransitionTriggers.CollectionChangeReset, t.Triggers));
			Assert.Empty(provider.Started);
			items.Add(5);
			Assert.True(LayoutHarness.Pump(() => provider.Started.Count == 1));
			Assert.Equal(ItemCollectionTransitionOperation.Add, provider.Started[0].Operation);
		});
	}

	[Fact]
	public void ItemTransitionProvider_base_starts_and_completes_each_transition_and_raises_TransitionCompleted()
	{
		Run(() =>
		{
			var provider = new Recorder { Complete = true };
			var completed = new List<ItemCollectionTransitionCompletedEventArgs>();
			provider.TransitionCompleted += (s, e) => completed.Add(e);
			var items = new ObservableCollection<int> { 0 };
			var repeater = Transitioning(items, provider);
			using var harness = new LayoutHarness(repeater, 200, 300);
			items.Add(1);
			Assert.True(LayoutHarness.Pump(() => completed.Count == 1));
			Assert.Same(provider.Started[0], completed[0].Transition);
			Assert.Same(repeater.TryGetElement(1), completed[0].Element);
			Assert.True(completed[0].Transition.HasStarted);
		});
	}

	[Fact]
	public void ItemCollectionTransition_Start_is_idempotent_and_Complete_raises_once()
	{
		Run(() =>
		{
			var provider = new Recorder();
			var items = new ObservableCollection<int> { 0 };
			var repeater = Transitioning(items, provider);
			using var harness = new LayoutHarness(repeater, 200, 300);
			items.Add(1);
			Assert.True(LayoutHarness.Pump(() => provider.Started.Count == 1));
			var transition = provider.Started[0];
			int completed = 0;
			provider.TransitionCompleted += (s, e) => completed++;
			var progress = transition.Start();
			Assert.Same(progress, transition.Start());
			Assert.Same(transition, progress.Transition);
			Assert.Same(repeater.TryGetElement(1), progress.Element);
			progress.Complete();
			progress.Complete();
			Assert.Equal(1, completed);
			Assert.Throws<ArgumentNullException>(() => provider.ShouldAnimate(null!));
			Assert.Throws<ArgumentNullException>(() => provider.QueueTransition(null!));
		});
	}

	[Fact]
	public void ItemsView_forwards_the_transition_provider_to_its_repeater()
	{
		Run(() =>
		{
			var provider = new Recorder();
			var items = new ObservableCollection<int> { 0 };
			var view = new ItemsView
			{
				ItemsSource = items, ItemTemplate = new DataTemplate { TreeFactory = _ => Box(60, 30) },
				ItemTransitionProvider = provider,
			};
			using var harness = new LayoutHarness(view, 200, 300);
			items.Add(1);
			Assert.True(LayoutHarness.Pump(() => provider.Started.Any(t => t.Operation == ItemCollectionTransitionOperation.Add)));
		});
	}

	[Fact]
	public void ItemsRepeaterScrollHost_reports_the_anchor_element_at_the_anchor_ratio_and_stores_the_ratios()
	{
		Run(() =>
		{
			var items = Enumerable.Range(0, 30).ToList();
			var repeater = new ItemsRepeater
			{
				ItemsSource = items, ItemTemplate = new DataTemplate { TreeFactory = _ => Box(100, 50) },
			};
			var scroll = new ScrollViewer { Content = repeater };
			var host = new ItemsRepeaterScrollHost { ScrollViewer = scroll };
			Assert.Equal(0, host.VerticalAnchorRatio);
			Assert.Equal(0, host.HorizontalAnchorRatio);
			Assert.Same(scroll, host.ScrollViewer);
			using var harness = new LayoutHarness(host, 200, 200);
			var peer = (System.Windows.Controls.ScrollViewer)scroll.Peer;
			Assert.True(LayoutHarness.Pump(() => peer.ScrollableHeight > 1000));
			Assert.Same(repeater.TryGetElement(0), host.CurrentAnchor);
			peer.ScrollToVerticalOffset(510);
			Assert.True(LayoutHarness.Pump(() => ReferenceEquals(host.CurrentAnchor, repeater.TryGetElement(10))));
			host.VerticalAnchorRatio = 1;
			Assert.Same(repeater.TryGetElement(14), host.CurrentAnchor);
			Assert.Null(new ItemsRepeaterScrollHost().CurrentAnchor);
		});
	}

	[Fact]
	public void ItemsRepeaterScrollHost_keeps_the_anchor_in_place_when_an_element_above_it_resizes()
	{
		Run(() =>
		{
			var items = Enumerable.Range(0, 30).ToList();
			var repeater = new ItemsRepeater
			{
				ItemsSource = items, ItemTemplate = new DataTemplate { TreeFactory = _ => Box(100, 50) },
			};
			var scroll = new ScrollViewer { Content = repeater };
			var host = new ItemsRepeaterScrollHost { ScrollViewer = scroll };
			using var harness = new LayoutHarness(host, 200, 200);
			var peer = (System.Windows.Controls.ScrollViewer)scroll.Peer;
			Assert.True(LayoutHarness.Pump(() => peer.ScrollableHeight > 1000));
			peer.ScrollToVerticalOffset(510);
			Assert.True(LayoutHarness.Pump(() => ReferenceEquals(host.CurrentAnchor, repeater.TryGetElement(10))));
			var anchor = repeater.TryGetElement(10);
			// Element 10 sits at 500 in the content: 10 above the top of the viewport at offset 510.
			Assert.True(LayoutHarness.Pump(() => Math.Abs(In(scroll, anchor).Y + 10) < 0.5));
			LayoutHarness.Pump(() => false, 300);

			((FrameworkElement)repeater.TryGetElement(2)).Height = 100;
			Assert.True(LayoutHarness.Pump(() => Math.Abs(peer.VerticalOffset - 560) < 0.5));
			LayoutHarness.Pump(() => false, 800);
			Assert.Equal(-10, In(scroll, anchor).Y, 1);
		});
	}
}
