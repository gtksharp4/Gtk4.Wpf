using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using global::Windows.ApplicationModel.DataTransfer.DragDrop;
using global::Windows.Foundation;
using Windows.System;
using Windows.UI.Core;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The routed event identifiers and <see cref="AddHandler"/>. A handler added without handledEventsToo is added to the
/// element's CLR event of the same name, the one dispatch path the layer has. A handler added with handledEventsToo is
/// kept apart and called after the element's other handlers, also when an element below already handled the event.
/// </summary>
public partial class UIElement
{
	Dictionary<RoutedEvent, Delegate>? _handledTooHandlers;
	HashSet<RoutedEvent>? _handledTooHooked;

	public static RoutedEvent PointerPressedEvent { get; } = new RoutedEvent(
		"PointerPressed", typeof(PointerEventHandler),
		(e, d) => e.PointerPressed += (PointerEventHandler)d, (e, d) => e.PointerPressed -= (PointerEventHandler)d,
		e => e.Peer.AddHandler(Wpf.UIElement.MouseDownEvent, new WpfInput.MouseButtonEventHandler((s, a) =>
			e.RaisePointerHandledToo(PointerPressedEvent!, a, KindOf(a, true), 0)), true));

	public static RoutedEvent PointerReleasedEvent { get; } = new RoutedEvent(
		"PointerReleased", typeof(PointerEventHandler),
		(e, d) => e.PointerReleased += (PointerEventHandler)d, (e, d) => e.PointerReleased -= (PointerEventHandler)d,
		e => e.Peer.AddHandler(Wpf.UIElement.MouseUpEvent, new WpfInput.MouseButtonEventHandler((s, a) =>
			e.RaisePointerHandledToo(PointerReleasedEvent!, a, KindOf(a, false), 0)), true));

	public static RoutedEvent PointerMovedEvent { get; } = new RoutedEvent(
		"PointerMoved", typeof(PointerEventHandler),
		(e, d) => e.PointerMoved += (PointerEventHandler)d, (e, d) => e.PointerMoved -= (PointerEventHandler)d,
		e => e.Peer.AddHandler(Wpf.UIElement.MouseMoveEvent, new WpfInput.MouseEventHandler((s, a) =>
			e.RaisePointerHandledToo(PointerMovedEvent!, a, PointerUpdateKind.Other, 0)), true));

	public static RoutedEvent PointerEnteredEvent { get; } = new RoutedEvent(
		"PointerEntered", typeof(PointerEventHandler),
		(e, d) => e.PointerEntered += (PointerEventHandler)d, (e, d) => e.PointerEntered -= (PointerEventHandler)d,
		e => e.Peer.AddHandler(Wpf.UIElement.MouseEnterEvent, new WpfInput.MouseEventHandler((s, a) =>
			e.RaisePointerHandledToo(PointerEnteredEvent!, a, PointerUpdateKind.Other, 0)), true));

	public static RoutedEvent PointerExitedEvent { get; } = new RoutedEvent(
		"PointerExited", typeof(PointerEventHandler),
		(e, d) => e.PointerExited += (PointerEventHandler)d, (e, d) => e.PointerExited -= (PointerEventHandler)d,
		e => e.Peer.AddHandler(Wpf.UIElement.MouseLeaveEvent, new WpfInput.MouseEventHandler((s, a) =>
			e.RaisePointerHandledToo(PointerExitedEvent!, a, PointerUpdateKind.Other, 0)), true));

	public static RoutedEvent PointerCaptureLostEvent { get; } = new RoutedEvent(
		"PointerCaptureLost", typeof(PointerEventHandler),
		(e, d) => e.PointerCaptureLost += (PointerEventHandler)d, (e, d) => e.PointerCaptureLost -= (PointerEventHandler)d,
		e => e.Peer.AddHandler(Wpf.UIElement.LostMouseCaptureEvent, new WpfInput.MouseEventHandler((s, a) =>
			e.RaisePointerHandledToo(PointerCaptureLostEvent!, a, PointerUpdateKind.Other, 0)), true));

