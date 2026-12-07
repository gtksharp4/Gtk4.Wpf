using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Members added for type coverage: computed read-only properties, deferrals, static Equals, constructors.</summary>
public class CoreMembersTests : GtkTestBase
{
	[Fact]
	public void ActualWidth_property_is_readable_read_only_and_notifies()
	{
		Run(() =>
		{
			var button = new Button { Content = "x" };
			using var h = new LayoutHarness(button, 120, 40);
			Assert.Equal(button.ActualWidth, (double)button.GetValue(FrameworkElement.ActualWidthProperty));
			Assert.True(button.ActualWidth > 0);
			Assert.Throws<ArgumentException>(() => button.SetValue(FrameworkElement.ActualWidthProperty, 5.0));
			double seen = 0;
			button.RegisterPropertyChangedCallback(FrameworkElement.ActualWidthProperty, (o, dp) => seen = button.ActualWidth);
			button.Width = 80;
			Assert.True(LayoutHarness.Pump(() => seen == 80 && button.ActualWidth == 80), "ActualWidth did not notify 80");
		});
	}

	[Fact]
	public void Thumb_IsDragging_is_false_until_a_drag_and_read_only()
	{
		Run(() =>
		{
			var thumb = new Thumb();
			Assert.False(thumb.IsDragging);
			Assert.False((bool)thumb.GetValue(Thumb.IsDraggingProperty));
			Assert.Throws<ArgumentException>(() => thumb.SetValue(Thumb.IsDraggingProperty, true));
		});
	}

	[Fact]
	public void BitmapImage_pixel_size_and_animation_properties_read_back()
	{
		Run(() =>
		{
			var image = new BitmapImage();
			Assert.Equal(0, (int)image.GetValue(BitmapSource.PixelWidthProperty));
			Assert.Equal(0, (int)image.GetValue(BitmapSource.PixelHeightProperty));
			Assert.False((bool)image.GetValue(BitmapImage.IsAnimatedBitmapProperty));
			Assert.False((bool)image.GetValue(BitmapImage.IsPlayingProperty));
		});
	}

