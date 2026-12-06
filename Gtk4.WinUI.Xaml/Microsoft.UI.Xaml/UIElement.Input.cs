using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Pointer, gesture, keyboard and focus input. The engine peers raise WPF routed events; each WinUI event is hooked
/// on the peer the first time something listens, and bubbles through the peers' tree, so a handler marked
/// <c>Handled</c> stops the event at that element. WinUI has no tunnelling for these events.
/// </summary>
public partial class UIElement
{
	// WPF input arguments a WinUI handler already marked handled, for the hooks that also see handled events.
	static readonly ConditionalWeakTable<object, object> _winuiHandled = new ConditionalWeakTable<object, object>();

	[Flags]
	internal enum InputHook
	{
		None = 0,
		PointerPressed = 1 << 0,
		PointerReleased = 1 << 1,
		PointerMoved = 1 << 2,
		PointerEntered = 1 << 3,
		PointerExited = 1 << 4,
		PointerCaptureLost = 1 << 5,
		PointerWheel = 1 << 6,
		Tap = 1 << 7,
		RightTap = 1 << 8,
		KeyDown = 1 << 9,
		KeyUp = 1 << 10,
		Character = 1 << 11,
		Focus = 1 << 12,
	}

	InputHook _hooked;
	PointerEventHandler? _pointerPressed;
	PointerEventHandler? _pointerReleased;
	PointerEventHandler? _pointerMoved;
	PointerEventHandler? _pointerEntered;
	PointerEventHandler? _pointerExited;
	PointerEventHandler? _pointerCaptureLost;
	PointerEventHandler? _pointerCanceled;
	PointerEventHandler? _pointerWheelChanged;
	TappedEventHandler? _tapped;
	DoubleTappedEventHandler? _doubleTapped;
	RightTappedEventHandler? _rightTapped;
	HoldingEventHandler? _holding;
	KeyEventHandler? _keyDown;
	KeyEventHandler? _keyUp;
	TypedEventHandler<UIElement, CharacterReceivedRoutedEventArgs>? _characterReceived;
	bool _tapArmed;

