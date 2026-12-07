using System;
using System.Collections.Generic;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public enum RefreshPullDirection
{
	LeftToRight = 0,
	TopToBottom = 1,
	RightToLeft = 2,
	BottomToTop = 3,
}

public enum RefreshVisualizerOrientation
{
	Auto = 0,
	Normal = 1,
	Rotate90DegreesCounterclockwise = 2,
	Rotate270DegreesCounterclockwise = 3,
}

public enum RefreshVisualizerState
{
	Idle = 0,
	Peeking = 1,
	Interacting = 2,
	Pending = 3,
	Refreshing = 4,
}

public sealed class RefreshStateChangedEventArgs
{
	internal RefreshStateChangedEventArgs(RefreshVisualizerState oldState, RefreshVisualizerState newState)
	{
		OldState = oldState;
		NewState = newState;
	}

	public RefreshVisualizerState NewState { get; }

	public RefreshVisualizerState OldState { get; }
}

/// <summary>
/// Data of a refresh request. A handler that works asynchronously takes a deferral; the visualizer returns to Idle
/// when the handler has returned and every deferral is complete.
/// </summary>
public sealed class RefreshRequestedEventArgs
{
	readonly DeferralTracker _tracker;

	internal RefreshRequestedEventArgs(DeferralTracker tracker)
	{
		_tracker = tracker;
	}

	public Deferral GetDeferral()
	{
		_tracker.Take();
		return new Deferral(_tracker.Complete);
	}
}

/// <summary>
/// The refresh indicator: it shows its <see cref="Content"/> and runs the refresh cycle. The cycle is started only
/// through <see cref="RequestRefresh"/> (or <see cref="RefreshContainer.RequestRefresh"/>): there is no pull gesture,
/// so the Peeking, Interacting and Pending states are never entered. State goes Idle, Refreshing, Idle.
/// </summary>
public partial class RefreshVisualizer : Control
{
	UIElement? _content;
	TypedEventHandler<RefreshVisualizer, RefreshRequestedEventArgs>? _refreshRequested;
	TypedEventHandler<RefreshVisualizer, RefreshStateChangedEventArgs>? _refreshStateChanged;

	public RefreshVisualizer()
	{
	}

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(UIElement), typeof(RefreshVisualizer), new PropertyMetadata(null!));

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(RefreshVisualizerOrientation), typeof(RefreshVisualizer),
		new PropertyMetadata(RefreshVisualizerOrientation.Auto));

	public static DependencyProperty StateProperty { get; } = DependencyProperty.Register(
		nameof(State), typeof(RefreshVisualizerState), typeof(RefreshVisualizer),
		new PropertyMetadata(RefreshVisualizerState.Idle));

	public UIElement Content
	{
		get => (UIElement)GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
	}

	/// <summary>Stored: the content is not rotated.</summary>
	public RefreshVisualizerOrientation Orientation
	{
		get => (RefreshVisualizerOrientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	public RefreshVisualizerState State => (RefreshVisualizerState)GetValue(StateProperty);

	public event TypedEventHandler<RefreshVisualizer, RefreshRequestedEventArgs> RefreshRequested
	{
		add => _refreshRequested += value;
		remove => _refreshRequested -= value;
	}

	public event TypedEventHandler<RefreshVisualizer, RefreshStateChangedEventArgs> RefreshStateChanged
	{
		add => _refreshStateChanged += value;
		remove => _refreshStateChanged -= value;
	}

	/// <summary>
	/// Starts a refresh: the state becomes Refreshing, RefreshRequested is raised, and the state returns to Idle once
	/// the handlers and their deferrals are done. Does nothing while a refresh is running.
	/// </summary>
	public void RequestRefresh()
	{
		if (State != RefreshVisualizerState.Idle)
			return;
		SetState(RefreshVisualizerState.Refreshing);
		var tracker = new DeferralTracker();
		var args = new RefreshRequestedEventArgs(tracker);
		tracker.Raise(() => _refreshRequested?.Invoke(this, args), () => SetState(RefreshVisualizerState.Idle));
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.ContentControl();

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		_content != null ? new DependencyObject[] { _content } : Array.Empty<DependencyObject>();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp != ContentProperty || ReferenceEquals(_content, value))
			return;
		ChildHost.Detach(_content);
		_content = (UIElement?)value;
		((WpfC.ContentControl)Peer).Content = _content?.Peer;
		ChildHost.Attach(this, _content);
	}

	void SetState(RefreshVisualizerState state)
	{
		var old = State;
		if (old == state)
			return;
		SetValue(StateProperty, state);
		_refreshStateChanged?.Invoke(this, new RefreshStateChangedEventArgs(old, state));
	}
}
