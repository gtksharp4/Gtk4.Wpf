using System;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Xunit;
using Color = global::Windows.UI.Color;
using DayOfWeek = Windows.Globalization.DayOfWeek;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>The styling properties of CalendarView, read back from the rendered pixels of a day item.</summary>
public class CalendarViewStylingTests : GtkTestBase
{
	static readonly Color Red = Color.FromArgb(255, 220, 0, 0);
	static readonly Color Green = Color.FromArgb(255, 0, 200, 0);
	static readonly Color Blue = Color.FromArgb(255, 0, 0, 220);
	static readonly Color Yellow = Color.FromArgb(255, 230, 230, 0);
	static readonly Color Magenta = Color.FromArgb(255, 220, 0, 220);

	static SolidColorBrush B(Color c) => new SolidColorBrush(c);

	static DateTimeOffset D(DateTime d) =>
		new DateTimeOffset(DateTime.SpecifyKind(d, DateTimeKind.Unspecified), TimeSpan.Zero);

	static bool Near(Color c, Color p) =>
		Math.Abs(c.R - p.R) <= 14 && Math.Abs(c.G - p.G) <= 14 && Math.Abs(c.B - p.B) <= 14;

	static (Window Window, CalendarView Calendar) Show(Action<CalendarView>? setup = null)
	{
		var today = DateTime.Today;
		var c = new CalendarView
		{
			MinDate = D(new DateTime(today.Year - 5, 1, 1)), MaxDate = D(new DateTime(today.Year + 5, 12, 31)),
			FirstDayOfWeek = DayOfWeek.Sunday, HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
		};
		setup?.Invoke(c);
		c.SetDisplayDate(D(today));
		var window = new Window { NoActivate = true, Content = c };
		window.Activate();
		Assert.True(Pump(() => c.Peer.Widget.IsMapped && c.Peer.Widget.Width > 0), "not laid out");
		return (window, c);
	}

	// A day of the displayed month that is not today.
	static CalendarViewDayItem Plain(CalendarView c) => c.DayItems.First(i =>
		i.Date.Date.Month == DateTime.Today.Month && i.Date.Date != DateTime.Today && i.Date.Day == 12);

	static CalendarViewDayItem Today(CalendarView c) => c.DayItems.First(i => i.Date.Date == DateTime.Today);

	// A snapshot of the window and the item's place in it, retried while the window is still being sized.
	static (WidgetPixels Pixels, int X, int Y) Capture(Window window, UIElement item)
	{
		for (int attempt = 0; ; attempt++)
		{
			Pump(() => false, 50);
			var pixels = WidgetPixels.Capture(window.Peer.Widget);
			Assert.True(item.Peer.Widget.ComputeBounds(window.Peer.Widget, out var bounds), "no bounds");
			int x = (int)Math.Round(bounds.X), y = (int)Math.Round(bounds.Y);
			if (x + 40 <= pixels.Width && y + 40 <= pixels.Height || attempt >= 20)
				return (pixels, x, y);
		}
	}

	// The pixel at (dx, dy) inside the item, after the layout and a frame.
	static Color Sample(Window window, UIElement item, int dx, int dy)
	{
		var (pixels, x, y) = Capture(window, item);
		var p = pixels.At(x + dx, y + dy);
		return Color.FromArgb(p.A, p.R, p.G, p.B);
	}

	// Whether a pixel of the rectangle (item coordinates) is magenta, blended or not: a 1 px line sits on a half pixel.
	static bool AnyMagenta(Window window, UIElement item, int x0, int x1, int y0, int y1)
	{
		var (pixels, x0w, y0w) = Capture(window, item);
		for (int y = y0; y <= y1; y++)
			for (int x = x0; x <= x1; x++)
			{
				var p = pixels.At(x0w + x, y0w + y);
				if (p.R > 150 && p.B > 150 && p.G < p.R - 60 && p.G < p.B - 60)
					return true;
			}
		return false;
	}

	// The left part of the circle, away from the number and from the border.
	static Color Fill(Window window, UIElement item) => Sample(window, item, 5, 20);

	// The leftmost pixel column of the circle, where the border is.
	static Color Edge(Window window, UIElement item) => Sample(window, item, 1, 20);