	public static RoutedEvent PointerWheelChangedEvent { get; } = new RoutedEvent(
		"PointerWheelChanged", typeof(PointerEventHandler),
		(e, d) => e.PointerWheelChanged += (PointerEventHandler)d,
		(e, d) => e.PointerWheelChanged -= (PointerEventHandler)d,
		e => e.Peer.AddHandler(Wpf.UIElement.MouseWheelEvent, new WpfInput.MouseWheelEventHandler((s, a) =>
			e.RaisePointerHandledToo(PointerWheelChangedEvent!, a, PointerUpdateKind.Other, a.Delta)), true));

	/// <summary>Never raised: a mouse pointer is not cancelled, so a handler added with handledEventsToo waits likewise.</summary>
	public static RoutedEvent PointerCanceledEvent { get; } = new RoutedEvent(
		"PointerCanceled", typeof(PointerEventHandler),
		(e, d) => e.PointerCanceled += (PointerEventHandler)d, (e, d) => e.PointerCanceled -= (PointerEventHandler)d);

	public static RoutedEvent TappedEvent { get; } = new RoutedEvent(
		"Tapped", typeof(TappedEventHandler),
		(e, d) => e.Tapped += (TappedEventHandler)d, (e, d) => e.Tapped -= (TappedEventHandler)d,
		e => e.Hook(InputHook.Tap));

	public static RoutedEvent DoubleTappedEvent { get; } = new RoutedEvent(
		"DoubleTapped", typeof(DoubleTappedEventHandler),
		(e, d) => e.DoubleTapped += (DoubleTappedEventHandler)d, (e, d) => e.DoubleTapped -= (DoubleTappedEventHandler)d,
		e => e.Hook(InputHook.Tap));

	public static RoutedEvent RightTappedEvent { get; } = new RoutedEvent(
		"RightTapped", typeof(RightTappedEventHandler),
		(e, d) => e.RightTapped += (RightTappedEventHandler)d, (e, d) => e.RightTapped -= (RightTappedEventHandler)d,
		e => e.Hook(InputHook.RightTap));

	/// <summary>Never raised: Holding is a touch and pen gesture and the layer has only a mouse.</summary>
	public static RoutedEvent HoldingEvent { get; } = new RoutedEvent(
		"Holding", typeof(HoldingEventHandler),
		(e, d) => e.Holding += (HoldingEventHandler)d, (e, d) => e.Holding -= (HoldingEventHandler)d);

	public static RoutedEvent KeyDownEvent { get; } = new RoutedEvent(
		"KeyDown", typeof(KeyEventHandler),
		(e, d) => e.KeyDown += (KeyEventHandler)d, (e, d) => e.KeyDown -= (KeyEventHandler)d,
		e => e.Peer.AddHandler(Wpf.UIElement.KeyDownEvent, new WpfInput.KeyEventHandler((s, a) =>
			e.RaiseKeyHandledToo(KeyDownEvent!, a, false)), true));

	public static RoutedEvent KeyUpEvent { get; } = new RoutedEvent(
		"KeyUp", typeof(KeyEventHandler),
		(e, d) => e.KeyUp += (KeyEventHandler)d, (e, d) => e.KeyUp -= (KeyEventHandler)d,
		e => e.Peer.AddHandler(Wpf.UIElement.KeyUpEvent, new WpfInput.KeyEventHandler((s, a) =>
			e.RaiseKeyHandledToo(KeyUpEvent!, a, true)), true));

	public static RoutedEvent PreviewKeyDownEvent { get; } = new RoutedEvent(
		"PreviewKeyDown", typeof(KeyEventHandler),
		(e, d) => e.PreviewKeyDown += (KeyEventHandler)d, (e, d) => e.PreviewKeyDown -= (KeyEventHandler)d,
		e => e.Peer.AddHandler(Wpf.UIElement.PreviewKeyDownEvent, new WpfInput.KeyEventHandler((s, a) =>
			e.RaiseKeyHandledToo(PreviewKeyDownEvent!, a, false)), true));

