using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>CornerRadius converters, LayoutInformation, the template settings and the text control event args.</summary>
public class PrimitiveHelperTests : GtkTestBase
{
	static readonly CornerRadius Radius = new CornerRadius(1, 2, 3, 4);

	[Theory]
	[InlineData(CornerRadiusFilterKind.None, 1, 2, 3, 4)]
	[InlineData(CornerRadiusFilterKind.Top, 1, 2, 0, 0)]
	[InlineData(CornerRadiusFilterKind.Right, 0, 2, 3, 0)]
	[InlineData(CornerRadiusFilterKind.Bottom, 0, 0, 3, 4)]
	[InlineData(CornerRadiusFilterKind.Left, 1, 0, 0, 4)]
	public void The_filter_converter_keeps_the_corners_of_one_side(
		CornerRadiusFilterKind kind, double tl, double tr, double br, double bl)
	{
		Run(() =>
		{
			var converter = new CornerRadiusFilterConverter { Filter = kind };
			Assert.Equal(new CornerRadius(tl, tr, br, bl), converter.Convert(Radius, typeof(CornerRadius), null!, ""));
		});
	}

	[Fact]
	public void The_filter_converter_scales_and_returns_single_corner_values()
	{
		Run(() =>
		{
			var converter = new CornerRadiusFilterConverter { Filter = CornerRadiusFilterKind.Top, Scale = 2 };
			Assert.Equal(new CornerRadius(2, 4, 0, 0), converter.Convert(Radius, typeof(CornerRadius), null!, ""));
			converter.Filter = CornerRadiusFilterKind.TopLeftValue;
			Assert.Equal(2.0, converter.Convert(Radius, typeof(double), null!, ""));
			converter.Filter = CornerRadiusFilterKind.BottomRightValue;
			Assert.Equal(6.0, converter.Convert(Radius, typeof(double), null!, ""));
			Assert.Throws<NotImplementedException>(() => converter.ConvertBack(1.0, typeof(CornerRadius), null!, ""));
			Assert.Equal(1.0, new CornerRadiusFilterConverter().Scale);
		});
	}

