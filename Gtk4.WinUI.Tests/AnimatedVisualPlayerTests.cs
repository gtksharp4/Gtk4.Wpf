using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// A hand-made animated visual: a 100 x 100 tree whose red 20 x 20 sprite moves to the right with the "Progress"
/// scalar of the root's properties (an expression animation), as a Lottie-generated visual does.
/// </summary>
sealed class FakeAnimatedVisual : IAnimatedVisual
{
	public FakeAnimatedVisual(Compositor compositor, TimeSpan duration, Color color)
	{
		Duration = duration;
		var root = compositor.CreateContainerVisual();
		root.Size = new Vector2(100, 100);
		root.Properties.InsertScalar("Progress", 0f);
		Sprite = compositor.CreateSpriteVisual();
		Sprite.Size = new Vector2(20, 20);
		Sprite.Brush = compositor.CreateColorBrush(color);
		root.Children.InsertAtTop(Sprite);
		var expression = compositor.CreateExpressionAnimation("Vector3(root.Properties.Progress * 80, 0, 0)");
		expression.SetReferenceParameter("root", root);
		Sprite.StartAnimation("Offset", expression);
		RootVisual = root;
	}

	public SpriteVisual Sprite { get; }

	public bool Disposed { get; private set; }

	public TimeSpan Duration { get; }

	public Visual RootVisual { get; }

	public Vector2 Size => new Vector2(100, 100);

	public void Dispose() => Disposed = true;
}

sealed class FakeSource : IAnimatedVisualSource2
{
	public bool ReturnsNothing { get; set; }

	public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(2);

	public Color Color { get; set; } = Color.FromArgb(255, 255, 0, 0);

	public List<FakeAnimatedVisual> Created { get; } = new List<FakeAnimatedVisual>();

	public Dictionary<string, Color> ColorProperties { get; } = new Dictionary<string, Color>();

	public IReadOnlyDictionary<string, double> Markers { get; } = new Dictionary<string, double>
	{
		["NormalToPointerOver_Start"] = 0.0,
		["NormalToPointerOver_End"] = 0.5,
		["PointerOverToNormal_Start"] = 0.5,
		["PointerOverToNormal_End"] = 1.0,
	};

	public void SetColorProperty(string propertyName, Color value) => ColorProperties[propertyName] = value;

	public IAnimatedVisual TryCreateAnimatedVisual(Compositor compositor, out object diagnostics)
	{
		diagnostics = "diagnostics";
		if (ReturnsNothing)
			return null!;
		var visual = new FakeAnimatedVisual(compositor, Duration, Color);
		Created.Add(visual);
		return visual;
	}
}