	public static RoutedEvent PreviewKeyUpEvent { get; } = new RoutedEvent(
		"PreviewKeyUp", typeof(KeyEventHandler),
		(e, d) => e.PreviewKeyUp += (KeyEventHandler)d, (e, d) => e.PreviewKeyUp -= (KeyEventHandler)d,
		e => e.Peer.AddHandler(Wpf.UIElement.PreviewKeyUpEvent, new WpfInput.KeyEventHandler((s, a) =>
			e.RaiseKeyHandledToo(PreviewKeyUpEvent!, a, true)), true));

	public static RoutedEvent CharacterReceivedEvent { get; } = new RoutedEvent(
		"CharacterReceived", typeof(TypedEventHandler<UIElement, CharacterReceivedRoutedEventArgs>),
		(e, d) => e.CharacterReceived += (TypedEventHandler<UIElement, CharacterReceivedRoutedEventArgs>)d,
		(e, d) => e.CharacterReceived -= (TypedEventHandler<UIElement, CharacterReceivedRoutedEventArgs>)d,
		e => e.Peer.AddHandler(Wpf.UIElement.TextInputEvent, new WpfInput.TextCompositionEventHandler((s, a) =>
			e.RaiseCharacterHandledToo(a)), true));

	// The drag events, BringIntoViewRequested and NoFocusCandidateFound walk their chain themselves and call
	// InvokeHandledToo on each element, handled or not; so they need no peer hook.
	public static RoutedEvent DragEnterEvent { get; } = new RoutedEvent(
		"DragEnter", typeof(DragEventHandler),
		(e, d) => e.DragEnter += (DragEventHandler)d, (e, d) => e.DragEnter -= (DragEventHandler)d, e => { });

	public static RoutedEvent DragOverEvent { get; } = new RoutedEvent(
		"DragOver", typeof(DragEventHandler),
		(e, d) => e.DragOver += (DragEventHandler)d, (e, d) => e.DragOver -= (DragEventHandler)d, e => { });

	public static RoutedEvent DragLeaveEvent { get; } = new RoutedEvent(
		"DragLeave", typeof(DragEventHandler),
		(e, d) => e.DragLeave += (DragEventHandler)d, (e, d) => e.DragLeave -= (DragEventHandler)d, e => { });

	public static RoutedEvent DropEvent { get; } = new RoutedEvent(
		"Drop", typeof(DragEventHandler),
		(e, d) => e.Drop += (DragEventHandler)d, (e, d) => e.Drop -= (DragEventHandler)d, e => { });

	public static RoutedEvent BringIntoViewRequestedEvent { get; } = new RoutedEvent(
		"BringIntoViewRequested", typeof(TypedEventHandler<UIElement, BringIntoViewRequestedEventArgs>),
		(e, d) => e.BringIntoViewRequested += (TypedEventHandler<UIElement, BringIntoViewRequestedEventArgs>)d,
		(e, d) => e.BringIntoViewRequested -= (TypedEventHandler<UIElement, BringIntoViewRequestedEventArgs>)d,
		e => { });

	public static RoutedEvent NoFocusCandidateFoundEvent { get; } = new RoutedEvent(
		"NoFocusCandidateFound", typeof(TypedEventHandler<UIElement, NoFocusCandidateFoundEventArgs>),
		(e, d) => e.NoFocusCandidateFound += (TypedEventHandler<UIElement, NoFocusCandidateFoundEventArgs>)d,
		(e, d) => e.NoFocusCandidateFound -= (TypedEventHandler<UIElement, NoFocusCandidateFoundEventArgs>)d,
		e => { });

	// GettingFocus, LosingFocus and ContextRequested are raised on each element of the chain with one shared argument
	// object, and a handler that sets Handled stops the normal handlers above it; their hooks give handledEventsToo
	// handlers the events anyway. The manipulation events below reach an element once, so for them the flag changes
	// nothing.
	public static RoutedEvent GettingFocusEvent { get; } = new RoutedEvent(
		"GettingFocus", typeof(TypedEventHandler<UIElement, GettingFocusEventArgs>),
		(e, d) => e.GettingFocus += (TypedEventHandler<UIElement, GettingFocusEventArgs>)d,
		(e, d) => e.GettingFocus -= (TypedEventHandler<UIElement, GettingFocusEventArgs>)d,
		e => e.HookFocusPreview());

