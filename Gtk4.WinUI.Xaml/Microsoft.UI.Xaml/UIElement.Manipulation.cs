using System;
using System.Runtime.CompilerServices;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Manipulation events, raised from a mouse drag. Scope: the translate modes (<see cref="ManipulationModes.TranslateX"/>,
/// <see cref="ManipulationModes.TranslateY"/>, <see cref="ManipulationModes.All"/>; the rails modes move freely),
/// started after a drag of about four pixels with the left button. Rotate, scale and inertia need a second finger or a
/// solver and are never raised; <see cref="ManipulationModes.System"/> and None raise nothing, ManipulationStarting
/// included. A drag starts at the
/// innermost element that has a translate mode and a listener, and its ancestors do not see it.
/// </summary>
public partial class UIElement
{
	// A mouse press that an element already took as the start of its own manipulation.
	static readonly ConditionalWeakTable<WpfInput.MouseButtonEventArgs, object> _claimedPresses =
		new ConditionalWeakTable<WpfInput.MouseButtonEventArgs, object>();

	ManipulationStartingEventHandler? _manipulationStarting;
	ManipulationStartedEventHandler? _manipulationStarted;
	ManipulationDeltaEventHandler? _manipulationDelta;
	ManipulationCompletedEventHandler? _manipulationCompleted;
	ManipulationInertiaStartingEventHandler? _manipulationInertiaStarting;
	GestureEngine? _manipulationEngine;
	bool _manipulationEnding;
	Point _manipulationPosition;

	public static DependencyProperty ManipulationModeProperty { get; } = DependencyProperty.Register(
		nameof(ManipulationMode), typeof(ManipulationModes), typeof(UIElement),
		new PropertyMetadata(ManipulationModes.System));

	public ManipulationModes ManipulationMode
	{
		get => (ManipulationModes)GetValue(ManipulationModeProperty);
		set => SetValue(ManipulationModeProperty, value);
	}

	/// <summary>Raised on the press, before the manipulation starts; the handler can change the mode.</summary>
	public event ManipulationStartingEventHandler ManipulationStarting
	{
		add { _manipulationStarting += value; HookManipulation(); }
		remove => _manipulationStarting -= value;
	}

	public event ManipulationStartedEventHandler ManipulationStarted
	{
		add { _manipulationStarted += value; HookManipulation(); }
		remove => _manipulationStarted -= value;
	}

	public event ManipulationDeltaEventHandler ManipulationDelta
	{
		add { _manipulationDelta += value; HookManipulation(); }
		remove => _manipulationDelta -= value;
	}

	public event ManipulationCompletedEventHandler ManipulationCompleted
	{
		add { _manipulationCompleted += value; HookManipulation(); }
		remove => _manipulationCompleted -= value;
	}

	/// <summary>Accepted, never raised: the layer produces no inertia.</summary>
	public event ManipulationInertiaStartingEventHandler ManipulationInertiaStarting
	{
		add => _manipulationInertiaStarting += value;
		remove => _manipulationInertiaStarting -= value;
	}

	static GestureSettings SettingsOf(ManipulationModes mode)
	{
		var settings = GestureSettings.None;
		if ((mode & (ManipulationModes.TranslateX | ManipulationModes.TranslateRailsX)) != 0)
			settings |= GestureSettings.ManipulationTranslateX;
		if ((mode & (ManipulationModes.TranslateY | ManipulationModes.TranslateRailsY)) != 0)
			settings |= GestureSettings.ManipulationTranslateY;
		return settings;
	}

	void HookManipulation()
	{
		if (_manipulationEngine != null)
			return;
		var engine = _manipulationEngine = new GestureEngine();
		engine.Started = (at, cumulative) => RaiseManipulationStarted(at, cumulative);
		engine.Updated = (at, delta, cumulative, velocities) => RaiseManipulationDelta(at, delta, cumulative, velocities);
		engine.Completed = (at, cumulative, velocities) => RaiseManipulationCompleted(at, cumulative, velocities);
		var p = Peer;
		p.AddHandler(Wpf.UIElement.MouseLeftButtonDownEvent,
			new WpfInput.MouseButtonEventHandler(OnManipulationDown), true);
		p.AddHandler(Wpf.UIElement.MouseMoveEvent, new WpfInput.MouseEventHandler(OnManipulationMove), true);
		p.AddHandler(Wpf.UIElement.MouseLeftButtonUpEvent,
			new WpfInput.MouseButtonEventHandler(OnManipulationUp), true);
		p.AddHandler(Wpf.UIElement.LostMouseCaptureEvent, new WpfInput.MouseEventHandler(OnManipulationCaptureLost), true);
	}

	void OnManipulationDown(object sender, WpfInput.MouseButtonEventArgs e)
	{
		if (_claimedPresses.TryGetValue(e, out _))
			return;
		var mode = ManipulationMode;
		if (SettingsOf(mode) == GestureSettings.None)
			return;
		if (_manipulationStarting != null)
		{
			var starting = new ManipulationStartingRoutedEventArgs { Container = this, Mode = mode, OriginalSource = this };
			_manipulationStarting(this, starting);
			mode = starting.Mode;
		}
		var settings = SettingsOf(mode);
		if (settings == GestureSettings.None)
			return;
		_claimedPresses.Add(e, this);
		var engine = _manipulationEngine!;
		engine.Settings = settings;
		_manipulationEnding = false;
		var at = Position(e);
		engine.Down(at, false, e.Timestamp);
	}

	void OnManipulationMove(object sender, WpfInput.MouseEventArgs e)
	{
		var engine = _manipulationEngine!;
		if (_manipulationEnding || e.LeftButton != WpfInput.MouseButtonState.Pressed)
			return;
		engine.Move(Position(e), e.Timestamp);
	}

	void OnManipulationUp(object sender, WpfInput.MouseButtonEventArgs e)
	{
		var engine = _manipulationEngine!;
		if (engine.IsActive)
			engine.Up(Position(e), e.Timestamp);
		else
			engine.Complete();
		_manipulationEnding = false;
	}

	void OnManipulationCaptureLost(object sender, WpfInput.MouseEventArgs e)
	{
		if (_manipulationEngine!.IsActive)
			_manipulationEngine.Complete();
	}

	Point Position(WpfInput.MouseEventArgs e)
	{
		var p = e.GetPosition(Peer);
		return new Point(p.X, p.Y);
	}

	void RaiseManipulationStarted(Point at, ManipulationDelta cumulative)
	{
		_manipulationPosition = at;
		Peer.CaptureMouse();
		var args = new ManipulationStartedRoutedEventArgs
		{
			Container = this, OriginalSource = this, Position = at, Cumulative = cumulative,
		};
		_manipulationStarted?.Invoke(this, args);
		if (args.Completing)
			EndManipulation();
	}

	void RaiseManipulationDelta(
		Point at, ManipulationDelta delta, ManipulationDelta cumulative, ManipulationVelocities velocities)
	{
		if (_manipulationEnding)
			return;
		var args = new ManipulationDeltaRoutedEventArgs
		{
			Container = this, OriginalSource = this, Position = at, Delta = delta, Cumulative = cumulative,
			Velocities = velocities,
		};
		_manipulationDelta?.Invoke(this, args);
		if (args.Completing)
			EndManipulation();
	}

	void RaiseManipulationCompleted(Point at, ManipulationDelta cumulative, ManipulationVelocities velocities)
	{
		Peer.ReleaseMouseCapture();
		_manipulationCompleted?.Invoke(this, new ManipulationCompletedRoutedEventArgs
		{
			Container = this, OriginalSource = this, Position = at, Cumulative = cumulative, Velocities = velocities,
		});
	}

	void EndManipulation()
	{
		if (_manipulationEnding)
			return;
		_manipulationEnding = true;
		_manipulationEngine!.Complete();
	}
}