public class AnimatedVisualPlayerTests : GtkTestBase, IDisposable
{
	public AnimatedVisualPlayerTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static void Step(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	static float Progress(AnimatedVisualPlayer player)
	{
		((CompositionPropertySet)player.ProgressObject).TryGetScalar("Progress", out var value);
		return value;
	}

	[Fact]
	public void The_defaults_match_the_real_control()
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer();
			Assert.True(player.AutoPlay);
			Assert.Equal(1.0, player.PlaybackRate);
			Assert.Equal(Stretch.Uniform, player.Stretch);
			Assert.Equal(PlayerAnimationOptimization.Latency, player.AnimationOptimization);
			Assert.False(player.IsPlaying);
			Assert.False(player.IsAnimatedVisualLoaded);
			Assert.Equal(TimeSpan.Zero, player.Duration);
			Assert.Null(player.Source);
			Assert.Null(player.FallbackContent);
			Assert.Null(player.Diagnostics);
			Assert.Null(player.ProgressObject);
			Assert.IsAssignableFrom<FrameworkElement>(player);
		});
	}

	[Fact]
	public void A_source_is_loaded_and_the_autoplay_loops_the_progress()
	{
		Run(() =>
		{
			var source = new FakeSource();
			var player = new AnimatedVisualPlayer { Source = source };
			Assert.True(player.IsAnimatedVisualLoaded);
			Assert.True(player.IsPlaying);
			Assert.Equal(TimeSpan.FromSeconds(2), player.Duration);
			Assert.Equal("diagnostics", player.Diagnostics);
			Assert.Single(source.Created);
			Assert.Same(source.Created[0].RootVisual.Properties, player.ProgressObject);
			Assert.Equal(0f, Progress(player));
			Step(1000);
			Assert.Equal(0.5f, Progress(player), 3);
			Assert.Equal(40f, source.Created[0].Sprite.Offset.X, 2);
			Step(1500);
			Assert.Equal(0.25f, Progress(player), 3);
			Assert.True(player.IsPlaying);
		});
	}

	[Fact]
	public void Without_AutoPlay_nothing_plays_until_asked()
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer { AutoPlay = false, Source = new FakeSource() };
			Assert.True(player.IsAnimatedVisualLoaded);
			Assert.False(player.IsPlaying);
			Step(1000);
			Assert.Equal(0f, Progress(player));
		});
	}

	[Fact]
	public void PlayAsync_runs_between_two_progress_values_and_completes()
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer { AutoPlay = false, Source = new FakeSource() };
			var action = player.PlayAsync(0.25, 0.75, false);
			Assert.False(action.AsTask().IsCompleted);
			Assert.True(player.IsPlaying);
			Assert.Equal(0.25f, Progress(player), 3);
			Step(500);
			Assert.Equal(0.5f, Progress(player), 3);
			Assert.False(action.AsTask().IsCompleted);
			Step(600);
			Assert.Equal(0.75f, Progress(player), 3);
			Assert.True(action.AsTask().IsCompleted);
			Assert.False(player.IsPlaying);
		});
	}

	[Fact]
	public void PlayAsync_can_play_backwards()
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer { AutoPlay = false, Source = new FakeSource() };
			_ = player.PlayAsync(1.0, 0.5, false);
			Step(500);
			Assert.Equal(0.75f, Progress(player), 3);
		});
	}

	[Fact]
	public void PlayAsync_replaced_by_another_completes_the_first()
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer { AutoPlay = false, Source = new FakeSource() };
			var first = player.PlayAsync(0, 1, true);
			var second = player.PlayAsync(0.5, 1, false);
			Assert.True(first.AsTask().IsCompleted);
			Assert.False(second.AsTask().IsCompleted);
			Assert.Equal(0.5f, Progress(player), 3);
		});
	}

	[Fact]
	public void PlayAsync_without_a_visual_or_a_distance_completes_at_once()
	{
		Run(() =>
		{
			var empty = new AnimatedVisualPlayer();
			Assert.True(empty.PlayAsync(0, 1, false).AsTask().IsCompleted);
			var player = new AnimatedVisualPlayer { AutoPlay = false, Source = new FakeSource() };
			Assert.True(player.PlayAsync(0.5, 0.5, false).AsTask().IsCompleted);
			Assert.Equal(0.5f, Progress(player));
			Assert.False(player.IsPlaying);
		});
	}

	[Fact]
	public void PlaybackRate_speeds_the_progress_up_and_can_change_while_playing()
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer { AutoPlay = false, PlaybackRate = 2, Source = new FakeSource() };
			_ = player.PlayAsync(0, 1, false);
			Step(500);
			Assert.Equal(0.5f, Progress(player), 3);
			player.PlaybackRate = 1;
			Step(500);
			Assert.Equal(0.75f, Progress(player), 3);
		});
	}

	[Fact]
	public void Pause_holds_the_progress_and_Resume_continues_it()
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer { AutoPlay = false, Source = new FakeSource() };
			var action = player.PlayAsync(0, 1, false);
			Step(500);
			player.Pause();
			Assert.True(player.IsPlaying);
			Step(1000);
			Assert.Equal(0.25f, Progress(player), 3);
			player.Resume();
			Assert.True(player.IsPlaying);
			Step(500);
			Assert.Equal(0.5f, Progress(player), 3);
			Assert.False(action.AsTask().IsCompleted);
		});
	}

	[Fact]
	public void Stop_returns_to_zero_and_SetProgress_shows_a_position()
	{
		Run(() =>
		{
			var source = new FakeSource();
			var player = new AnimatedVisualPlayer { Source = source };
			Step(1000);
			player.Stop();
			Assert.False(player.IsPlaying);
			Assert.Equal(0f, Progress(player));
			Step(1000);
			Assert.Equal(0f, Progress(player));
			player.SetProgress(0.5);
			Step(16);
			Assert.Equal(0.5f, Progress(player));
			Assert.Equal(40f, source.Created[0].Sprite.Offset.X, 2);
			player.SetProgress(7);
			Assert.Equal(1f, Progress(player));
		});
	}


	[Fact]
	public void Stop_returns_to_where_the_play_started_and_does_nothing_without_one()
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer { AutoPlay = false, Source = new FakeSource() };
			player.SetProgress(0.8);
			player.Stop();
			Assert.Equal(0.8f, Progress(player), 3);
			var action = player.PlayAsync(0.5, 1, false);
			Step(500);
			Assert.Equal(0.75f, Progress(player), 3);
			player.Stop();
			Assert.Equal(0.5f, Progress(player), 3);
			Assert.True(action.AsTask().IsCompleted);
			Assert.False(player.IsPlaying);
		});
	}

	[Fact]
	public void Turning_AutoPlay_on_starts_the_loop_of_a_loaded_visual()
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer { AutoPlay = false, Source = new FakeSource() };
			Assert.False(player.IsPlaying);
			player.AutoPlay = true;
			Assert.True(player.IsPlaying);
			Step(1000);
			Assert.Equal(0.5f, Progress(player), 3);
		});
	}

	[Fact]
	public void Leaving_the_tree_unloads_the_visual_and_entering_it_again_recreates_it()
	{
		Run(() =>
		{
			var source = new FakeSource();
			var player = new AnimatedVisualPlayer { Source = source };
			var panel = new StackPanel { Children = { player } };
			var window = new Window { NoActivate = true, Content = panel };
			window.Activate();
			try
			{
				Assert.True(Pump(() => player.IsLoaded), "the player did not load");
				Assert.True(player.IsAnimatedVisualLoaded);
				panel.Children.Remove(player);
				Assert.True(Pump(() => !player.IsAnimatedVisualLoaded), "the visual was not unloaded");
				Assert.True(source.Created[0].Disposed);
				Assert.False(player.IsPlaying);
				panel.Children.Add(player);
				Assert.True(Pump(() => player.IsAnimatedVisualLoaded), "the visual was not recreated");
				Assert.Equal(2, source.Created.Count);
				Assert.True(player.IsPlaying);
			}
			finally
			{
				window.Close();
			}
		});
	}
	[Fact]
	public void Changing_the_source_disposes_the_old_visual_and_loads_the_new_one()
	{
		Run(() =>
		{
			var first = new FakeSource();
			var second = new FakeSource { Duration = TimeSpan.FromSeconds(4) };
			var player = new AnimatedVisualPlayer { Source = first };
			player.Source = second;
			Assert.True(first.Created[0].Disposed);
			Assert.Equal(TimeSpan.FromSeconds(4), player.Duration);
			Assert.True(player.IsPlaying);
			player.Source = null!;
			Assert.True(second.Created[0].Disposed);
			Assert.False(player.IsAnimatedVisualLoaded);
			Assert.False(player.IsPlaying);
			Assert.Equal(TimeSpan.Zero, player.Duration);
			Assert.Null(player.ProgressObject);
		});
	}

	[Fact]
	public void A_source_with_no_visual_shows_the_fallback_content()
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer
			{
				Source = new FakeSource { ReturnsNothing = true },
				FallbackContent = new DataTemplate { TreeFactory = _ => new TextBlock { Text = "fallback" } },
			};
			Assert.False(player.IsAnimatedVisualLoaded);
			Assert.False(player.IsPlaying);
			player.Measure(new global::Windows.Foundation.Size(300, 300));
			Assert.True(player.DesiredSize.Width > 0);
			player.Source = new FakeSource();
			Assert.True(player.IsAnimatedVisualLoaded);
			player.Measure(new global::Windows.Foundation.Size(300, 300));
			Assert.Equal(300, player.DesiredSize.Width);
		});
	}

	[Theory]
	[InlineData(Stretch.None, 200, 50, 100, 50)]
	[InlineData(Stretch.Uniform, 200, 50, 50, 50)]
	[InlineData(Stretch.Uniform, 400, 400, 400, 400)]
	[InlineData(Stretch.Fill, 200, 50, 200, 50)]
	[InlineData(Stretch.UniformToFill, 200, 50, 200, 50)]
	public void The_stretch_sizes_the_player(Stretch stretch, double width, double height, double w, double h)
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer { Stretch = stretch, Source = new FakeSource() };
			player.Measure(new global::Windows.Foundation.Size(width, height));
			Assert.Equal(w, player.DesiredSize.Width, 2);
			Assert.Equal(h, player.DesiredSize.Height, 2);
		});
	}

	[Fact]
	public void An_unbounded_measure_gives_the_natural_size()
	{
		Run(() =>
		{
			var player = new AnimatedVisualPlayer { Source = new FakeSource() };
			player.Measure(new global::Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(100, player.DesiredSize.Width);
			Assert.Equal(100, player.DesiredSize.Height);
		});
	}
}
