using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Storyboards that animate a property of the render transform of an element.</summary>
public class TransformAnimationTests : GtkTestBase
{
	sealed class ManualClock : IDisposable
	{
		public ManualClock() => AnimationClock.Manual = true;

		public void Dispose() => AnimationClock.Manual = false;
	}

	[Theory]
	[InlineData("(UIElement.RenderTransform).(TranslateTransform.X)")]
	[InlineData("RenderTransform.X")]
	public void A_DoubleAnimation_moves_a_TranslateTransform_through_the_property_path(string path)
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var rect = new Rectangle { RenderTransform = new TranslateTransform() };
			var animation = new DoubleAnimation { From = 0, To = 100, Duration = new Duration(TimeSpan.FromSeconds(1)) };
			Storyboard.SetTarget(animation, rect);
			Storyboard.SetTargetProperty(animation, path);
			var board = new Storyboard();
			board.Children.Add(animation);
			board.Begin();
			AnimationClock.Advance(TimeSpan.Zero);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.InRange(((TranslateTransform)rect.RenderTransform).X, 40, 60);
			Assert.InRange(rect.Peer.RenderTransform!.Value.OffsetX, 40, 60);
			board.Stop();
		});
	}

	[Fact]
	public void A_CompositeTransform_rotation_animates_and_reaches_the_peer()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var rect = new Rectangle { RenderTransform = new CompositeTransform() };
			var animation = new DoubleAnimation { From = 0, To = 90, Duration = new Duration(TimeSpan.FromSeconds(1)) };
			Storyboard.SetTarget(animation, rect);
			Storyboard.SetTargetProperty(animation, "(UIElement.RenderTransform).(CompositeTransform.Rotation)");
			var board = new Storyboard();
			board.Children.Add(animation);
			board.Begin();
			AnimationClock.Advance(TimeSpan.Zero);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(1000));
			var matrix = rect.Peer.RenderTransform!.Value;
			Assert.InRange(matrix.M12, 0.99, 1.01);
			board.Stop();
		});
	}
}