	public static RoutedEvent LosingFocusEvent { get; } = new RoutedEvent(
		"LosingFocus", typeof(TypedEventHandler<UIElement, LosingFocusEventArgs>),
		(e, d) => e.LosingFocus += (TypedEventHandler<UIElement, LosingFocusEventArgs>)d,
		(e, d) => e.LosingFocus -= (TypedEventHandler<UIElement, LosingFocusEventArgs>)d,
		e => e.HookFocusPreview());

	public static RoutedEvent ContextRequestedEvent { get; } = new RoutedEvent(
		"ContextRequested", typeof(TypedEventHandler<UIElement, ContextRequestedEventArgs>),
		(e, d) => e.ContextRequested += (TypedEventHandler<UIElement, ContextRequestedEventArgs>)d,
		(e, d) => e.ContextRequested -= (TypedEventHandler<UIElement, ContextRequestedEventArgs>)d,
		e => e.HookContext());

	public static RoutedEvent ManipulationStartedEvent { get; } = new RoutedEvent(
		"ManipulationStarted", typeof(ManipulationStartedEventHandler),
		(e, d) => e.ManipulationStarted += (ManipulationStartedEventHandler)d,
		(e, d) => e.ManipulationStarted -= (ManipulationStartedEventHandler)d);

	public static RoutedEvent ManipulationDeltaEvent { get; } = new RoutedEvent(
		"ManipulationDelta", typeof(ManipulationDeltaEventHandler),
		(e, d) => e.ManipulationDelta += (ManipulationDeltaEventHandler)d,
		(e, d) => e.ManipulationDelta -= (ManipulationDeltaEventHandler)d);

	public static RoutedEvent ManipulationInertiaStartingEvent { get; } = new RoutedEvent(
		"ManipulationInertiaStarting", typeof(ManipulationInertiaStartingEventHandler),
		(e, d) => e.ManipulationInertiaStarting += (ManipulationInertiaStartingEventHandler)d,
		(e, d) => e.ManipulationInertiaStarting -= (ManipulationInertiaStartingEventHandler)d);

	public static RoutedEvent ManipulationCompletedEvent { get; } = new RoutedEvent(
		"ManipulationCompleted", typeof(ManipulationCompletedEventHandler),
		(e, d) => e.ManipulationCompleted += (ManipulationCompletedEventHandler)d,
		(e, d) => e.ManipulationCompleted -= (ManipulationCompletedEventHandler)d);

	/// <summary>
	/// Adds <paramref name="handler"/> for <paramref name="routedEvent"/>. The handler must be the delegate type of
	/// the event (for PointerPressedEvent a <see cref="PointerEventHandler"/>). With <paramref name="handledEventsToo"/>
	/// the handler is also called for events an element below marked handled; the argument's Handled then tells
	/// whether one did. For the events that reach an element once (manipulations, and the
	/// two that are never raised) the flag changes nothing, because nothing below the element can have handled them.
	/// </summary>
	public void AddHandler(RoutedEvent routedEvent, object handler, bool handledEventsToo)
	{
		var target = Check(routedEvent, handler);
		if (!handledEventsToo || routedEvent.HookHandledToo == null)
		{
			routedEvent.Add(this, target);
			return;
		}
		_handledTooHandlers ??= new Dictionary<RoutedEvent, Delegate>();
		_handledTooHandlers.TryGetValue(routedEvent, out var existing);
		_handledTooHandlers[routedEvent] = Delegate.Combine(existing, target)!;
		_handledTooHooked ??= new HashSet<RoutedEvent>();
		if (_handledTooHooked.Add(routedEvent))
			routedEvent.HookHandledToo(this);
	}

