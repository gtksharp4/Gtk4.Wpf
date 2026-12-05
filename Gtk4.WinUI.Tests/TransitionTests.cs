using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The transition types, and the OpacityTransition that tweens a change of Opacity.</summary>
public class TransitionTests : GtkTestBase
{
	sealed class ManualClock : IDisposable
	{
		public ManualClock() => AnimationClock.Manual = true;

		public void Dispose() => AnimationClock.Manual = false;
	}

	[Fact]
	public void TransitionCollection_holds_transitions_and_rejects_null()
	{
		var items = new TransitionCollection();
		var reposition = new RepositionThemeTransition();
		items.Add(reposition);
		Assert.Single(items);
		Assert.Same(reposition, items[0]);
		Assert.True(reposition.IsStaggeringEnabled);
		reposition.IsStaggeringEnabled = false;
		Assert.False(reposition.IsStaggeringEnabled);
		Assert.Throws<ArgumentNullException>(() => items.Add(null!));
		Assert.True(items.Remove(reposition));
		Assert.Empty(items);
	}

	[Fact]
	public void The_transition_properties_are_stored_on_elements()
	{
		Run(() =>
		{
			var panel = new StackPanel
			{
				Transitions = new TransitionCollection { new RepositionThemeTransition() },
				ChildrenTransitions = new TransitionCollection(),
				ScaleTransition = new Vector3Transition { Components = Vector3TransitionComponents.X },
				TranslationTransition = new Vector3Transition { Duration = TimeSpan.FromMilliseconds(50) },
				RotationTransition = new ScalarTransition(),
			};
			Assert.IsType<RepositionThemeTransition>(panel.Transitions[0]);
			Assert.Empty(panel.ChildrenTransitions);
			Assert.Equal(Vector3TransitionComponents.X, panel.ScaleTransition.Components);
			Assert.Equal(TimeSpan.FromMilliseconds(50), panel.TranslationTransition.Duration);
			var defaults = new Vector3Transition();
			Assert.Equal(Vector3TransitionComponents.X | Vector3TransitionComponents.Y | Vector3TransitionComponents.Z,
				defaults.Components);
			var grid = new ItemsControl { ItemContainerTransitions = new TransitionCollection() };
			Assert.NotNull(grid.ItemContainerTransitions);
			var presenter = new ContentPresenter { ContentTransitions = new TransitionCollection() };
			Assert.NotNull(presenter.ContentTransitions);
		});
	}

	[Fact]
	public void Opacity_without_a_transition_changes_at_once()
	{
		Run(() =>
		{
			var box = new Border();
			box.Opacity = 0.25;
			Assert.Equal(0.25, box.Opacity);
			Assert.Equal(0.25, box.Peer.Opacity);
		});
	}

	[Fact]
	public void OpacityTransition_tweens_from_the_old_to_the_new_opacity_over_its_duration()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border { OpacityTransition = new ScalarTransition { Duration = TimeSpan.FromMilliseconds(400) } };
			box.Opacity = 0;
			AnimationClock.Advance(TimeSpan.Zero);
			Assert.Equal(1.0, box.Peer.Opacity);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(200));
			Assert.InRange(box.Peer.Opacity, 0.4, 0.6);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(300));
			Assert.Equal(0.0, box.Peer.Opacity);
			Assert.Equal(0.0, box.Opacity);
		});
	}

	[Fact]
	public void A_new_Opacity_during_a_tween_restarts_it_from_the_value_shown()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border { OpacityTransition = new ScalarTransition { Duration = TimeSpan.FromMilliseconds(400) } };
			box.Opacity = 0;
			AnimationClock.Advance(TimeSpan.FromMilliseconds(200));
			box.Opacity = 1;
			AnimationClock.Advance(TimeSpan.FromMilliseconds(400));
			Assert.Equal(1.0, box.Peer.Opacity);
			Assert.Equal(1.0, box.Opacity);
		});
	}

	[Fact]
	public void A_storyboard_on_Opacity_cancels_a_running_tween()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border { OpacityTransition = new ScalarTransition { Duration = TimeSpan.FromMilliseconds(300) } };
			box.Opacity = 0;
			AnimationClock.Advance(TimeSpan.FromMilliseconds(100));
			var animation = new DoubleAnimation { To = 1, Duration = new Duration(TimeSpan.FromMilliseconds(100)) };
			Storyboard.SetTarget(animation, box);
			Storyboard.SetTargetProperty(animation, "Opacity");
			var board = new Storyboard();
			board.Children.Add(animation);
			board.Begin();
			AnimationClock.Advance(TimeSpan.FromMilliseconds(100));
			AnimationClock.Advance(TimeSpan.FromMilliseconds(400));
			Assert.Equal(1.0, box.Opacity);
			Assert.Equal(1.0, box.Peer.Opacity);
		});
	}

	[Fact]
	public void A_zero_duration_transition_applies_at_once()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border { OpacityTransition = new ScalarTransition { Duration = TimeSpan.Zero } };
			box.Opacity = 0.5;
			Assert.Equal(0.5, box.Peer.Opacity);
		});
	}
}
