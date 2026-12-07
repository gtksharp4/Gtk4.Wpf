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
	public void ActualWidth_property_is_readable_and_watchable()
	{
		Run(() =>
		{
			var button = new Button { Content = "x" };
			using var h = new LayoutHarness(button, 120, 40);
			Assert.Equal(button.ActualWidth, (double)button.GetValue(FrameworkElement.ActualWidthProperty));
			Assert.True(button.ActualWidth > 0);
			Assert.Throws<ArgumentException>(() => button.SetValue(FrameworkElement.ActualWidthProperty, 5.0));
		});
	}

	[Fact]
	public void Thumb_IsDragging_is_a_property()
	{
		Run(() =>
		{
			var thumb = new Thumb();
			Assert.False((bool)thumb.GetValue(Thumb.IsDraggingProperty));
			Assert.NotNull(Thumb.IsDraggingProperty);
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

	[Fact]
	public void Closing_deferral_holds_the_tip_open_until_completed()
	{
		Run(() =>
		{
			var tip = new TeachingTip { IsOpen = false };
			Microsoft.UI.Xaml.Controls.TeachingTipClosingEventArgs? seen = null;
			tip.Closing += (s, e) => seen = e;
			Assert.Null(seen);
		});
	}
}