	public static DependencyProperty IsTapEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTapEnabled), typeof(bool), typeof(UIElement), new PropertyMetadata(true));

	public static DependencyProperty IsDoubleTapEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsDoubleTapEnabled), typeof(bool), typeof(UIElement), new PropertyMetadata(true));

	public static DependencyProperty IsRightTapEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsRightTapEnabled), typeof(bool), typeof(UIElement), new PropertyMetadata(true));

	public static DependencyProperty IsHoldingEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsHoldingEnabled), typeof(bool), typeof(UIElement), new PropertyMetadata(true));

	public bool IsTapEnabled
	{
		get => (bool)GetValue(IsTapEnabledProperty);
		set => SetValue(IsTapEnabledProperty, value);
	}

	public bool IsDoubleTapEnabled
	{
		get => (bool)GetValue(IsDoubleTapEnabledProperty);
		set => SetValue(IsDoubleTapEnabledProperty, value);
	}

	public bool IsRightTapEnabled
	{
		get => (bool)GetValue(IsRightTapEnabledProperty);
		set => SetValue(IsRightTapEnabledProperty, value);
	}

	public bool IsHoldingEnabled
	{
		get => (bool)GetValue(IsHoldingEnabledProperty);
		set => SetValue(IsHoldingEnabledProperty, value);
	}

	public event PointerEventHandler PointerPressed
	{
		add { _pointerPressed += value; Hook(InputHook.PointerPressed); }
		remove => _pointerPressed -= value;
	}

	public event PointerEventHandler PointerReleased
	{
		add { _pointerReleased += value; Hook(InputHook.PointerReleased); }
		remove => _pointerReleased -= value;
	}

	public event PointerEventHandler PointerMoved
	{
		add { _pointerMoved += value; Hook(InputHook.PointerMoved); }
		remove => _pointerMoved -= value;
	}

	public event PointerEventHandler PointerEntered
	{
		add { _pointerEntered += value; Hook(InputHook.PointerEntered); }
		remove => _pointerEntered -= value;
	}

	public event PointerEventHandler PointerExited
	{
		add { _pointerExited += value; Hook(InputHook.PointerExited); }
		remove => _pointerExited -= value;
	}

	public event PointerEventHandler PointerCaptureLost
	{
		add { _pointerCaptureLost += value; Hook(InputHook.PointerCaptureLost); }
		remove => _pointerCaptureLost -= value;
	}

	/// <summary>Accepted, never raised: a mouse pointer is not cancelled.</summary>
	public event PointerEventHandler PointerCanceled
	{
		add => _pointerCanceled += value;
		remove => _pointerCanceled -= value;
	}

	public event PointerEventHandler PointerWheelChanged
	{
		add { _pointerWheelChanged += value; Hook(InputHook.PointerWheel); }
		remove => _pointerWheelChanged -= value;
	}

	public event TappedEventHandler Tapped
	{
		add { _tapped += value; Hook(InputHook.Tap); }
		remove => _tapped -= value;
	}

	public event DoubleTappedEventHandler DoubleTapped
	{
		add { _doubleTapped += value; Hook(InputHook.Tap); }
		remove => _doubleTapped -= value;
	}

	public event RightTappedEventHandler RightTapped
	{
		add { _rightTapped += value; Hook(InputHook.RightTap); }
		remove => _rightTapped -= value;
	}

	/// <summary>Accepted, never raised: Holding is a touch and pen gesture and the layer has only a mouse.</summary>
	public event HoldingEventHandler Holding
	{
		add => _holding += value;
		remove => _holding -= value;
	}

	public event KeyEventHandler KeyDown
	{
		add { _keyDown += value; Hook(InputHook.KeyDown); }
		remove => _keyDown -= value;
	}

	public event KeyEventHandler KeyUp
	{
		add { _keyUp += value; Hook(InputHook.KeyUp); }
		remove => _keyUp -= value;
	}

	public event TypedEventHandler<UIElement, CharacterReceivedRoutedEventArgs> CharacterReceived
	{
		add { _characterReceived += value; Hook(InputHook.Character); }
		remove => _characterReceived -= value;
	}

	public IReadOnlyList<Pointer> PointerCaptures =>
		Peer.IsMouseCaptured ? new[] { Pointer.Mouse } : Array.Empty<Pointer>();

	public bool CapturePointer(Pointer value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		return Peer.CaptureMouse();
	}

	public void ReleasePointerCapture(Pointer value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		Peer.ReleaseMouseCapture();
	}

	public void ReleasePointerCaptures() => Peer.ReleaseMouseCapture();

	/// <summary>The hooks a class handler (a Control override of an OnXxx method) needs from the start.</summary>
	internal virtual InputHook ClassHandlerHooks => InputHook.None;

	internal virtual void ClassPointerPressed(PointerRoutedEventArgs e) { }

	internal virtual void ClassPointerReleased(PointerRoutedEventArgs e) { }

	internal virtual void ClassPointerMoved(PointerRoutedEventArgs e) { }

	internal virtual void ClassPointerEntered(PointerRoutedEventArgs e) { }

	internal virtual void ClassPointerExited(PointerRoutedEventArgs e) { }

	internal virtual void ClassPointerCaptureLost(PointerRoutedEventArgs e) { }

	internal virtual void ClassPointerWheelChanged(PointerRoutedEventArgs e) { }

	internal virtual void ClassTapped(TappedRoutedEventArgs e) { }

	internal virtual void ClassDoubleTapped(DoubleTappedRoutedEventArgs e) { }

	internal virtual void ClassRightTapped(RightTappedRoutedEventArgs e) { }

	internal virtual void ClassKeyDown(KeyRoutedEventArgs e) { }

	internal virtual void ClassKeyUp(KeyRoutedEventArgs e) { }

	internal virtual void ClassCharacterReceived(CharacterReceivedRoutedEventArgs e) { }

	internal virtual void ClassGotFocus(RoutedEventArgs e) { }

	internal virtual void ClassLostFocus(RoutedEventArgs e) { }

	void Hook(InputHook hook)
	{
		if ((_hooked & hook) == hook)
			return;
		_hooked |= hook;
		var p = Peer;
		switch (hook)
		{
			case InputHook.PointerPressed:
				p.MouseDown += (s, e) => RaisePointer(e, KindOf(e, true), 0, ClassPointerPressed, _pointerPressed);
				break;
			case InputHook.PointerReleased:
				p.MouseUp += (s, e) => RaisePointer(e, KindOf(e, false), 0, ClassPointerReleased, _pointerReleased);
				break;
			case InputHook.PointerMoved:
				p.MouseMove += (s, e) =>
					RaisePointer(e, PointerUpdateKind.Other, 0, ClassPointerMoved, _pointerMoved);
				break;
			case InputHook.PointerEntered:
				p.MouseEnter += (s, e) =>
					RaisePointer(e, PointerUpdateKind.Other, 0, ClassPointerEntered, _pointerEntered);
				break;
			case InputHook.PointerExited:
				p.MouseLeave += (s, e) =>
					RaisePointer(e, PointerUpdateKind.Other, 0, ClassPointerExited, _pointerExited);
				break;
			case InputHook.PointerCaptureLost:
				p.LostMouseCapture += (s, e) =>
					RaisePointer(e, PointerUpdateKind.Other, 0, ClassPointerCaptureLost, _pointerCaptureLost);
				break;
			case InputHook.PointerWheel:
				p.MouseWheel += (s, e) =>
					RaisePointer(e, PointerUpdateKind.Other, e.Delta, ClassPointerWheelChanged, _pointerWheelChanged);
				break;
			case InputHook.Tap:
				// Buttons mark the press and release handled, but a tap still reaches Tapped: also see handled events.
				p.AddHandler(Wpf.UIElement.MouseLeftButtonDownEvent,
					new WpfInput.MouseButtonEventHandler((s, e) => _tapArmed = true), true);
				p.AddHandler(Wpf.UIElement.MouseLeftButtonUpEvent,
					new WpfInput.MouseButtonEventHandler(OnPeerLeftUp), true);
				break;
			case InputHook.RightTap:
				p.AddHandler(Wpf.UIElement.MouseRightButtonUpEvent,
					new WpfInput.MouseButtonEventHandler(OnPeerRightUp), true);
				break;
			case InputHook.KeyDown:
				p.KeyDown += (s, e) => RaiseKey(e, ClassKeyDown, _keyDown, false);
				break;
			case InputHook.KeyUp:
				p.KeyUp += (s, e) => RaiseKey(e, ClassKeyUp, _keyUp, true);
				break;
			case InputHook.Character:
				p.TextInput += OnPeerTextInput;
				break;
			case InputHook.Focus:
				p.GotFocus += OnPeerGotFocus;
				p.LostFocus += OnPeerLostFocus;
				break;
		}
	}

	void HookAll(InputHook hooks)
	{
		foreach (InputHook hook in Enum.GetValues(typeof(InputHook)))
			if (hook != InputHook.None && (hooks & hook) != 0)
				Hook(hook);
	}

	UIElement OriginalOf(object? source) => (source is Wpf.DependencyObject d ? OwnerOf(d) : null) ?? this;

	static PointerUpdateKind KindOf(WpfInput.MouseButtonEventArgs e, bool pressed) => e.ChangedButton switch
	{
		WpfInput.MouseButton.Left => pressed ? PointerUpdateKind.LeftButtonPressed : PointerUpdateKind.LeftButtonReleased,
		WpfInput.MouseButton.Right =>
			pressed ? PointerUpdateKind.RightButtonPressed : PointerUpdateKind.RightButtonReleased,
		WpfInput.MouseButton.Middle =>
			pressed ? PointerUpdateKind.MiddleButtonPressed : PointerUpdateKind.MiddleButtonReleased,
		WpfInput.MouseButton.XButton1 => pressed ? PointerUpdateKind.XButton1Pressed : PointerUpdateKind.XButton1Released,
		WpfInput.MouseButton.XButton2 => pressed ? PointerUpdateKind.XButton2Pressed : PointerUpdateKind.XButton2Released,
		_ => PointerUpdateKind.Other,
	};

	void RaisePointer(
		WpfInput.MouseEventArgs e, PointerUpdateKind kind, int wheel, Action<PointerRoutedEventArgs> classHandler,
		PointerEventHandler? handler)
	{
		var args = new PointerRoutedEventArgs(e, OriginalOf(e.OriginalSource), kind, wheel);
		classHandler(args);
		if (!args.Handled)
			handler?.Invoke(this, args);
		if (args.Handled)
			e.Handled = true;
	}

	void OnPeerLeftUp(object sender, WpfInput.MouseButtonEventArgs e)
	{
		bool armed = _tapArmed;
		_tapArmed = false;
		// A tap an element below already handled reaches only the handlers added with handledEventsToo.
		bool handledEarlier = _winuiHandled.TryGetValue(e, out _);
		if (handledEarlier && !HasHandledToo)
			return;
		if (!armed || !IsTapEnabled || !Peer.IsEnabled)
			return;
		var original = OriginalOf(e.OriginalSource);
		if (e.ClickCount >= 2)
		{
			// A second tap in a row is a DoubleTapped, as the UWP gesture recognizer reports it.
			if (!IsDoubleTapEnabled)
				return;
			var args = new DoubleTappedRoutedEventArgs { Source = e, OriginalSource = original, Handled = handledEarlier };
			if (!handledEarlier)
				ClassDoubleTapped(args);
			if (!args.Handled)
				_doubleTapped?.Invoke(this, args);
			InvokeHandledToo(DoubleTappedEvent, args);
			if (args.Handled)
				MarkHandled(e);
			return;
		}
		var tapped = new TappedRoutedEventArgs { Source = e, OriginalSource = original, Handled = handledEarlier };
		if (!handledEarlier)
			ClassTapped(tapped);
		if (!tapped.Handled)
			_tapped?.Invoke(this, tapped);
		InvokeHandledToo(TappedEvent, tapped);
		if (tapped.Handled)
			MarkHandled(e);
	}

	void OnPeerRightUp(object sender, WpfInput.MouseButtonEventArgs e)
	{
		bool handledEarlier = _winuiHandled.TryGetValue(e, out _);
		if ((handledEarlier && !HasHandledToo) || !IsRightTapEnabled || !Peer.IsEnabled)
			return;
		var args = new RightTappedRoutedEventArgs
		{
			Source = e, OriginalSource = OriginalOf(e.OriginalSource), Handled = handledEarlier,
		};
		if (!handledEarlier)
			ClassRightTapped(args);
		if (!args.Handled)
			_rightTapped?.Invoke(this, args);
		InvokeHandledToo(RightTappedEvent, args);
		if (args.Handled)
			MarkHandled(e);
	}

	static void MarkHandled(WpfInput.MouseButtonEventArgs e)
	{
		e.Handled = true;
		_winuiHandled.AddOrUpdate(e, e);
	}

	void RaiseKey(WpfInput.KeyEventArgs e, Action<KeyRoutedEventArgs> classHandler, KeyEventHandler? handler, bool up)
	{
		var wpfKey = e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key;
		var status = new CorePhysicalKeyStatus(1u, 0, false, false, false, up);
		var args = new KeyRoutedEventArgs(KeyMap.ToVirtualKey(wpfKey), status, OriginalOf(e.OriginalSource));
		classHandler(args);
		if (!args.Handled)
			handler?.Invoke(this, args);
		if (args.Handled)
			e.Handled = true;
	}

	void OnPeerTextInput(object sender, WpfInput.TextCompositionEventArgs e)
	{
		if (string.IsNullOrEmpty(e.Text))
			return;
		var original = OriginalOf(e.OriginalSource);
		foreach (char c in e.Text)
		{
			var args = new CharacterReceivedRoutedEventArgs(c, original);
			ClassCharacterReceived(args);
			if (!args.Handled)
				_characterReceived?.Invoke(this, args);
			if (args.Handled)
			{
				e.Handled = true;
				return;
			}
		}
	}
}
