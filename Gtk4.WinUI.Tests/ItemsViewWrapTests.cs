using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// A wrapping layout in an ItemsView wraps at the viewport width: the ScrollView of an ItemsView scrolls vertically by
/// default (ContentOrientation Vertical), so the inner repeater is measured to the viewport width, not unbounded.
/// </summary>
public class ItemsViewWrapTests : GtkTestBase
{
	static ItemsView Make(Layout layout, int count)
	{
		var view = new ItemsView { ItemsSource = Enumerable.Range(0, count).Select(i => "item " + i).ToList() };
		view.Layout = layout;
		view.ItemTemplate = new DataTemplate
		{
			TreeFactory = _ => new Border
			{
				Background = new SolidColorBrush(Color.FromArgb(255, 0, 90, 200)), Width = 50, Height = 30,
			},
		};
		return view;
	}

	static ItemsRepeater RepeaterOf(ItemsView view) =>
		view.ScrollView.LogicalChildrenForTests().OfType<ItemsRepeater>().Single();

	[Fact]
	public void The_ScrollView_of_an_ItemsView_scrolls_vertically_by_default()
	{
		Run(() => Assert.Equal(ScrollingContentOrientation.Vertical, new ItemsView().ScrollView.ContentOrientation));
	}

	[Fact]
	public void A_UniformGridLayout_in_an_ItemsView_wraps_at_the_viewport_width()
	{
		Run(() =>
		{
			var view = Make(new UniformGridLayout { MinColumnSpacing = 10, MinRowSpacing = 4 }, 7);
			using var harness = new LayoutHarness(view, 190, 300);
			var repeater = RepeaterOf(view);
			// 190 wide: three cells of 50 and two gaps of 10 fit (170), four do not (230).
			var third = harness.Allocation(repeater.TryGetElement(2));
			var fourth = harness.Allocation(repeater.TryGetElement(3));
			Assert.Equal(120, third.X, 1);
			Assert.Equal(0, fourth.X, 1);
			Assert.Equal(34, fourth.Y - third.Y, 1);
			Assert.True(view.ScrollView.ExtentWidth <= 190.5, "the content is wider than the viewport");
		});
	}

	[Fact]
	public void A_horizontal_wrapping_layout_with_MaximumRowsOrColumns_wraps_at_the_viewport_width()
	{
		Run(() =>
		{
			var view = Make(new UniformGridLayout { MaximumRowsOrColumns = 2 }, 6);
			using var harness = new LayoutHarness(view, 400, 300);
			var repeater = RepeaterOf(view);
			Assert.Equal(50, harness.Allocation(repeater.TryGetElement(1)).X, 1);
			Assert.Equal(0, harness.Allocation(repeater.TryGetElement(2)).X, 1);
			Assert.Equal(30, harness.Allocation(repeater.TryGetElement(2)).Y, 1);
		});
	}

	[Fact]
	public void With_ContentOrientation_Both_a_wrapping_layout_does_not_wrap_and_scrolls_horizontally()
	{
		Run(() =>
		{
			var view = Make(new UniformGridLayout { MinColumnSpacing = 10 }, 7);
			view.ScrollView.ContentOrientation = ScrollingContentOrientation.Both;
			using var harness = new LayoutHarness(view, 190, 300);
			var repeater = RepeaterOf(view);
			Assert.Equal(0, harness.Allocation(repeater.TryGetElement(6)).Y, 1);
			Assert.True(LayoutHarness.Pump(() => view.ScrollView.ExtentWidth > 300), "no horizontal extent");
		});
	}

	[Fact]
	public void With_ContentOrientation_Horizontal_the_content_is_measured_to_the_viewport_height()
	{
		Run(() =>
		{
			var view = Make(new StackLayout { Orientation = Orientation.Horizontal }, 12);
			view.ScrollView.ContentOrientation = ScrollingContentOrientation.Horizontal;
			using var harness = new LayoutHarness(view, 190, 100);
			Assert.True(LayoutHarness.Pump(() => view.ScrollView.ExtentWidth >= 600), "no horizontal extent");
			Assert.Equal(0, view.ScrollView.ScrollableHeight, 1);
		});
	}

	/// <summary>A FlowLayout-like layout: left to right, wrapping when the next child would pass the available width.</summary>
	sealed class FlowLikeLayout : NonVirtualizingLayout
	{
		protected override Windows.Foundation.Size MeasureOverride(NonVirtualizingLayoutContext context,
			Windows.Foundation.Size availableSize)
		{
			double x = 0, y = 0, rowHeight = 0, width = 0;
			foreach (var child in context.Children)
			{
				child.Measure(availableSize);
				var size = child.DesiredSize;
				if (x > 0 && x + size.Width > availableSize.Width)
				{
					x = 0;
					y += rowHeight;
					rowHeight = 0;
				}
				x += size.Width;
				width = System.Math.Max(width, x);
				rowHeight = System.Math.Max(rowHeight, size.Height);
			}
			return new Windows.Foundation.Size(width, y + rowHeight);
		}

		protected override Windows.Foundation.Size ArrangeOverride(NonVirtualizingLayoutContext context,
			Windows.Foundation.Size finalSize)
		{
			double x = 0, y = 0, rowHeight = 0;
			foreach (var child in context.Children)
			{
				var size = child.DesiredSize;
				if (x > 0 && x + size.Width > finalSize.Width)
				{
					x = 0;
					y += rowHeight;
					rowHeight = 0;
				}
				child.Arrange(new Windows.Foundation.Rect(x, y, size.Width, size.Height));
				x += size.Width;
				rowHeight = System.Math.Max(rowHeight, size.Height);
			}
			return finalSize;
		}
	}

	[Fact]
	public void A_custom_flow_layout_in_an_ItemsView_wraps_at_the_viewport_width()
	{
		Run(() =>
		{
			var view = Make(new FlowLikeLayout(), 7);
			using var harness = new LayoutHarness(view, 160, 300);
			var repeater = RepeaterOf(view);
			Assert.Equal(100, harness.Allocation(repeater.TryGetElement(2)).X, 1);
			Assert.Equal(0, harness.Allocation(repeater.TryGetElement(3)).X, 1);
			Assert.Equal(30, harness.Allocation(repeater.TryGetElement(3)).Y, 1);
		});
	}
}
