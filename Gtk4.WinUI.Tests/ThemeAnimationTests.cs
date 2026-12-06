using System;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The theme animations (FadeIn, PopIn, Drill, Split, ...) run by a storyboard, sampled on the manual clock while the
/// storyboard runs and after it filled or stopped.
/// </summary>
public class ThemeAnimationTests : GtkTestBase
{
	sealed class ManualClock : IDisposable
	{
		public ManualClock() => AnimationClock.Manual = true;

		public void Dispose() => AnimationClock.Manual = false;
	}

	static Storyboard Begin(Timeline animation, params DependencyObject[] targets)
	{
		if (targets.Length > 0)
			Storyboard.SetTarget(animation, targets[0]);
		var board = new Storyboard();
		board.Children.Add(animation);
		board.Begin();
		AnimationClock.Advance(TimeSpan.Zero);
		return board;
	}

	static void Advance(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	[Fact]
	public void FadeIn_raises_the_opacity_from_transparent_to_the_element_value()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border { Opacity = 0.8 };
			var board = Begin(new FadeInThemeAnimation(), box);
			Assert.Equal(0.0, box.Opacity, 3);
			Advance(60);
			Assert.InRange(box.Opacity, 0.05, 0.75);
			Advance(1000);
			Assert.Equal(0.8, box.Opacity, 3);
			Assert.Equal(ClockState.Filling, board.GetCurrentState());
			board.Stop();
			Assert.Equal(0.8, box.Opacity, 3);
		});
	}

	[Fact]
	public void FadeOut_lowers_the_opacity_to_zero_and_holds_it_until_the_storyboard_stops()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var board = Begin(new FadeOutThemeAnimation(), box);
			Assert.Equal(1.0, box.Opacity, 3);
			Advance(80);
			Assert.InRange(box.Opacity, 0.05, 0.95);
			Advance(1000);
			Assert.Equal(0.0, box.Opacity, 3);
			Assert.Equal(0.0, box.Peer.Opacity, 3);
			board.Stop();
			Assert.Equal(1.0, box.Opacity, 3);
			Assert.Equal(1.0, box.Peer.Opacity, 3);
		});
	}

	[Fact]
	public void A_Duration_on_the_animation_sets_its_length()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var board = Begin(new FadeOutThemeAnimation { Duration = new Duration(TimeSpan.FromSeconds(2)) }, box);
			Advance(1000);
			Assert.InRange(box.Opacity, 0.2, 0.9);
			Assert.Equal(ClockState.Active, board.GetCurrentState());
			Advance(1500);
			Assert.Equal(0.0, box.Opacity, 3);
			board.Stop();
		});
	}

	[Fact]
	public void PopIn_slides_from_the_offsets_while_it_fades_in()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var board = Begin(new PopInThemeAnimation { FromHorizontalOffset = 30, FromVerticalOffset = -50 }, box);
			Assert.Equal(new Vector3(30, -50, 0), ThemeProbe.Translation(box));
			Assert.Equal(0.0, box.Opacity, 3);
			Advance(120);
			Assert.InRange(ThemeProbe.Translation(box).X, 0.5, 29.5);
			Assert.InRange(ThemeProbe.Translation(box).Y, -49.5, -0.5);
			Assert.InRange(box.Opacity, 0.05, 0.95);
			Advance(1000);
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(box));
			Assert.Equal(1.0, box.Opacity, 3);
			board.Stop();
		});
	}

	[Fact]
	public void PopOut_fades_out()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var board = Begin(new PopOutThemeAnimation(), box);
			Advance(1000);
			Assert.Equal(0.0, box.Opacity, 3);
			board.Stop();
			Assert.Equal(1.0, box.Opacity, 3);
		});
	}

	[Fact]
	public void PointerDown_shrinks_and_PointerUp_returns_the_scale()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border { Width = 100, Height = 60 };
			var down = Begin(new PointerDownThemeAnimation(), box);
			Advance(30);
			Assert.InRange(ThemeProbe.Scale(box).X, 0.98, 0.9999);
			Advance(500);
			Assert.Equal(0.98f, ThemeProbe.Scale(box).X, 3);
			Assert.Equal(0.98f, ThemeProbe.Scale(box).Y, 3);
			down.Stop();
			Assert.Equal(Vector3.One, ThemeProbe.Scale(box));

			var up = Begin(new PointerUpThemeAnimation(), box);
			Assert.Equal(0.98f, ThemeProbe.Scale(box).X, 3);
			Advance(60);
			Assert.InRange(ThemeProbe.Scale(box).X, 0.9801, 0.9999);
			Advance(1000);
			Assert.Equal(1.0f, ThemeProbe.Scale(box).X, 3);
			up.Stop();
		});
	}

	[Fact]
	public void A_scale_is_about_the_centre_of_the_element_and_leaves_the_centre_point_alone()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var window = new Window { NoActivate = true, Content = new Grid() };
			var box = new Border { Width = 100, Height = 60, CenterPoint = new Vector3(1, 2, 0) };
			((Grid)window.Content).Children.Add(box);
			window.Activate();
			Assert.True(Pump(() => box.ActualWidth > 0));
			var board = Begin(new PointerDownThemeAnimation(), box);
			Advance(500);
			Assert.Equal(0.98f, ThemeProbe.Scale(box).X, 3);
			Assert.Equal(new Vector3(1, 2, 0), box.CenterPoint);
			board.Stop();
			Assert.Equal(new Vector3(1, 2, 0), box.CenterPoint);
			Assert.Equal(Vector3.One, ThemeProbe.Scale(box));
			window.Close();
		});
	}

	[Theory]
	[InlineData(typeof(RepositionThemeAnimation))]
	[InlineData(typeof(SwipeBackThemeAnimation))]
	public void Reposition_and_SwipeBack_move_from_the_offset_to_the_place(Type type)
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var animation = (Timeline)Activator.CreateInstance(type)!;
			type.GetProperty("FromHorizontalOffset")!.SetValue(animation, -40.0);
			type.GetProperty("FromVerticalOffset")!.SetValue(animation, 20.0);
			var board = Begin(animation, box);
			Assert.Equal(new Vector3(-40, 20, 0), ThemeProbe.Translation(box));
			Advance(100);
			Assert.InRange(ThemeProbe.Translation(box).X, -39.5, -0.5);
			Assert.InRange(ThemeProbe.Translation(box).Y, 0.5, 19.5);
			Advance(1000);
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(box));
			board.Stop();
		});
	}

	[Fact]
	public void SwipeHint_moves_to_the_offsets_and_holds_them()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var board = Begin(new SwipeHintThemeAnimation { ToHorizontalOffset = 24, ToVerticalOffset = 6 }, box);
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(box));
			Advance(100);
			Assert.InRange(ThemeProbe.Translation(box).X, 0.5, 23.5);
			Advance(1000);
			Assert.Equal(new Vector3(24, 6, 0), ThemeProbe.Translation(box));
			board.Stop();
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(box));
		});
	}

	[Fact]
	public void DragItem_fades_to_eighty_percent()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var board = Begin(new DragItemThemeAnimation(), box);
			Advance(1000);
			Assert.Equal(0.8, box.Opacity, 3);
			board.Stop();
			Assert.Equal(1.0, box.Opacity, 3);
		});
	}

	[Theory]
	[InlineData(AnimationDirection.Left, -12, 0)]
	[InlineData(AnimationDirection.Top, 0, -12)]
	[InlineData(AnimationDirection.Right, 12, 0)]
	[InlineData(AnimationDirection.Bottom, 0, 12)]
	public void DragOver_moves_by_ToOffset_in_the_direction(AnimationDirection direction, float x, float y)
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var board = Begin(new DragOverThemeAnimation { Direction = direction, ToOffset = 12 }, box);
			Advance(1000);
			Assert.Equal(new Vector3(x, y, 0), ThemeProbe.Translation(box));
			board.Stop();
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(box));
		});
	}

	[Fact]
	public void DropTargetItem_shrinks_to_ninety_five_percent()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var board = Begin(new DropTargetItemThemeAnimation(), box);
			Advance(1000);
			Assert.Equal(0.95f, ThemeProbe.Scale(box).X, 3);
			board.Stop();
			Assert.Equal(Vector3.One, ThemeProbe.Scale(box));
		});
	}

	[Fact]
	public void DrillIn_scales_the_entering_target_up_and_fades_the_leaving_one_out()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var entering = new Border();
			var leaving = new Border();
			var animation = new DrillInThemeAnimation { EntranceTarget = entering, ExitTarget = leaving };
			var board = Begin(animation);
			Assert.Equal(0.84f, ThemeProbe.Scale(entering).X, 3);
			Assert.Equal(0.0, entering.Opacity, 3);
			Assert.Equal(1.0f, ThemeProbe.Scale(leaving).X, 3);
			Advance(150);
			Assert.InRange(ThemeProbe.Scale(entering).X, 0.85, 0.999);
			Assert.InRange(ThemeProbe.Scale(leaving).X, 1.001, 1.059);
			Advance(1000);
			Assert.Equal(1.0f, ThemeProbe.Scale(entering).X, 3);
			Assert.Equal(1.0, entering.Opacity, 3);
			Assert.Equal(1.06f, ThemeProbe.Scale(leaving).X, 3);
			Assert.Equal(0.0, leaving.Opacity, 3);
			board.Stop();
			Assert.Equal(1.0, leaving.Opacity, 3);
			Assert.Equal(1.0f, ThemeProbe.Scale(leaving).X, 3);
		});
	}

	[Fact]
	public void DrillOut_scales_the_entering_target_down_and_the_leaving_one_to_84_percent()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var entering = new Border();
			var leaving = new Border();
			var board = Begin(new DrillOutThemeAnimation { EntranceTarget = entering, ExitTarget = leaving });
			Assert.Equal(1.06f, ThemeProbe.Scale(entering).X, 3);
			Advance(1000);
			Assert.Equal(1.0f, ThemeProbe.Scale(entering).X, 3);
			Assert.Equal(0.84f, ThemeProbe.Scale(leaving).X, 3);
			Assert.Equal(0.0, leaving.Opacity, 3);
			board.Stop();
		});
	}

	[Fact]
	public void SplitOpen_and_SplitClose_cross_fade_the_panes_and_slide_the_content()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var closed = new Border();
			var opened = new Border();
			var content = new Border();
			var open = new SplitOpenThemeAnimation
			{
				ClosedTarget = closed, OpenedTarget = opened, ContentTarget = content,
				ContentTranslationDirection = AnimationDirection.Left, ContentTranslationOffset = 40,
			};
			var board = Begin(open);
			Assert.Equal(1.0, closed.Opacity, 3);
			Assert.Equal(0.0, opened.Opacity, 3);
			Assert.Equal(new Vector3(-40, 0, 0), ThemeProbe.Translation(content));
			Advance(1000);
			Assert.Equal(0.0, closed.Opacity, 3);
			Assert.Equal(1.0, opened.Opacity, 3);
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(content));
			board.Stop();

			var close = new SplitCloseThemeAnimation
			{
				ClosedTarget = closed, OpenedTarget = opened, ContentTarget = content,
				ContentTranslationDirection = AnimationDirection.Top, ContentTranslationOffset = 30,
			};
			board = Begin(close);
			Assert.Equal(0.0, closed.Opacity, 3);
			Assert.Equal(1.0, opened.Opacity, 3);
			Advance(1000);
			Assert.Equal(1.0, closed.Opacity, 3);
			Assert.Equal(0.0, opened.Opacity, 3);
			Assert.Equal(new Vector3(0, -30, 0), ThemeProbe.Translation(content));
			board.Stop();
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(content));
		});
	}

	[Fact]
	public void The_target_is_found_by_TargetName_or_the_attached_Storyboard_TargetName()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var root = new Grid();
			var first = new Border { Name = "First" };
			var second = new Border { Name = "Second" };
			root.Children.Add(first);
			root.Children.Add(second);
			var own = new FadeOutThemeAnimation { TargetName = "First" };
			var attached = new FadeOutThemeAnimation();
			Storyboard.SetTargetName(attached, "Second");
			var board = new Storyboard { NameScopeRoot = root };
			board.Children.Add(own);
			board.Children.Add(attached);
			board.Begin();
			Advance(1000);
			Assert.Equal(0.0, first.Opacity, 3);
			Assert.Equal(0.0, second.Opacity, 3);
			board.Stop();
		});
	}

	[Fact]
	public void An_unresolved_target_does_nothing_and_the_storyboard_still_completes()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var board = new Storyboard { NameScopeRoot = new Grid() };
			board.Children.Add(new FadeInThemeAnimation { TargetName = "Missing" });
			int completed = 0;
			board.Completed += (s, e) => completed++;
			board.Begin();
			Advance(1000);
			Assert.Equal(1, completed);
		});
	}

	[Fact]
	public void Two_theme_animations_on_one_element_add_their_translations_and_stop_independently()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border { Translation = new Vector3(5, 0, 0) };
			var first = Begin(new SwipeHintThemeAnimation { ToHorizontalOffset = 10 }, box);
			var second = Begin(new SwipeHintThemeAnimation { ToVerticalOffset = 7 }, box);
			Advance(1000);
			Assert.Equal(new Vector3(10, 7, 0), ThemeProbe.Translation(box));
			first.Stop();
			Assert.Equal(new Vector3(0, 7, 0), ThemeProbe.Translation(box));
			second.Stop();
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(box));
			Assert.Equal(new Vector3(5, 0, 0), box.Translation);
		});
	}

	[Fact]
	public void FillBehavior_Stop_takes_the_effect_away_at_the_end()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var board = Begin(new FadeOutThemeAnimation { FillBehavior = FillBehavior.Stop }, box);
			Advance(100);
			Assert.True(box.Opacity < 1);
			Advance(1000);
			Assert.Equal(1.0, box.Opacity, 3);
		});
	}

	[Fact]
	public void AutoReverse_returns_the_target_to_its_state()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var animation = new SwipeHintThemeAnimation
			{
				ToHorizontalOffset = 20, AutoReverse = true, Duration = new Duration(TimeSpan.FromMilliseconds(200)),
			};
			var board = Begin(animation, box);
			Advance(200);
			Assert.InRange(ThemeProbe.Translation(box).X, 19.9, 20.1);
			Advance(100);
			Assert.InRange(ThemeProbe.Translation(box).X, 0.5, 19.5);
			Advance(300);
			Assert.Equal(0f, ThemeProbe.Translation(box).X, 3);
			board.Stop();
		});
	}
}

