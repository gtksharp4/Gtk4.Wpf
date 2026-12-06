using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// MeasureOverride and ArrangeOverride are called for every FrameworkElement in WinUI: for a Panel subclass at any
/// depth and for a Control that overrides them to lay its template out.
/// </summary>
public class LayoutOverridesDepthTests : GtkTestBase
{
	class RowPanel : Panel
	{
		protected override Size MeasureOverride(Size availableSize)
		{
			double height = 0;
			foreach (UIElement child in Children)
			{
				child.Measure(new Size(50, availableSize.Height));
				height = System.Math.Max(height, child.DesiredSize.Height);
			}
			return new Size(50 * Children.Count, height);
		}

		protected override Size ArrangeOverride(Size finalSize)
		{
			double x = 0;
			foreach (UIElement child in Children)
			{
				child.Arrange(new Rect(x, 0, 50, finalSize.Height));
				x += 50;
			}
			return finalSize;
		}
	}

	/// <summary>Overrides nothing itself; the overrides come from two levels up.</summary>
	sealed class InheritingRowPanel : RowPanel
	{
	}

	/// <summary>A second level that overrides and extends the first one (a 10 px lead-in).</summary>
	sealed class LeadInRowPanel : RowPanel
	{
		protected override Size MeasureOverride(Size availableSize)
		{
			var size = base.MeasureOverride(availableSize);
			return new Size(size.Width + 10, size.Height);
		}

		protected override Size ArrangeOverride(Size finalSize)
		{
			double x = 10;
			foreach (UIElement child in Children)
			{
				child.Arrange(new Rect(x, 0, 50, finalSize.Height));
				x += 50;
			}
			return finalSize;
		}
	}

	static Border Box(double width, double height) => new Border
	{
		Background = new SolidColorBrush(Color.FromArgb(255, 200, 0, 0)),
		Width = width, Height = height,
		HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
	};

	[Fact]
	public void A_panel_that_inherits_the_overrides_from_a_base_panel_lays_its_children_out()
	{
		Run(() =>
		{
			var a = Box(20, 30);
			var b = Box(20, 10);
			var panel = new InheritingRowPanel { HorizontalAlignment = HorizontalAlignment.Left };
			panel.Children.Add(a);
			panel.Children.Add(b);
			using var harness = new LayoutHarness(panel, 300, 200);
			Assert.Equal(0, harness.Allocation(a).X, 1);
			Assert.Equal(50, harness.Allocation(b).X, 1);
		});
	}

	[Fact]
	public void A_second_level_panel_calls_the_first_level_override_through_base()
	{
		Run(() =>
		{
			var a = Box(20, 30);
			var b = Box(20, 10);
			var panel = new LeadInRowPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
			panel.Children.Add(a);
			panel.Children.Add(b);
			var holder = new Grid();
			holder.Children.Add(panel);
			using var harness = new LayoutHarness(holder, 400, 200);
			Assert.Equal(110, panel.ActualWidth, 1);
			Assert.Equal(10, harness.Allocation(a).X, 1);
			Assert.Equal(60, harness.Allocation(b).X, 1);
		});
	}

	/// <summary>A control whose override measures and arranges its template root inside a 10 px frame.</summary>
	sealed class FramedControl : Control
	{
		public Size LastAvailable;

		public FramedControl()
		{
			Template = GtkTemplateRuntime.CreateControlTemplate(typeof(FramedControl), _ => new Border
			{
				Name = "Root", Width = 60, Height = 40,
				Background = new SolidColorBrush(Color.FromArgb(255, 0, 120, 0)),
			});
		}

		public UIElement Root => (UIElement)GetTemplateChild("Root");

		protected override Size MeasureOverride(Size availableSize)
		{
			LastAvailable = availableSize;
			Root.Measure(new Size(availableSize.Width - 20, availableSize.Height - 20));
			return new Size(Root.DesiredSize.Width + 20, Root.DesiredSize.Height + 20);
		}

		protected override Size ArrangeOverride(Size finalSize)
		{
			Root.Arrange(new Rect(10, 10, finalSize.Width - 20, finalSize.Height - 20));
			return finalSize;
		}
	}

	[Fact]
	public void A_templated_control_that_overrides_both_lays_its_template_root_out_in_its_frame()
	{
		Run(() =>
		{
			var control = new FramedControl { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
			var holder = new Grid();
			holder.Children.Add(control);
			using var harness = new LayoutHarness(holder, 400, 200);
			Assert.True(control.LastAvailable.Width > 0);
			Assert.Equal(80, control.ActualWidth, 1);
			Assert.Equal(60, control.ActualHeight, 1);
			var frame = harness.Allocation(control);
			var root = harness.Allocation(control.Root);
			Assert.Equal(10, root.X - frame.X, 1);
			Assert.Equal(10, root.Y - frame.Y, 1);
			Assert.Equal(60, root.Width, 1);
			Assert.Equal(40, root.Height, 1);
		});
	}

	sealed class FramedContentControl : ContentControl
	{
		protected override Size MeasureOverride(Size availableSize) => new Size(123, 45);

		protected override Size ArrangeOverride(Size finalSize) => finalSize;
	}

	[Fact]
	public void A_ContentControl_that_overrides_Measure_reports_the_size_it_returns()
	{
		Run(() =>
		{
			var control = new FramedContentControl { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
			var holder = new Grid();
			holder.Children.Add(control);
			using var harness = new LayoutHarness(holder, 400, 200);
			Assert.Equal(123, control.ActualWidth, 1);
			Assert.Equal(45, control.ActualHeight, 1);
		});
	}

	sealed class ArrangeOnlyUserControl : UserControl
	{
		protected override Size ArrangeOverride(Size finalSize) => base.ArrangeOverride(finalSize);
	}

	sealed class BaseMeasureUserControl : UserControl
	{
		protected override Size MeasureOverride(Size availableSize) => base.MeasureOverride(availableSize);
	}

	[Fact]
	public void An_untemplated_UserControl_that_overrides_only_Arrange_keeps_the_size_of_its_content()
	{
		Run(() =>
		{
			var control = new ArrangeOnlyUserControl
			{
				Content = new Border { Width = 60, Height = 40 },
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			};
			var holder = new StackPanel();
			holder.Children.Add(control);
			using var harness = new LayoutHarness(holder, 400, 200);
			Assert.Equal(60, control.ActualWidth, 1);
			Assert.Equal(40, control.ActualHeight, 1);
			var content = harness.Allocation(control.Content);
			Assert.Equal(60, content.Width, 1);
			Assert.Equal(40, content.Height, 1);
		});
	}

	[Fact]
	public void An_untemplated_UserControl_that_calls_base_Measure_keeps_the_size_of_its_content()
	{
		Run(() =>
		{
			var control = new BaseMeasureUserControl
			{
				Content = new Border { Width = 60, Height = 40 },
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			};
			var holder = new StackPanel();
			holder.Children.Add(control);
			using var harness = new LayoutHarness(holder, 400, 200);
			Assert.Equal(60, control.ActualWidth, 1);
			Assert.Equal(40, control.ActualHeight, 1);
		});
	}
}