	/// <summary>Removes a handler added with <see cref="AddHandler"/>, whichever way it was added.</summary>
	public void RemoveHandler(RoutedEvent routedEvent, object handler)
	{
		var target = Check(routedEvent, handler);
		if (_handledTooHandlers != null && _handledTooHandlers.TryGetValue(routedEvent, out var existing)
			&& Array.IndexOf(existing.GetInvocationList(), target) >= 0)
		{
			var rest = Delegate.Remove(existing, target);
			if (rest == null)
				_handledTooHandlers.Remove(routedEvent);
			else
				_handledTooHandlers[routedEvent] = rest;
			return;
		}
		routedEvent.Remove(this, target);
	}

	static Delegate Check(RoutedEvent routedEvent, object handler)
	{
		if (routedEvent == null) throw new ArgumentNullException(nameof(routedEvent));
		if (handler == null) throw new ArgumentNullException(nameof(handler));
		if (handler is not Delegate d || d.GetType() != routedEvent.HandlerType)
			throw new ArgumentException(
				"The handler of " + routedEvent.Name + " must be a " + routedEvent.HandlerType.Name + ".", nameof(handler));
		return d;
	}

	internal bool HasHandledToo => _handledTooHandlers != null;

	internal bool HasHandledTooFor(RoutedEvent routedEvent) =>
		_handledTooHandlers != null && _handledTooHandlers.ContainsKey(routedEvent);

	/// <summary>Calls the handlers added with handledEventsToo for <paramref name="routedEvent"/>, if any.</summary>
	internal void InvokeHandledToo(RoutedEvent routedEvent, object args)
	{
		if (_handledTooHandlers == null || !_handledTooHandlers.TryGetValue(routedEvent, out var list))
			return;
		foreach (var handler in list.GetInvocationList())
		{
			try
			{
				handler.DynamicInvoke(this, args);
			}
			catch (TargetInvocationException e) when (e.InnerException != null)
			{
				ExceptionDispatchInfo.Capture(e.InnerException).Throw();
			}
		}
	}

	/// <summary>
	/// For a chain walked from <paramref name="start"/> up that stopped at a handled event: gives every element above
	/// it the handlers added with handledEventsToo.
	/// </summary>
	internal static void InvokeHandledTooAbove(DependencyObject start, RoutedEvent routedEvent, object args)
	{
		for (DependencyObject? node = (start as FrameworkElement)?.ParentCore; node != null;
			node = (node as FrameworkElement)?.ParentCore)
			(node as UIElement)?.InvokeHandledToo(routedEvent, args);
	}

	void RaisePointerHandledToo(RoutedEvent routedEvent, WpfInput.MouseEventArgs e, PointerUpdateKind kind, int wheel)
	{
		var args = new PointerRoutedEventArgs(e, OriginalOf(e.OriginalSource), kind, wheel) { Handled = e.Handled };
		InvokeHandledToo(routedEvent, args);
		if (args.Handled)
			e.Handled = true;
	}

	void RaiseKeyHandledToo(RoutedEvent routedEvent, WpfInput.KeyEventArgs e, bool up)
	{
		var wpfKey = e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key;
		var status = new CorePhysicalKeyStatus(1u, 0, false, false, false, up);
		var args = new KeyRoutedEventArgs(KeyMap.ToVirtualKey(wpfKey), status, OriginalOf(e.OriginalSource))
		{
			Handled = e.Handled,
		};
		InvokeHandledToo(routedEvent, args);
		if (args.Handled)
			e.Handled = true;
	}

	void RaiseCharacterHandledToo(WpfInput.TextCompositionEventArgs e)
	{
		if (string.IsNullOrEmpty(e.Text))
			return;
		var original = OriginalOf(e.OriginalSource);
		foreach (char c in e.Text)
		{
			var args = new CharacterReceivedRoutedEventArgs(c, original) { Handled = e.Handled };
			InvokeHandledToo(CharacterReceivedEvent, args);
			if (args.Handled)
			{
				e.Handled = true;
				return;
			}
		}
	}
}
