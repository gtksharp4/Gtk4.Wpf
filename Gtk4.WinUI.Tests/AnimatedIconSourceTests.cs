using System;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;
using WpfC = System.Windows.Controls;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>AnimatedIcon.Source: the icon hosts the visual and plays its state transitions between markers.</summary>
public class AnimatedIconSourceTests : GtkTestBase, IDisposable
{
	public AnimatedIconSourceTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static void Step(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	static float Progress(FakeSource source)
	{
		source.Created[^1].RootVisual.Properties.TryGetScalar("Progress", out var value);
		return value;
	}

	[Fact]
	public void The_source_replaces_the_fallback_icon_and_gives_the_icon_its_natural_size()
	{
		Run(() =>
		{
			var source = new FakeSource();
			var icon = new AnimatedIcon { FallbackIconSource = new SymbolIconSource { Symbol = Symbol.Home } };
			Assert.NotEqual(string.Empty, ((WpfC.TextBlock)icon.Peer).Text);
			icon.Source = source;
			Assert.Equal(string.Empty, ((WpfC.TextBlock)icon.Peer).Text);
			Assert.Single(source.Created);
			Assert.Equal(100, ((WpfC.TextBlock)icon.Peer).Width);
			icon.Source = null!;
			Assert.True(source.Created[0].Disposed);
			Assert.NotEqual(string.Empty, ((WpfC.TextBlock)icon.Peer).Text);
		});
	}

	[Fact]
	public void A_source_with_no_visual_leaves_the_fallback_icon()
	{
		Run(() =>
		{
			var icon = new AnimatedIcon
			{
				FallbackIconSource = new FontIconSource { Glyph = "" },
				Source = new FakeSource { ReturnsNothing = true },
			};
			Assert.Equal("", ((WpfC.TextBlock)icon.Peer).Text);
		});
	}

	[Fact]
	public void A_solid_foreground_is_passed_to_the_source()
	{
		Run(() =>
		{
			var source = new FakeSource();
			var blue = Color.FromArgb(255, 0, 0, 255);
			var icon = new AnimatedIcon { Foreground = new SolidColorBrush(blue), Source = source };
			Assert.Equal(blue, source.ColorProperties["Foreground"]);
			var green = Color.FromArgb(255, 0, 255, 0);
			icon.Foreground = new SolidColorBrush(green);
			Assert.Equal(green, source.ColorProperties["Foreground"]);
		});
	}

	[Fact]
	public void A_state_change_plays_the_marked_transition()
	{
		Run(() =>
		{
			var source = new FakeSource();
			var icon = new AnimatedIcon { Source = source };
			AnimatedIcon.SetState(icon, "Normal");
			Step(1000);
			Assert.Equal(0f, Progress(source));
			AnimatedIcon.SetState(icon, "PointerOver");
			Step(500);
			Assert.Equal(0.25f, Progress(source), 3);
			Step(1000);
			Assert.Equal(0.5f, Progress(source), 3);
			AnimatedIcon.SetState(icon, "Normal");
			Step(1000);
			Assert.Equal(1f, Progress(source), 3);
		});
	}

	[Fact]
	public void The_state_set_on_an_ancestor_reaches_the_icon()
	{
		Run(() =>
		{
			var source = new FakeSource();
			var icon = new AnimatedIcon { Source = source };
			var panel = new StackPanel();
			panel.Children.Add(icon);
			AnimatedIcon.SetState(panel, "Normal");
			AnimatedIcon.SetState(panel, "PointerOver");
			Step(1000);
			Assert.Equal(0.5f, Progress(source), 3);
		});
	}

	[Fact]
	public void A_state_without_markers_leaves_the_progress_alone()
	{
		Run(() =>
		{
			var source = new FakeSource();
			var icon = new AnimatedIcon { Source = source };
			AnimatedIcon.SetState(icon, "Pressed");
			AnimatedIcon.SetState(icon, "Disabled");
			Step(1000);
			Assert.Equal(0f, Progress(source));
		});
	}

	[Fact]
	public void The_state_of_another_element_does_not_play_the_icon()
	{
		Run(() =>
		{
			var source = new FakeSource();
			var icon = new AnimatedIcon { Source = source };
			var other = new Border();
			AnimatedIcon.SetState(other, "Normal");
			AnimatedIcon.SetState(other, "PointerOver");
			Step(1000);
			Assert.Equal(0f, Progress(source));
		});
	}
}