/// <summary>A page written in XAML, compiled and loaded in process, that runs its own theme storyboards.</summary>
public class ThemeAnimationXamlRuntimeTests : GtkTestBase
{
	const string Code = "namespace GenApp { public partial class Sample : Microsoft.UI.Xaml.Controls.Page "
		+ "{ public Sample() { InitializeComponent(); } } }";

	const string Body = "<Page.Resources><Storyboard x:Key=\"S\">"
		+ "<PopInThemeAnimation TargetName=\"Box\" FromVerticalOffset=\"40\"/>"
		+ "<PointAnimationUsingKeyFrames Storyboard.TargetName=\"Box\" Storyboard.TargetProperty=\"RenderTransformOrigin\">"
		+ "<LinearPointKeyFrame KeyTime=\"0:0:1\" Value=\"1,0.5\"/></PointAnimationUsingKeyFrames>"
		+ "<ColorAnimationUsingKeyFrames Storyboard.TargetName=\"Box\" "
		+ "Storyboard.TargetProperty=\"(Border.Background).(SolidColorBrush.Color)\">"
		+ "<EasingColorKeyFrame KeyTime=\"0:0:1\" Value=\"#FFC86400\"/></ColorAnimationUsingKeyFrames>"
		+ "</Storyboard></Page.Resources><Grid><Border x:Name=\"Box\" Background=\"#FF000000\"/></Grid>";

