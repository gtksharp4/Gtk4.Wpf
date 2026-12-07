using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>A source that creates its visual with <see cref="IAnimatedVisualSource3"/> and can invalidate it.</summary>
sealed class FakeDynamicSource : IAnimatedVisualSource3, IDynamicAnimatedVisualSource
{
	TypedEventHandler<IDynamicAnimatedVisualSource, object>? _invalidated;

	public List<bool> Requests { get; } = new List<bool>();

	public int Subscribers => _invalidated?.GetInvocationList().Length ?? 0;

	public event TypedEventHandler<IDynamicAnimatedVisualSource, object> AnimatedVisualInvalidated
	{
		add => _invalidated += value;
		remove => _invalidated -= value;
	}

	public IAnimatedVisual TryCreateAnimatedVisual(Compositor compositor, out object diagnostics) =>
		throw new InvalidOperationException("The three-argument overload is the one to call.");

	public IAnimatedVisual2 TryCreateAnimatedVisual(Compositor compositor, out object diagnostics, bool createAnimations)
	{
		diagnostics = null!;
		Requests.Add(createAnimations);
		return new Visual2(new FakeAnimatedVisual(compositor, TimeSpan.FromSeconds(1), Color.FromArgb(255, 0, 255, 0)));
	}

	public void Invalidate() => _invalidated?.Invoke(this, null!);

	sealed class Visual2 : IAnimatedVisual2
	{
		readonly FakeAnimatedVisual _inner;

		public Visual2(FakeAnimatedVisual inner) => _inner = inner;

		public TimeSpan Duration => _inner.Duration;

		public Visual RootVisual => _inner.RootVisual;

		public Vector2 Size => _inner.Size;

		public void CreateAnimations()
		{
		}

		public void DestroyAnimations()
		{
		}

		public void Dispose() => _inner.Dispose();
	}
}

/// <summary>RatingItemImageInfo, the image source types of the player and MonochromaticOverlayPresenter.</summary>
public class ItemsCompletionVisualTests : GtkTestBase
{
	[Fact]
	public void A_rating_with_image_info_draws_the_image_of_each_state()
	{
		Run(() =>
		{
			var set = new BitmapImage();
			var unset = new BitmapImage();
			var placeholder = new BitmapImage();
			var over = new BitmapImage();
			var disabled = new BitmapImage();
			var info = new RatingItemImageInfo
			{
				Image = set, UnsetImage = unset, PlaceholderImage = placeholder, PointerOverImage = over,
				DisabledImage = disabled,
			};
			var rating = new RatingControl { ItemInfo = info, Value = 2, MaxRating = 4 };
			var images = rating.ItemImages;
			Assert.Equal(4, images.Count);
			Assert.All(rating.Items, t => Assert.Equal(Visibility.Collapsed, t.Visibility));
			Assert.Same(set, images[0].Source);
			Assert.Same(set, images[1].Source);
			Assert.Same(unset, images[2].Source);
			Assert.Equal(Visibility.Visible, images[3].Visibility);

			rating.Value = -1;
			rating.PlaceholderValue = 3;
			Assert.Same(placeholder, images[0].Source);
			Assert.Same(placeholder, images[2].Source);
			Assert.Same(unset, images[3].Source);

			rating.PlaceholderValue = -1;
			rating.Value = 3;
			rating.IsEnabled = false;
			Assert.Same(disabled, images[0].Source);
			Assert.Same(unset, images[3].Source);
			rating.IsEnabled = true;

			images[1].Peer.SimulateMouseEnterForTest();
			Assert.Same(over, images[0].Source);
			Assert.Same(over, images[1].Source);
			Assert.Same(unset, images[2].Source);
			images[1].Peer.SimulateMouseLeaveForTest();
			Assert.Same(set, images[0].Source);
		});
	}