	[Fact]
	public void Static_Equals_on_value_types_compares_values()
	{
		var a = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1));
		Assert.True(KeyTime.Equals(a, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1))));
		Assert.False(KeyTime.Equals(a, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2))));
		Assert.True(Duration.Equals(new Duration(TimeSpan.FromSeconds(1)), new Duration(TimeSpan.FromSeconds(1))));
		Assert.True(RepeatBehavior.Equals(RepeatBehavior.Forever, RepeatBehavior.Forever));
		Assert.False(RepeatBehavior.Equals(RepeatBehavior.Forever, new RepeatBehavior(2)));
		Assert.True(SizeHelper.Equals(new global::Windows.Foundation.Size(1, 2), new global::Windows.Foundation.Size(1, 2)));
		Assert.False(RectHelper.Equals(new global::Windows.Foundation.Rect(0, 0, 1, 1),
			new global::Windows.Foundation.Rect(0, 0, 2, 1)));
	}

	[Fact]
	public void Public_constructors_of_event_args_exist()
	{
		Assert.Equal(string.Empty, new AccessKeyDisplayRequestedEventArgs().PressedKeys);
		Assert.NotNull(new Microsoft.UI.Xaml.Markup.ProvideValueTargetProperty());
	}

	[Fact]
	public void AutoSuggest_Reason_is_a_dependency_property()
	{
		Run(() =>
		{
			var args = new AutoSuggestBoxTextChangedEventArgs { Reason = AutoSuggestionBoxTextChangeReason.SuggestionChosen };
			Assert.Equal(AutoSuggestionBoxTextChangeReason.SuggestionChosen,
				args.GetValue(AutoSuggestBoxTextChangedEventArgs.ReasonProperty));
		});
	}

	static TeachingTip OpenTip(OverlayHarness h)
	{
		var tip = new TeachingTip { Title = "T", Target = h.Target };
		h.Root.Children.Add(tip);
		OverlayHarness.Settle(h.Target);
		tip.IsOpen = true;
		Assert.True(tip.IsOpen);
		return tip;
	}

	[Fact]
	public void Closing_deferral_holds_the_tip_open_until_completed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = OpenTip(h);
			global::Windows.Foundation.Deferral? deferral = null;
			int closed = 0;
			tip.Closing += (s, e) => deferral = e.GetDeferral();
			tip.Closed += (s, e) => closed++;
			tip.IsOpen = false;
			Assert.NotNull(deferral);
			Assert.True(tip.IsOpen);
			Assert.Equal(0, closed);
			deferral!.Complete();
			Assert.False(tip.IsOpen);
			Assert.Equal(1, closed);
		});
	}

	[Fact]
	public void Cancel_set_before_the_deferral_completes_keeps_the_tip_open()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = OpenTip(h);
			global::Windows.Foundation.Deferral? deferral = null;
			Microsoft.UI.Xaml.Controls.TeachingTipClosingEventArgs? args = null;
			tip.Closing += (s, e) =>
			{
				args = e;
				deferral = e.GetDeferral();
			};
			tip.IsOpen = false;
			args!.Cancel = true;
			deferral!.Complete();
			Assert.True(tip.IsOpen);
		});
	}

	[Fact]
	public void A_press_on_the_dismiss_layer_of_an_overlay_pane_closes_it_and_raises_PaneClosing()
	{
		Run(() =>
		{
			var split = new SplitView
			{
				DisplayMode = SplitViewDisplayMode.Overlay, Pane = new Border(), Content = new Border(),
				IsPaneOpen = true,
			};
			int closing = 0;
			split.PaneClosing += (s, e) => closing++;
			Assert.True(split.IsPaneOpen);
			split.DismissLayer.Peer.RaiseMouseButton(System.Windows.Input.MouseButton.Left, new System.Windows.Point(3, 4), 1, true);
			Assert.False(split.IsPaneOpen);
			Assert.Equal(1, closing);
		});
	}

	[Fact]
	public void Page_TopAppBar_is_laid_out_above_the_content()
	{
		Run(() =>
		{
			var content = new Border { Height = 100 };
			var bar = new CommandBar { Height = 40 };
			var page = new Page { Content = content, TopAppBar = bar };
			using var h = new LayoutHarness(page, 300, 300);
			Assert.True(LayoutHarness.Pump(() => content.Peer.Widget.IsMapped && bar.Peer.Widget.IsMapped && content.ActualHeight > 0 && bar.ActualHeight > 0), $"content {content.ActualHeight} mapped {content.Peer.Widget.IsMapped}; bar {bar.ActualHeight} mapped {bar.Peer.Widget.IsMapped}");
			Assert.True(h.Allocation(bar).Y < h.Allocation(content).Y, "the bar is above the content");
		});
	}

	[Fact]
	public void ContentDialog_PrimaryButtonStyle_setters_reach_the_button()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var style = new Style(typeof(Button));
			style.Setters.Add(new Setter(Control.FontSizeProperty, 23.0));
			var dialog = new ContentDialog
			{
				XamlRoot = h.XamlRoot, Title = "t", PrimaryButtonText = "Ok", CloseButtonText = "Cancel",
				PrimaryButtonStyle = style,
			};
			var task = dialog.ShowAsync().AsTask();
			Assert.Equal(23.0, dialog.PrimaryButtonPeer!.FontSize);
			dialog.ClickButton(ContentDialogButton.Close);
			Assert.True(task.IsCompleted);
		});
	}

	[Fact]
	public void XamlBindingHelper_converts_a_color_to_a_brush_and_a_string_to_the_property_type()
	{
		Run(() =>
		{
			var button = new Button();
			Microsoft.UI.Xaml.Markup.XamlBindingHelper.SetPropertyFromColor(
				button, Control.BackgroundProperty, Microsoft.UI.Colors.Red);
			var brush = Assert.IsType<Microsoft.UI.Xaml.Media.SolidColorBrush>(button.Background);
			Assert.Equal(Microsoft.UI.Colors.Red, brush.Color);
			Microsoft.UI.Xaml.Markup.XamlBindingHelper.SetPropertyFromString(button, FrameworkElement.WidthProperty, "42");
			Assert.Equal(42.0, button.Width);
			Microsoft.UI.Xaml.Markup.XamlBindingHelper.SetPropertyFromString(
				button, UIElement.VisibilityProperty, "Collapsed");
			Assert.Equal(Visibility.Collapsed, button.Visibility);
		});
	}

	[Fact]
	public void Focus_on_a_control_whose_template_marks_a_Grid_as_the_focus_target_still_succeeds()
	{
		Run(() =>
		{
			var button = new Button { Content = "x" };
			Grid? marked = null;
			button.Template = Microsoft.UI.Xaml.Markup.GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
			{
				marked = new Grid();
				Control.SetIsTemplateFocusTarget(marked, true);
				return marked;
			});
			using var h = new LayoutHarness(button, 120, 40);
			Assert.NotNull(marked);
			Assert.True(Control.GetIsTemplateFocusTarget(marked!));
			Assert.True(button.Focus(FocusState.Programmatic));
			Assert.True(LayoutHarness.Pump(() => button.FocusState == FocusState.Programmatic));
		});
	}

	[Fact]
	public void Slider_IntermediateValue_does_not_go_stale_when_a_user_move_snaps_to_the_current_value()
	{
		Run(() =>
		{
			var slider = new Slider { Minimum = 0, Maximum = 100, StepFrequency = 10, SnapsTo = SliderSnapsTo.StepValues };
			Assert.Equal(0, slider.AdjustUserValue(3));
			Assert.Equal(3, slider.IntermediateValue);
			slider.Value = 50;
			Assert.Equal(50, slider.IntermediateValue);
		});
	}
}