	[Fact]
	public void A_storyboard_of_theme_animations_and_key_frames_declared_in_XAML_runs()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Body), Code);
		Run(() =>
		{
			AnimationClock.Manual = true;
			try
			{
				var page = (Page)Activator.CreateInstance(type)!;
				var box = (Border)page.FindName("Box");
				var board = (Storyboard)page.Resources["S"];
				board.NameScopeRoot = page;
				board.Begin();
				AnimationClock.Advance(TimeSpan.Zero);
				Assert.Equal(new Vector3(0, 40, 0), ThemeProbe.Translation(box));
				Assert.Equal(0.0, box.Opacity, 3);
				AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
				Assert.InRange(box.RenderTransformOrigin.X, 0.4, 0.6);
				Assert.InRange(((Microsoft.UI.Xaml.Media.SolidColorBrush)box.Background).Color.R, 90, 110);
				AnimationClock.Advance(TimeSpan.FromSeconds(2));
				Assert.Equal(Vector3.Zero, ThemeProbe.Translation(box));
				Assert.Equal(1.0, box.Opacity, 3);
				Assert.Equal(new Windows.Foundation.Point(1, 0.5), box.RenderTransformOrigin);
				Assert.Equal(200, ((Microsoft.UI.Xaml.Media.SolidColorBrush)box.Background).Color.R);
				board.Stop();
			}
			finally
			{
				AnimationClock.Manual = false;
			}
		});
	}
}