	[Fact]
	public void An_unset_image_that_is_missing_draws_nothing_and_font_info_returns_to_glyphs()
	{
		Run(() =>
		{
			var info = new RatingItemImageInfo { Image = new BitmapImage() };
			var rating = new RatingControl { ItemInfo = info, Value = 1 };
			Assert.Equal(Visibility.Visible, rating.ItemImages[0].Visibility);
			Assert.Equal(Visibility.Collapsed, rating.ItemImages[1].Visibility);
			info.UnsetImage = new BitmapImage();
			Assert.Equal(Visibility.Visible, rating.ItemImages[1].Visibility);
			rating.ItemInfo = new RatingItemFontInfo { Glyph = "S", UnsetGlyph = "U" };
			Assert.All(rating.ItemImages, i => Assert.Equal(Visibility.Collapsed, i.Visibility));
			Assert.Equal("S", rating.Items[0].Text);
			Assert.Equal("U", rating.Items[1].Text);
			Assert.All(rating.Items, t => Assert.Equal(Visibility.Visible, t.Visibility));
		});
	}

	[Fact]
	public void The_player_asks_a_three_argument_source_for_the_animations_and_follows_its_invalidation()
	{
		Run(() =>
		{
			var source = new FakeDynamicSource();
			var player = new AnimatedVisualPlayer { Source = source, AutoPlay = false };
			Assert.True(player.IsAnimatedVisualLoaded);
			Assert.Equal(new[] { true }, source.Requests);
			Assert.Equal(1, source.Subscribers);
			source.Invalidate();
			Assert.Equal(new[] { true, true }, source.Requests);
			Assert.True(player.IsAnimatedVisualLoaded);
			player.Source = null!;
			Assert.Equal(0, source.Subscribers);
			source.Invalidate();
			Assert.Equal(2, source.Requests.Count);
			Assert.False(player.IsAnimatedVisualLoaded);
		});
	}

	[Fact]
	public void Replacing_a_dynamic_source_moves_the_subscription()
	{
		Run(() =>
		{
			var first = new FakeDynamicSource();
			var second = new FakeDynamicSource();
			var player = new AnimatedVisualPlayer { Source = first, AutoPlay = false };
			player.Source = second;
			Assert.Equal(0, first.Subscribers);
			Assert.Equal(1, second.Subscribers);
			first.Invalidate();
			Assert.Single(second.Requests);
		});
	}

	[Fact]
	public void A_shared_info_updates_every_rating_and_survives_one_changing_or_leaving()
	{
		Run(() =>
		{
			var info = new RatingItemImageInfo { Image = new BitmapImage() };
			var a = new RatingControl { ItemInfo = info, Value = 1 };
			var b = new RatingControl { ItemInfo = info, Value = 1 };
			var first = new BitmapImage();
			info.Image = first;
			Assert.Same(first, a.ItemImages[0].Source);
			Assert.Same(first, b.ItemImages[0].Source);
			a.ItemInfo = new RatingItemImageInfo { Image = new BitmapImage() };
			var second = new BitmapImage();
			info.Image = second;
			Assert.Same(second, b.ItemImages[0].Source);
			Assert.NotSame(second, a.ItemImages[0].Source);
		});
	}

