using System;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.Interactions;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The VisualInteractionSource fed by the pointer events of an element (raised through the engine's managed seam, no
/// real input) and the tracker it drives.
/// </summary>
public sealed class InteractionSourceTests : GtkTestBase, IDisposable
{
	static readonly double Lam = -Math.Log(1 - 0.95);

	TimeSpan _now = TimeSpan.FromSeconds(10);
	readonly Func<TimeSpan> _oldTime = VisualInteractionSource.TimeSource;
	readonly Func<WpfInput.ModifierKeys> _oldModifiers = VisualInteractionSource.ModifierSource;
	WpfInput.ModifierKeys _modifiers;

	public InteractionSourceTests()
	{
		AnimationClock.Manual = true;
		VisualInteractionSource.TimeSource = () => _now;
		VisualInteractionSource.ModifierSource = () => _modifiers;
	}

	public void Dispose()
	{
		AnimationClock.Manual = false;
		VisualInteractionSource.TimeSource = _oldTime;
		VisualInteractionSource.ModifierSource = _oldModifiers;
		WpfInput.Mouse.SetButtonState(WpfInput.MouseButton.Left, WpfInput.MouseButtonState.Released);
	}

	sealed class Setup
	{
		public Rectangle Element = new Rectangle();
		public RecordingOwner Owner = new RecordingOwner();
		public InteractionTracker Tracker = null!;
		public VisualInteractionSource Source = null!;
	}

	Setup NewSetup(Action<VisualInteractionSource>? configure = null)
	{
		var s = new Setup();
		var visual = ElementCompositionPreview.GetElementVisual(s.Element);
		s.Tracker = InteractionTracker.CreateWithOwner(visual.Compositor, s.Owner);
		s.Tracker.MaxPosition = new Vector3(2000, 2000, 0);
		s.Tracker.TryUpdatePosition(new Vector3(500, 500, 0));
		s.Owner.Values.Clear();
		s.Source = VisualInteractionSource.Create(visual);
		s.Source.PositionXSourceMode = InteractionSourceMode.EnabledWithInertia;
		s.Source.PositionYSourceMode = InteractionSourceMode.EnabledWithInertia;
		configure?.Invoke(s.Source);
		s.Tracker.InteractionSources.Add(s.Source);
		s.Element.PointerPressed += (o, e) => s.Source.TryRedirectForManipulation(e.GetCurrentPoint(s.Element));
		return s;
	}

	static readonly Wpf.Point Origin = new Wpf.Point(50, 50);

	void Press(Setup s) => s.Element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, Origin, 1, true);

	void Release(Setup s, Wpf.Point at) => s.Element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, at, 1, false);

	void Move(Setup s, Wpf.Point to, int advanceMs = 16)
	{
		_now += TimeSpan.FromMilliseconds(advanceMs);
		s.Element.Peer.RaiseMouseMove(to);
	}

	static void Step(int milliseconds = 16) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	static void RunToIdle(InteractionTracker tracker)
	{
		for (int i = 0; i < 3000 && tracker.StateName != "Idle"; i++)
			Step();
		Assert.Equal("Idle", tracker.StateName);
	}

	[Fact]
	public void A_redirected_drag_moves_the_position_against_the_pointer_and_inertia_continues_it()
	{
		Run(() =>
		{
			var s = NewSetup();
			Press(s);
			Assert.Equal("Idle", s.Tracker.StateName);
			Move(s, new Wpf.Point(50, 48));
			Assert.Equal("Idle", s.Tracker.StateName);
			for (int i = 1; i <= 5; i++)
				Move(s, new Wpf.Point(50, 50 - 10 * i));
			Assert.Equal("Interacting", s.Tracker.StateName);
			Assert.Equal("Interacting", s.Owner.Last);
			// Dragging up by 50 px scrolls the content down: the position grows.
			Assert.Equal(new Vector3(500, 550, 0), s.Tracker.Position);
			Assert.Equal(new Vector3(0, 50, 0), s.Source.Position);

			Release(s, new Wpf.Point(50, 0));
			Assert.Equal("Inertia", s.Tracker.StateName);
			var args = s.Owner.Inertia!;
			Assert.False(args.IsInertiaFromImpulse);
			Assert.InRange(args.PositionVelocityInPixelsPerSecond.Y, 600, 900);
			Assert.Equal(0f, args.PositionVelocityInPixelsPerSecond.X);
			Assert.Equal(550 + args.PositionVelocityInPixelsPerSecond.Y / Lam, args.NaturalRestingPosition.Y, 1);

			RunToIdle(s.Tracker);
			Assert.Equal(args.NaturalRestingPosition.Y, s.Tracker.Position.Y, 0);
			Assert.Equal(500f, s.Tracker.Position.X);
		});
	}

	[Fact]
	public void A_drag_that_stalls_before_the_release_passes_through_inertia_and_rests_at_once()
	{
		Run(() =>
		{
			var s = NewSetup();
			Press(s);
			Move(s, new Wpf.Point(50, 30));
			Move(s, new Wpf.Point(50, 10));
			_now += TimeSpan.FromMilliseconds(400);
			Release(s, new Wpf.Point(50, 10));
			Assert.Equal("Inertia", s.Tracker.StateName);
			Assert.Equal(Vector3.Zero, s.Owner.Inertia!.PositionVelocityInPixelsPerSecond);
			RunToIdle(s.Tracker);
			Assert.Equal(new[] { "Interacting", "Inertia", "Idle" }, s.Owner.States.ToArray());
			Assert.Equal(540f, s.Tracker.Position.Y);
		});
	}

	[Fact]
	public void A_press_without_movement_leaves_the_trackers_alone_and_a_source_with_no_enabled_axis_ignores_it()
	{
		Run(() =>
		{
			var s = NewSetup();
			Press(s);
			Move(s, new Wpf.Point(52, 51));
			Release(s, new Wpf.Point(52, 51));
			Assert.Equal("Idle", s.Tracker.StateName);
			Assert.Empty(s.Owner.States);
			Assert.False(WpfInput.Mouse.Captured == s.Element.Peer);

			var off = NewSetup(source =>
			{
				source.PositionXSourceMode = InteractionSourceMode.Disabled;
				source.PositionYSourceMode = InteractionSourceMode.Disabled;
			});
			Press(off);
			Move(off, new Wpf.Point(50, 0));
			Assert.Equal("Idle", off.Tracker.StateName);
			Assert.Equal(500f, off.Tracker.Position.Y);
			Release(off, new Wpf.Point(50, 0));
		});
	}

	[Fact]
	public void Removing_the_source_during_a_drag_ends_the_interaction_of_the_tracker()
	{
		Run(() =>
		{
			var s = NewSetup();
			Press(s);
			Move(s, new Wpf.Point(50, 30));
			Move(s, new Wpf.Point(50, 10));
			Assert.Equal("Interacting", s.Tracker.StateName);
			s.Tracker.InteractionSources.Remove(s.Source);
			Assert.NotEqual("Interacting", s.Tracker.StateName);
			RunToIdle(s.Tracker);
			s.Tracker.TryUpdatePosition(new Vector3(7, 8, 0));
			Assert.Equal(new Vector3(7, 8, 0), s.Tracker.Position);
		});
	}

	[Fact]
	public void A_source_mode_without_inertia_stops_at_the_release_and_a_disabled_axis_does_not_move()
	{
		Run(() =>
		{
			var s = NewSetup(source =>
			{
				source.PositionYSourceMode = InteractionSourceMode.EnabledWithoutInertia;
				source.PositionXSourceMode = InteractionSourceMode.Disabled;
			});
			Press(s);
			for (int i = 1; i <= 4; i++)
				Move(s, new Wpf.Point(50 - 10 * i, 50 - 10 * i));
			Release(s, new Wpf.Point(10, 10));
			Assert.Equal("Inertia", s.Tracker.StateName);
			Step();
			Assert.Equal("Idle", s.Tracker.StateName);
			Assert.Equal(new Vector3(500, 540, 0), s.Tracker.Position);
		});
	}

	[Fact]
	public void Rails_lock_the_other_axis_when_the_drag_is_mostly_along_one()
	{
		Run(() =>
		{
			var s = NewSetup(source =>
			{
				source.IsPositionXRailsEnabled = true;
				source.PositionXSourceMode = InteractionSourceMode.EnabledWithoutInertia;
				source.PositionYSourceMode = InteractionSourceMode.EnabledWithoutInertia;
			});
			Press(s);
			Move(s, new Wpf.Point(46, 20));
			Move(s, new Wpf.Point(42, 0));
			Release(s, new Wpf.Point(42, 0));
			Assert.Equal(new Vector3(500, 550, 0), s.Tracker.Position);
		});
	}

	[Fact]
	public void Delta_modifiers_change_the_input_before_it_reaches_the_tracker()
	{
		Run(() =>
		{
			var s = NewSetup(source => source.PositionYSourceMode = InteractionSourceMode.EnabledWithoutInertia);
			var halve = CompositionConditionalValue.Create(s.Tracker.Compositor);
			halve.Condition = s.Tracker.Compositor.CreateExpressionAnimation("true");
			halve.Value = s.Tracker.Compositor.CreateExpressionAnimation("source.DeltaPosition.Y / 2");
			halve.Value.SetReferenceParameter("source", s.Source);
			s.Source.ConfigureDeltaPositionYModifiers(new[] { halve });
			Press(s);
			Move(s, new Wpf.Point(50, 30));
			Assert.Equal(new Vector3(0, 20, 0), s.Source.DeltaPosition);
			Release(s, new Wpf.Point(50, 30));
			Assert.Equal(510f, s.Tracker.Position.Y);
		});
	}

	[Fact]
	public void The_pointer_input_is_ignored_until_the_application_redirects_it()
	{
		Run(() =>
		{
			var plain = new Setup();
			var visual = ElementCompositionPreview.GetElementVisual(plain.Element);
			plain.Tracker = InteractionTracker.Create(visual.Compositor);
			plain.Tracker.MaxPosition = new Vector3(100, 100, 0);
			plain.Source = VisualInteractionSource.Create(visual);
			plain.Source.PositionYSourceMode = InteractionSourceMode.EnabledWithInertia;
			plain.Tracker.InteractionSources.Add(plain.Source);
			Press(plain);
			Move(plain, new Wpf.Point(50, 20));
			Release(plain, new Wpf.Point(50, 20));
			Assert.Equal(Vector3.Zero, plain.Tracker.Position);
			Assert.Equal("Idle", plain.Tracker.StateName);
		});
	}

	// ---- the wheel -------------------------------------------------------------------------------------------

	[Fact]
	public void The_wheel_is_ignored_with_the_default_redirection_mode()
	{
		Run(() =>
		{
			var s = NewSetup();
			bool handled = s.Element.Peer.RaiseMouseWheel(-120);
			Assert.False(handled);
			Assert.Equal("Idle", s.Tracker.StateName);
			Assert.Equal(500f, s.Tracker.Position.Y);
		});
	}

	[Fact]
	public void A_wheel_notch_carries_the_position_by_inertia_as_an_impulse()
	{
		Run(() =>
		{
			var s = NewSetup(source => source.ManipulationRedirectionMode =
				VisualInteractionSourceRedirectionMode.PointerWheelOnly);
			Assert.True(s.Element.Peer.RaiseMouseWheel(-120));
			Assert.Equal("Inertia", s.Tracker.StateName);
			Assert.True(s.Owner.Inertia!.IsInertiaFromImpulse);
			Assert.Equal(548f, s.Owner.Inertia.NaturalRestingPosition.Y, 1);
			RunToIdle(s.Tracker);
			Assert.Equal(548f, s.Tracker.Position.Y, 0);
			s.Element.Peer.RaiseMouseWheel(120);
			s.Element.Peer.RaiseMouseWheel(120);
			RunToIdle(s.Tracker);
			Assert.Equal(452f, s.Tracker.Position.Y, 0);
			Assert.Equal(500f, s.Tracker.Position.X);
		});
	}

	[Fact]
	public void The_wheel_with_Shift_scrolls_horizontally_and_without_inertia_steps_at_once()
	{
		Run(() =>
		{
			var s = NewSetup(source =>
			{
				source.ManipulationRedirectionMode = VisualInteractionSourceRedirectionMode.CapableTouchpadAndPointerWheel;
				source.PositionXSourceMode = InteractionSourceMode.EnabledWithoutInertia;
			});
			_modifiers = WpfInput.ModifierKeys.Shift;
			s.Element.Peer.RaiseMouseWheel(-120);
			Assert.Equal("Inertia", s.Tracker.StateName);
			Step();
			Assert.Equal("Idle", s.Tracker.StateName);
			Assert.Equal(new Vector3(548, 500, 0), s.Tracker.Position);
			Assert.Contains("Interacting", s.Owner.States);
		});
	}

	[Fact]
	public void The_wheel_configuration_can_disable_an_axis()
	{
		Run(() =>
		{
			var s = NewSetup(source =>
			{
				source.ManipulationRedirectionMode = VisualInteractionSourceRedirectionMode.PointerWheelOnly;
				source.PointerWheelConfig.PositionYSourceMode = InteractionSourceRedirectionMode.Disabled;
			});
			Assert.False(s.Element.Peer.RaiseMouseWheel(-120));
			Assert.Equal("Idle", s.Tracker.StateName);
		});
	}

	[Fact]
	public void The_wheel_with_Ctrl_changes_the_scale_about_the_pointer()
	{
		Run(() =>
		{
			var s = NewSetup(source =>
			{
				source.ManipulationRedirectionMode = VisualInteractionSourceRedirectionMode.PointerWheelOnly;
				source.ScaleSourceMode = InteractionSourceMode.EnabledWithoutInertia;
			});
			s.Tracker.MaxScale = 3;
			_modifiers = WpfInput.ModifierKeys.Control;
			s.Element.Peer.RaiseMouseWheel(120);
			Assert.Equal(1.1f, s.Tracker.Scale, 3);
			Assert.Equal(1.1f, s.Source.Scale, 3);
			Assert.Equal("Inertia", s.Tracker.StateName);
			Step();
			Assert.Equal("Idle", s.Tracker.StateName);
			s.Element.Peer.RaiseMouseWheel(-480);
			Assert.Equal(1f, s.Tracker.Scale, 3);
		});
	}

	[Fact]
	public void Chaining_decides_whether_the_wheel_reaches_the_ancestors_at_the_end_of_the_range()
	{
		Run(() =>
		{
			var s = NewSetup(source => source.ManipulationRedirectionMode =
				VisualInteractionSourceRedirectionMode.PointerWheelOnly);
			s.Tracker.TryUpdatePosition(new Vector3(500, 0, 0));
			// At the start of the range, scrolling up cannot move the tracker: Auto chains.
			Assert.False(s.Element.Peer.RaiseMouseWheel(120));
			s.Source.PositionYChainingMode = InteractionChainingMode.Never;
			Assert.True(s.Element.Peer.RaiseMouseWheel(120));
			s.Source.PositionYChainingMode = InteractionChainingMode.Always;
			// Always: the tracker uses the notch that moves it and the ancestors get it as well.
			Assert.False(s.Element.Peer.RaiseMouseWheel(-120));
			Assert.Equal("Inertia", s.Tracker.StateName);
		});
	}

	[Fact]
	public void A_tracker_driven_by_the_wheel_moves_a_visual_through_an_expression()
	{
		Run(() =>
		{
			var s = NewSetup(source => source.ManipulationRedirectionMode =
				VisualInteractionSourceRedirectionMode.PointerWheelOnly);
			var compositor = s.Tracker.Compositor;
			var content = compositor.CreateSpriteVisual();
			var follow = compositor.CreateExpressionAnimation("-tracker.Position");
			follow.SetReferenceParameter("tracker", s.Tracker);
			content.StartAnimation("Offset", follow);
			s.Element.Peer.RaiseMouseWheel(-120);
			RunToIdle(s.Tracker);
			Step();
			Assert.Equal(-548f, content.Offset.Y, 0);
			Assert.Equal(-500f, content.Offset.X, 0);
		});
	}

	[Fact]
	public void A_source_of_a_visual_without_an_element_takes_no_input_but_has_the_full_surface()
	{
		var compositor = new Compositor();
		var visual = compositor.CreateSpriteVisual();
		var source = VisualInteractionSource.Create(visual);
		Assert.Same(visual, source.Source);
		Assert.Equal(VisualInteractionSourceRedirectionMode.CapableTouchpadOnly, source.ManipulationRedirectionMode);
		Assert.Equal(InteractionSourceMode.Disabled, source.PositionXSourceMode);
		Assert.Equal(InteractionChainingMode.Auto, source.ScaleChainingMode);
		Assert.Equal(InteractionSourceRedirectionMode.Enabled, source.PointerWheelConfig.ScaleSourceMode);
		Assert.Equal(Vector3.Zero, source.Position);
		Assert.Equal(1f, source.Scale);
		Assert.Throws<ArgumentNullException>(() => VisualInteractionSource.Create(null!));
	}
}