	static void Down(UIElement item) =>
		item.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(20, 20), 1, true);

	static void Up(UIElement item) =>
		item.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(20, 20), 1, false);

	[Fact]
	public void The_item_backgrounds_show_in_the_normal_hover_and_pressed_states()
	{
		Run(() =>
		{
			var (window, c) = Show(v =>
			{
				v.CalendarItemBackground = B(Red);
				v.CalendarItemHoverBackground = B(Green);
				v.CalendarItemPressedBackground = B(Blue);
			});
			try
			{
				var item = Plain(c);
				Assert.True(Pump(() => Near(Red, Fill(window, item))), "normal");
				item.Peer.SimulateMouseEnterForTest();
				Assert.True(Pump(() => Near(Green, Fill(window, item))), "hover");
				Down(item);
				Assert.True(Pump(() => Near(Blue, Fill(window, item))), "pressed");
				Up(item);
				Assert.True(Pump(() => Near(Green, Fill(window, item))), "hover again");
				item.Peer.SimulateMouseLeaveForTest();
				Assert.True(Pump(() => Near(Red, Fill(window, item))), "left");
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_today_item_uses_the_today_backgrounds()
	{
		Run(() =>
		{
			var (window, c) = Show(v =>
			{
				v.TodayBackground = B(Red);
				v.TodayHoverBackground = B(Green);
				v.TodayPressedBackground = B(Blue);
			});
			try
			{
				var item = Today(c);
				Assert.True(Pump(() => Near(Red, Fill(window, item))), "today");
				item.Peer.SimulateMouseEnterForTest();
				Assert.True(Pump(() => Near(Green, Fill(window, item))), "today hover");
				Down(item);
				Assert.True(Pump(() => Near(Blue, Fill(window, item))), "today pressed");
				Up(item);
				item.Peer.SimulateMouseLeaveForTest();
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void Blackout_and_disabled_items_use_their_own_backgrounds()
	{
		Run(() =>
		{
			var (window, c) = Show(v =>
			{
				v.BlackoutBackground = B(Yellow);
				v.CalendarItemDisabledBackground = B(Magenta);
				v.TodayBlackoutBackground = B(Green);
				v.CalendarItemHoverBackground = B(Blue);
			});
			try
			{
				var item = Plain(c);
				item.IsBlackout = true;
				Assert.True(Pump(() => Near(Yellow, Fill(window, item))), "blackout");
				item.Peer.SimulateMouseEnterForTest();
				Assert.True(Pump(() => Near(Yellow, Fill(window, item))), "a blackout day has no hover");
				item.Peer.SimulateMouseLeaveForTest();
				var today = Today(c);
				today.IsBlackout = true;
				Assert.True(Pump(() => Near(Green, Fill(window, today))), "today blackout");
				c.MaxDate = D(DateTime.Today.AddDays(-1));
				c.SetDisplayDate(D(DateTime.Today));
				Assert.True(Pump(() => c.DayItems.Count > 0));
				var after = c.DayItems.First(i => i.Date.Date == DateTime.Today.AddDays(1));
				Assert.True(Pump(() => Near(Magenta, Fill(window, after))), "disabled (after MaxDate)");
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void Out_of_scope_days_use_the_out_of_scope_background_and_hover_foreground()
	{
		Run(() =>
		{
			var (window, c) = Show(v => v.OutOfScopeBackground = B(Magenta));
			try
			{
				var outside = c.DayItems.First(i => i.Date.Date.Month != DateTime.Today.Month);
				Assert.True(Pump(() => Near(Magenta, Fill(window, outside))));
				c.IsOutOfScopeEnabled = false;
				// The restyle shows with the next frame, so wait for it instead of reading the pixels at once.
				Assert.True(Pump(() => !Near(Magenta, Fill(window, c.DayItems.First(i => i.Date.Date.Month != DateTime.Today.Month)))),
					"the out of scope background stayed after IsOutOfScopeEnabled = false");
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_selected_borders_follow_the_hover_and_pressed_state()
	{
		Run(() =>
		{
			var (window, c) = Show(v =>
			{
				v.SelectedBorderBrush = B(Red);
				v.SelectedHoverBorderBrush = B(Green);
				v.SelectedPressedBorderBrush = B(Blue);
			});
			try
			{
				var item = Plain(c);
				c.SelectedDates.Add(item.Date);
				Assert.True(Pump(() => Near(Red, Edge(window, item))), "selected");
				item.Peer.SimulateMouseEnterForTest();
				Assert.True(Pump(() => Near(Green, Edge(window, item))), "selected hover");
				Down(item);
				Assert.True(Pump(() => Near(Blue, Edge(window, item))), "selected pressed");
				Up(item);
				item.Peer.SimulateMouseLeaveForTest();
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_hover_and_pressed_borders_and_the_border_thickness_apply_to_an_unselected_item()
	{
		Run(() =>
		{
			var (window, c) = Show(v =>
			{
				v.CalendarItemBorderBrush = B(Red);
				v.CalendarItemBorderThickness = new Thickness(3);
				v.HoverBorderBrush = B(Green);
				v.PressedBorderBrush = B(Blue);
			});
			try
			{
				var item = Plain(c);
				Assert.True(Pump(() => Near(Red, Sample(window, item, 2, 20))), "border");
				item.Peer.SimulateMouseEnterForTest();
				Assert.True(Pump(() => Near(Green, Sample(window, item, 2, 20))), "hover border");
				Down(item);
				Assert.True(Pump(() => Near(Blue, Sample(window, item, 2, 20))), "pressed border");
				Up(item);
				item.Peer.SimulateMouseLeaveForTest();
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_corner_radius_rounds_or_squares_the_item()
	{
		Run(() =>
		{
			var (window, c) = Show(v => v.CalendarItemBackground = B(Red));
			try
			{
				var item = Plain(c);
				Assert.False(Near(Red, Sample(window, item, 2, 2)), "round: the corner is empty");
				c.CalendarItemCornerRadius = new CornerRadius(0);
				Assert.True(Pump(() => Near(Red, Sample(window, item, 2, 2))), "square: the corner is filled");
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void SelectedDisabledForeground_colours_a_selected_day_outside_the_range()
	{
		Run(() =>
		{
			var (window, c) = Show(v =>
			{
				v.SelectedDisabledForeground = B(Green);
				v.DisabledForeground = B(Red);
			});
			try
			{
				var date = Plain(c).Date;
				c.SelectedDates.Add(date);
				// A selected date outside the range stays selected and shows disabled.
				c.MaxDate = D(date.Date.AddDays(-1));
				c.SetDisplayDate(D(DateTime.Today));
				Assert.True(Pump(() => c.DayItems.Any(i => i.Date == date)));
				var label = c.DayItems.First(i => i.Date == date).Label;
				Assert.True(Pump(() => ((SolidColorBrush)label.Foreground).Color == Green), "selected disabled");
				c.SelectedDisabledForeground = null!;
				Assert.True(Pump(() => ((SolidColorBrush)label.Foreground).Color == Red), "falls back");
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_pressed_foreground_and_the_day_fonts_change_the_label()
	{
		Run(() =>
		{
			var (window, c) = Show(v =>
			{
				v.PressedForeground = B(Green);
				v.DayItemFontSize = 22;
				v.DayItemFontFamily = new FontFamily("Courier New");
				v.DayItemMargin = new Thickness(0, 0, 0, 6);
				v.HorizontalDayItemAlignment = HorizontalAlignment.Left;
			});
			try
			{
				var item = Plain(c);
				Assert.Equal(22, item.Label.FontSize);
				Assert.Equal("Courier New", item.Label.FontFamily.Source);
				Assert.Equal(6, item.Label.Margin.Bottom);
				Assert.Equal(HorizontalAlignment.Left, item.Label.HorizontalAlignment);
				Assert.NotEqual(Green, ((SolidColorBrush)item.Label.Foreground).Color);
				Down(item);
				Assert.Equal(Green, ((SolidColorBrush)item.Label.Foreground).Color);
				Up(item);
				c.DayItemFontWeight = Microsoft.UI.Text.FontWeights.Bold;
				c.DayItemFontStyle = global::Windows.UI.Text.FontStyle.Italic;
				Assert.Equal(700, item.Label.FontWeight.Weight);
				Assert.Equal(global::Windows.UI.Text.FontStyle.Italic, item.Label.FontStyle);
				Assert.Equal(600, Today(c).Label.FontWeight.Weight);
				c.TodayFontWeight = Microsoft.UI.Text.FontWeights.Black;
				Assert.Equal(900, Today(c).Label.FontWeight.Weight);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_blackout_strikethrough_is_drawn_over_a_blackout_day_only()
	{
		Run(() =>
		{
			var (window, c) = Show(v => v.BlackoutStrikethroughBrush = B(Magenta));
			try
			{
				var item = Plain(c);
				Assert.Equal(Visibility.Collapsed, item.Strike.Visibility);
				item.IsBlackout = true;
				Assert.Equal(Visibility.Visible, item.Strike.Visibility);
				// The line is 18 wide, centred (x 11..29), on the middle row; the number is in the middle.
				Assert.True(Pump(() => AnyMagenta(window, item, 26, 26, 18, 21)), "the strikethrough");
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_today_selected_inner_border_shows_inside_the_selected_border()
	{
		Run(() =>
		{
			var (window, c) = Show(v => v.TodaySelectedInnerBorderBrush = B(Magenta));
			try
			{
				var item = Today(c);
				Assert.Equal(Visibility.Collapsed, item.Inner.Visibility);
				c.SelectedDates.Add(item.Date);
				Assert.Equal(Visibility.Visible, item.Inner.Visibility);
				Assert.True(Pump(() => AnyMagenta(window, item, 3, 7, 20, 20)), "inner ring");
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void CalendarViewDayItemStyle_is_applied_to_the_day_items()
	{
		Run(() =>
		{
			var style = new Style(typeof(CalendarViewDayItem));
			style.Setters.Add(new Setter(UIElement.OpacityProperty, 0.5));
			var (window, c) = Show(v => v.CalendarViewDayItemStyle = style);
			try
			{
				Assert.All(c.DayItems, i => Assert.Equal(0.5, i.Opacity));
				c.CalendarViewDayItemStyle = null!;
				Assert.All(c.DayItems, i => Assert.Equal(1.0, i.Opacity));
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_first_of_month_label_names_the_month_while_IsGroupLabelVisible()
	{
		Run(() =>
		{
			var old = CultureInfo.CurrentCulture;
			CultureInfo.CurrentCulture = new CultureInfo("en-US");
			try
			{
				var (window, c) = Show(v =>
				{
					v.IsGroupLabelVisible = true;
					v.FirstOfMonthLabelFontSize = 9;
					v.VerticalFirstOfMonthLabelAlignment = VerticalAlignment.Bottom;
				});
				try
				{
					var first = c.DayItems.First(i => i.Date.Day == 1 && i.Date.Month == DateTime.Today.Month);
					Assert.Equal(Visibility.Visible, first.MonthLabel.Visibility);
					Assert.Equal(new DateTime(2000, DateTime.Today.Month, 1).ToString("MMM", CultureInfo.CurrentCulture),
						first.MonthLabel.Text);
					Assert.Equal(9, first.MonthLabel.FontSize);
					Assert.Equal(VerticalAlignment.Bottom, first.MonthLabel.VerticalAlignment);
					Assert.Equal(Visibility.Collapsed, Plain(c).MonthLabel.Visibility);
					c.IsGroupLabelVisible = false;
					Assert.Equal(Visibility.Collapsed, first.MonthLabel.Visibility);
				}
				finally { window.Close(); }
			}
			finally { CultureInfo.CurrentCulture = old; }
		});
	}

	[Fact]
	public void The_year_view_cells_follow_the_month_year_item_properties_and_the_group_label()
	{
		Run(() =>
		{
			var (window, c) = Show(v =>
			{
				v.DisplayMode = CalendarViewDisplayMode.Year;
				v.MonthYearItemFontSize = 18;
				v.CalendarItemBackground = B(Red);
				v.CalendarItemHoverBackground = B(Green);
				v.IsGroupLabelVisible = true;
			});
			try
			{
				Assert.Equal(12, c.Cells.Count);
				Assert.All(c.Cells, cell => Assert.Equal(18, cell.Label.FontSize));
				var cell = c.Cells[3].Frame;
				Assert.True(Pump(() => Near(Red, Sample(window, cell, 4, 24))), "cell");
				cell.Peer.SimulateMouseEnterForTest();
				Assert.True(Pump(() => Near(Green, Sample(window, cell, 4, 24))), "cell hover");
				cell.Peer.SimulateMouseLeaveForTest();
				var january = (Grid)c.Cells[0].Frame.Child;
				Assert.Equal(Visibility.Visible, ((TextBlock)january.Children[1]).Visibility);
				Assert.Equal(DateTime.Today.Year.ToString(CultureInfo.CurrentCulture), ((TextBlock)january.Children[1]).Text);
				Assert.Equal(Visibility.Collapsed, ((TextBlock)((Grid)c.Cells[1].Frame.Child).Children[1]).Visibility);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void SelectedDatesProperty_holds_the_selected_dates_list()
	{
		Run(() =>
		{
			var c = new CalendarView();
			Assert.Same(c.SelectedDates, c.GetValue(CalendarView.SelectedDatesProperty));
		});
	}
}