	[Fact]
	public void A_rating_that_left_the_tree_stops_following_a_shared_info_and_follows_it_again_on_return()
	{
		Run(() =>
		{
			var info = new RatingItemImageInfo { Image = new BitmapImage() };
			var a = new RatingControl { ItemInfo = info, Value = 1 };
			var b = new RatingControl { ItemInfo = info, Value = 1 };
			var panel = new StackPanel();
			panel.Children.Add(a);
			panel.Children.Add(b);
			var window = new Window { NoActivate = true, Content = panel };
			try
			{
				window.Activate();
				Assert.True(Pump(() => a.Peer.IsLoaded && b.Peer.IsLoaded), "not loaded");
				panel.Children.Remove(a);
				Assert.True(Pump(() => !a.Peer.IsLoaded), "not unloaded");
				var away = new BitmapImage();
				info.Image = away;
				Assert.Same(away, b.ItemImages[0].Source);
				Assert.NotSame(away, a.ItemImages[0].Source);
				panel.Children.Add(a);
				Assert.True(Pump(() => ReferenceEquals(a.ItemImages[0].Source, away)), "did not follow again");
				var back = new BitmapImage();
				info.Image = back;
				Assert.Same(back, a.ItemImages[0].Source);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_dynamic_source_invalidated_while_the_player_is_out_of_the_tree_loads_on_return()
	{
		Run(() =>
		{
			var source = new FakeDynamicSource();
			var player = new AnimatedVisualPlayer { Source = source, AutoPlay = false };
			var panel = new StackPanel();
			panel.Children.Add(player);
			var window = new Window { NoActivate = true, Content = panel };
			try
			{
				window.Activate();
				Assert.True(Pump(() => player.Peer.IsLoaded && player.IsAnimatedVisualLoaded), "not loaded");
				panel.Children.Remove(player);
				Assert.True(Pump(() => !player.IsAnimatedVisualLoaded), "not unloaded");
				int requests = source.Requests.Count;
				source.Invalidate();
				Assert.Equal(requests, source.Requests.Count);
				Assert.False(player.IsAnimatedVisualLoaded);
				panel.Children.Add(player);
				Assert.True(Pump(() => player.IsAnimatedVisualLoaded), "not loaded again");
				Assert.Equal(requests + 1, source.Requests.Count);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void The_small_argument_types_carry_their_values()
	{
		Run(() =>
		{
			Assert.Equal(0.5, new RefreshInteractionRatioChangedEventArgs(0.5).InteractionRatio);
			Assert.True(new HasValidationErrorsChangedEventArgs(true).NewValue);
			var usage = (AttributeUsageAttribute)Attribute.GetCustomAttribute(
				typeof(InputPropertyAttribute), typeof(AttributeUsageAttribute))!;
			Assert.Equal(AttributeTargets.Field, usage.ValidOn);
			Assert.NotNull(RefreshVisualizer.InfoProviderProperty);
		});
	}

	static (byte A, byte R, byte G, byte B) Pixel(WidgetPixels pixels, int x, int y) => pixels.At(x, y);

	[Fact]
	public void The_overlay_presenter_draws_the_source_silhouette_in_the_replacement_color()
	{
		var red = Color.FromArgb(255, 255, 0, 0);
		var blue = Color.FromArgb(255, 0, 0, 255);
		Run(() =>
		{
			var source = new Ellipse { Width = 60, Height = 60, Fill = new SolidColorBrush(red) };
			var overlay = new MonochromaticOverlayPresenter
			{
				Width = 60, Height = 60, SourceElement = source, ReplacementColor = blue,
				Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
			};
			var row = new StackPanel
			{
				Orientation = Orientation.Horizontal, Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			};
			row.Children.Add(source);
			row.Children.Add(overlay);
			var window = new Window { NoActivate = true, Content = row };
			try
			{
				window.Activate();
				Assert.True(Pump(() => overlay.Peer.IsLoaded && overlay.Peer.ActualWidth >= 60 && window.Visible),
					"not laid out");
				Assert.True(overlay.Peer.Widget.ComputeBounds(window.Peer.Widget, out var b));
				int cx = (int)Math.Round(b.X + 30), cy = (int)Math.Round(b.Y + 30);
				int corner = (int)Math.Round(b.X + 2), cornerY = (int)Math.Round(b.Y + 2);
				bool centerIsBlue = false;
				WidgetPixels? shot = null;
				Assert.True(Pump(() =>
				{
					shot = WidgetPixels.Capture(window.Peer.Widget);
					if (shot.Width <= cx || shot.Height <= cy)
						return false;
					var c = Pixel(shot, cx, cy);
					centerIsBlue = c.B > 200 && c.R < 60 && c.G < 60;
					return centerIsBlue;
				}, 8000), $"the silhouette was never drawn in the replacement colour; centre {(shot == null ? "none" : shot.At(cx, cy).ToString())}");
				var corn = Pixel(shot!, corner, cornerY);
				Assert.True(corn.R > 230 && corn.G > 230 && corn.B > 230,
					$"the corner outside the silhouette shows the background, got {corn.R},{corn.G},{corn.B}");
				var src = Pixel(shot!, (int)Math.Round(b.X - 30), cy);
				Assert.True(src.R > 200 && src.B < 60, "the source itself is unchanged");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void The_overlay_presenter_is_a_plain_grid_without_a_source_or_color()
	{
		Run(() =>
		{
			var overlay = new MonochromaticOverlayPresenter();
			Assert.IsAssignableFrom<Grid>(overlay);
			Assert.Equal(default(Color), overlay.ReplacementColor);
			Assert.Null(overlay.SourceElement);
			var white = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255));
			overlay.Background = white;
			overlay.SourceElement = new Ellipse();
			overlay.ReplacementColor = Color.FromArgb(255, 0, 0, 255);
			overlay.SourceElement = null!;
			Assert.Same(white, overlay.Background);
		});
	}
}