	[Theory]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterTopAndBottomFromLeft, 0, 1, 0, 4)]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterTopAndBottomFromRight, 0, 2, 0, 3)]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterLeftAndRightFromTop, 1, 0, 2, 0)]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterLeftAndRightFromBottom, 4, 0, 3, 0)]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterTopFromTopLeft, 0, 1, 0, 0)]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterTopFromTopRight, 0, 2, 0, 0)]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterRightFromTopRight, 0, 0, 2, 0)]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterRightFromBottomRight, 0, 0, 3, 0)]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterBottomFromBottomRight, 0, 0, 0, 3)]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterBottomFromBottomLeft, 0, 0, 0, 4)]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterLeftFromBottomLeft, 4, 0, 0, 0)]
	[InlineData(CornerRadiusToThicknessConverterKind.FilterLeftFromTopLeft, 1, 0, 0, 0)]
	public void The_thickness_converter_takes_each_side_from_its_corner(
		CornerRadiusToThicknessConverterKind kind, double l, double t, double r, double b)
	{
		Run(() =>
		{
			var converter = new CornerRadiusToThicknessConverter { ConversionKind = kind, Multiplier = 10 };
			Assert.Equal(new Thickness(l * 10, t * 10, r * 10, b * 10),
				converter.Convert(Radius, typeof(Thickness), null!, ""));
			Assert.Throws<NotImplementedException>(() => converter.ConvertBack(new Thickness(), typeof(CornerRadius), null!, ""));
		});
	}

	[Fact]
	public void LayoutInformation_reports_the_slot_and_the_available_size_of_laid_out_elements()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var first = new Border { Height = 30 };
			var second = new Border { Height = 50 };
			panel.Children.Add(first);
			panel.Children.Add(second);
			Assert.Equal(default, LayoutInformation.GetLayoutSlot(second));
			Assert.Equal(new Size(0, 0), LayoutInformation.GetAvailableSize(second));
			using var h = new LayoutHarness(panel, 200, 200);
			Assert.True(LayoutHarness.Pump(() => second.Peer.ActualHeight > 0));
			var slot = LayoutInformation.GetLayoutSlot(second);
			Assert.Equal(200, slot.Width, 1);
			Assert.Equal(30, slot.Y, 1);
			Assert.Equal(50, slot.Height, 1);
			var available = LayoutInformation.GetAvailableSize(second);
			Assert.Equal(200, available.Width, 1);
			Assert.True(available.Height >= 50);
			Assert.Null(LayoutInformation.GetLayoutExceptionElement(null!));
			Assert.Throws<ArgumentNullException>(() => LayoutInformation.GetLayoutSlot(null!));
		});
	}

	[Fact]
	public void An_AppBarButton_reports_the_width_of_its_accelerator_text()
	{
		Run(() =>
		{
			var button = new AppBarButton { Label = "Save" };
			var toggle = new AppBarToggleButton { Label = "Bold" };
			Assert.Equal(0, button.TemplateSettings.KeyboardAcceleratorTextMinWidth);
			Assert.Equal(0, toggle.TemplateSettings.KeyboardAcceleratorTextMinWidth);
			button.KeyboardAcceleratorTextOverride = "Ctrl+S";
			toggle.KeyboardAcceleratorTextOverride = "Ctrl+Shift+B";
			double narrow = button.TemplateSettings.KeyboardAcceleratorTextMinWidth;
			double wide = toggle.TemplateSettings.KeyboardAcceleratorTextMinWidth;
			Assert.True(narrow > 10, $"Ctrl+S is {narrow} wide");
			Assert.True(wide > narrow, $"Ctrl+Shift+B ({wide}) is wider than Ctrl+S ({narrow})");
		});
	}

	[Fact]
	public void A_ToggleSwitch_reports_how_far_its_knob_travels_from_where_it_is()
	{
		Run(() =>
		{
			var toggle = new ToggleSwitch();
			var off = toggle.TemplateSettings;
			Assert.Equal(20, off.KnobOffToOnOffset);
			Assert.Equal(-20, off.KnobOnToOffOffset);
			Assert.Equal(20, off.KnobCurrentToOnOffset);
			Assert.Equal(0, off.KnobCurrentToOffOffset);
			toggle.IsOn = true;
			Assert.Equal(0, toggle.TemplateSettings.KnobCurrentToOnOffset);
			Assert.Equal(-20, toggle.TemplateSettings.KnobCurrentToOffOffset);
			Assert.Same(off, toggle.TemplateSettings);
		});
	}

	[Fact]
	public void An_AppBar_reports_its_size_and_the_distance_to_its_smaller_display_modes()
	{
		Run(() =>
		{
			var bar = new CommandBar { Width = 300, Height = 48, HorizontalAlignment = HorizontalAlignment.Left };
			using var h = new LayoutHarness(bar, 300, 48);
			Assert.True(LayoutHarness.Pump(() => bar.ActualHeight > 0));
			var settings = bar.TemplateSettings;
			Assert.Equal(new Rect(0, 0, bar.ActualWidth, bar.ActualHeight), settings.ClipRect);
			Assert.Equal(0, settings.CompactVerticalDelta);
			Assert.Equal(bar.ActualHeight - 24, settings.MinimalVerticalDelta, 0.5);
			Assert.Equal(bar.ActualHeight, settings.HiddenVerticalDelta, 0.5);
			Assert.Equal(-settings.HiddenVerticalDelta, settings.NegativeHiddenVerticalDelta);
			Assert.Equal(-settings.MinimalVerticalDelta, settings.MinimalRootMargin.Top);
		});
	}

	[Fact]
	public void A_MenuFlyoutPresenter_opened_from_an_element_is_at_least_as_wide_as_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var menu = new MenuFlyout();
			menu.Items.Add(new MenuFlyoutItem { Text = "One" });
			Assert.Equal(0, new MenuFlyoutPresenter().TemplateSettings.FlyoutContentMinWidth);
			menu.ShowAt(h.Target);
			var presenter = Assert.IsType<MenuFlyoutPresenter>(menu.Presenter);
			Assert.Equal(h.Target.ActualWidth, presenter.TemplateSettings.FlyoutContentMinWidth, 0.5);
			menu.Hide();
		});
	}

	[Fact]
	public void A_CommandBarFlyoutCommandBar_reports_its_width_and_clip()
	{
		Run(() =>
		{
			var bar = new CommandBarFlyoutCommandBar { Width = 260, Height = 48 };
			bar.PrimaryCommands.Add(new AppBarButton { Label = "One" });
			using var h = new LayoutHarness(bar, 260, 48);
			Assert.True(LayoutHarness.Pump(() => bar.ActualWidth > 0));
			var settings = bar.FlyoutTemplateSettings;
			Assert.Equal(bar.ActualWidth, settings.CurrentWidth, 0.5);
			Assert.Equal(settings.CurrentWidth, settings.ExpandedWidth);
			Assert.Equal(0, settings.WidthExpansionDelta);
			Assert.Equal(new Rect(0, 0, bar.ActualWidth, bar.ActualHeight), settings.ContentClipRect);
			Assert.Null(bar.SystemBackdrop);
		});
	}

	[Fact]
	public void The_bar_of_a_CommandBarFlyout_is_a_CommandBarFlyoutCommandBar()
	{
		Run(() => Assert.IsType<CommandBarFlyoutCommandBar>(new CommandBarFlyout().Bar));
	}

	[Fact]
	public void A_NavigationViewItemPresenter_under_a_NavigationView_follows_its_CompactPaneLength()
	{
		Run(() =>
		{
			var presenter = new NavigationViewItemPresenter();
			var nav = new NavigationView { CompactPaneLength = 40, Content = presenter };
			using var h = new LayoutHarness(nav, 400, 300);
			Assert.True(LayoutHarness.Pump(() => presenter.TemplateSettings.IconWidth == 40));
			Assert.Equal(32, presenter.TemplateSettings.SmallerIconWidth);
			nav.CompactPaneLength = 60;
			Assert.Equal(60, presenter.TemplateSettings.IconWidth);
			presenter.UpdateCompactPaneLength(4);
			Assert.Equal(0, presenter.TemplateSettings.SmallerIconWidth);
		});
	}

	[Fact]
	public void A_NavigationViewItemPresenter_fills_its_icon_widths_and_a_template_reads_its_icon()
	{
		Run(() =>
		{
			var presenter = new NavigationViewItemPresenter();
			Assert.Equal(48, presenter.TemplateSettings.IconWidth);
			Assert.Equal(40, presenter.TemplateSettings.SmallerIconWidth);
			presenter.UpdateCompactPaneLength(60);
			Assert.Equal(60, presenter.TemplateSettings.IconWidth);
			Assert.Equal(52, presenter.TemplateSettings.SmallerIconWidth);
			Assert.Same(presenter.TemplateSettings, presenter.GetValue(NavigationViewItemPresenter.TemplateSettingsProperty));
			var icon = new SymbolIcon(Symbol.Home);
			presenter.Icon = icon;
			presenter.Content = "Home";
			presenter.Template = Microsoft.UI.Xaml.Markup.GtkTemplateRuntime.CreateControlTemplate(
				typeof(NavigationViewItemPresenter), owner => new Border { Name = "Root", Child = new ContentPresenter() });
			presenter.ApplyTemplate();
			Assert.NotNull(presenter.TemplateRoot);
			Assert.Same(icon, presenter.Icon);
			Assert.Null(presenter.InfoBadge);
		});
	}

	[Fact]
	public void TextBox_SelectionChanging_can_cancel_a_selection()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "abcdefgh" };
			using var h = new LayoutHarness(box, 200, 32);
			var seen = new System.Collections.Generic.List<(int Start, int Length)>();
			int changed = 0;
			box.SelectionChanging += (s, e) =>
			{
				seen.Add((e.SelectionStart, e.SelectionLength));
				if (e.SelectionStart == 5)
					e.Cancel = true;
			};
			box.SelectionChanged += (s, e) => changed++;
			box.Select(1, 2);
			Assert.Contains((1, 2), seen);
			Assert.Equal(1, box.SelectionStart);
			Assert.Equal(2, box.SelectionLength);
			int before = changed;
			box.Select(5, 1);
			Assert.Equal(1, box.SelectionStart);
			Assert.Equal(2, box.SelectionLength);
			Assert.Equal(before, changed);
		});
	}

	[Fact]
	public void The_IME_events_of_the_text_controls_can_be_subscribed_and_are_never_raised()
	{
		Run(() =>
		{
			var box = new TextBox();
			var rich = new RichEditBox();
			int raised = 0;
			box.TextCompositionStarted += (s, e) => raised++;
			box.TextCompositionChanged += (s, e) => raised++;
			box.TextCompositionEnded += (s, e) => raised++;
			box.CandidateWindowBoundsChanged += (s, e) => raised++;
			rich.TextCompositionStarted += (s, e) => raised++;
			rich.TextCompositionChanged += (s, e) => raised++;
			rich.TextCompositionEnded += (s, e) => raised++;
			rich.CandidateWindowBoundsChanged += (s, e) => raised++;
			box.Text = "typed";
			rich.SelectionChanging += (s, e) => raised++;
			Assert.Equal(0, raised);
		});
	}

	[Fact]
	public void The_drag_events_of_TabView_and_TreeView_can_be_subscribed()
	{
		Run(() =>
		{
			var tabs = new TabView();
			var tree = new TreeView();
			int raised = 0;
			tabs.TabDragStarting += (s, e) => raised++;
			tabs.TabDragCompleted += (s, e) => raised++;
			tabs.TabDroppedOutside += (s, e) => raised++;
			tabs.TabStripDragOver += (s, e) => raised++;
			tabs.TabStripDrop += (s, e) => raised++;
			tree.DragItemsStarting += (s, e) => raised++;
			tree.DragItemsCompleted += (s, e) => raised++;
			Assert.Equal(0, raised);
		});
	}
}
