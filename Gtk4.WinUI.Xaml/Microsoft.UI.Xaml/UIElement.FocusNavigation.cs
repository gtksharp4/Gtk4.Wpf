using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Input;
using global::Windows.Foundation;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Tab order and focus navigation properties, the GettingFocus and LosingFocus events, and arrow-key (XY) focus.
/// Tab itself runs in the engine, which sorts by TabIndex and cycles per container; this file mirrors
/// <see cref="TabFocusNavigation"/> onto it and answers <see cref="FocusManager"/> with the same order.
/// </summary>
public partial class UIElement
{
	static readonly ConditionalWeakTable<WpfInput.KeyboardFocusChangedEventArgs, GettingFocusEventArgs> _gettingArgs =
		new ConditionalWeakTable<WpfInput.KeyboardFocusChangedEventArgs, GettingFocusEventArgs>();

	static readonly ConditionalWeakTable<WpfInput.KeyboardFocusChangedEventArgs, LosingFocusEventArgs> _losingArgs =
		new ConditionalWeakTable<WpfInput.KeyboardFocusChangedEventArgs, LosingFocusEventArgs>();

	TypedEventHandler<UIElement, GettingFocusEventArgs>? _gettingFocus;
	TypedEventHandler<UIElement, LosingFocusEventArgs>? _losingFocus;
	TypedEventHandler<UIElement, NoFocusCandidateFoundEventArgs>? _noFocusCandidate;
	bool _focusPreviewHooked;
	bool _xyKeysHooked;

	public static DependencyProperty TabFocusNavigationProperty { get; } = DependencyProperty.Register(
		nameof(TabFocusNavigation), typeof(KeyboardNavigationMode), typeof(UIElement),
		new PropertyMetadata(KeyboardNavigationMode.Local));

	public static DependencyProperty XYFocusKeyboardNavigationProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusKeyboardNavigation), typeof(XYFocusKeyboardNavigationMode), typeof(UIElement),
		new PropertyMetadata(XYFocusKeyboardNavigationMode.Auto));

	public static DependencyProperty XYFocusUpProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusUp), typeof(DependencyObject), typeof(UIElement), new PropertyMetadata(null!));

	public static DependencyProperty XYFocusDownProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusDown), typeof(DependencyObject), typeof(UIElement), new PropertyMetadata(null!));

	public static DependencyProperty XYFocusLeftProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusLeft), typeof(DependencyObject), typeof(UIElement), new PropertyMetadata(null!));

	public static DependencyProperty XYFocusRightProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusRight), typeof(DependencyObject), typeof(UIElement), new PropertyMetadata(null!));

	public static DependencyProperty XYFocusUpNavigationStrategyProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusUpNavigationStrategy), typeof(XYFocusNavigationStrategy), typeof(UIElement),
		new PropertyMetadata(XYFocusNavigationStrategy.Auto));

	public static DependencyProperty XYFocusDownNavigationStrategyProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusDownNavigationStrategy), typeof(XYFocusNavigationStrategy), typeof(UIElement),
		new PropertyMetadata(XYFocusNavigationStrategy.Auto));

	public static DependencyProperty XYFocusLeftNavigationStrategyProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusLeftNavigationStrategy), typeof(XYFocusNavigationStrategy), typeof(UIElement),
		new PropertyMetadata(XYFocusNavigationStrategy.Auto));

	public static DependencyProperty XYFocusRightNavigationStrategyProperty { get; } = DependencyProperty.Register(
		nameof(XYFocusRightNavigationStrategy), typeof(XYFocusNavigationStrategy), typeof(UIElement),
		new PropertyMetadata(XYFocusNavigationStrategy.Auto));

	/// <summary>How Tab treats the children: Local walks them in order, Cycle wraps inside, Once visits one.</summary>
	public KeyboardNavigationMode TabFocusNavigation
	{
		get => (KeyboardNavigationMode)GetValue(TabFocusNavigationProperty);
		set => SetValue(TabFocusNavigationProperty, value);
	}

	/// <summary>Enabled makes the arrow keys move focus among the descendants.</summary>
	public XYFocusKeyboardNavigationMode XYFocusKeyboardNavigation
	{
		get => (XYFocusKeyboardNavigationMode)GetValue(XYFocusKeyboardNavigationProperty);
		set => SetValue(XYFocusKeyboardNavigationProperty, value);
	}

	public DependencyObject XYFocusUp
	{
		get => (DependencyObject)GetValue(XYFocusUpProperty);
		set => SetValue(XYFocusUpProperty, value);
	}

	public DependencyObject XYFocusDown
	{
		get => (DependencyObject)GetValue(XYFocusDownProperty);
		set => SetValue(XYFocusDownProperty, value);
	}

	public DependencyObject XYFocusLeft
	{
		get => (DependencyObject)GetValue(XYFocusLeftProperty);
		set => SetValue(XYFocusLeftProperty, value);
	}

	public DependencyObject XYFocusRight
	{
		get => (DependencyObject)GetValue(XYFocusRightProperty);
		set => SetValue(XYFocusRightProperty, value);
	}

	public XYFocusNavigationStrategy XYFocusUpNavigationStrategy
	{
		get => (XYFocusNavigationStrategy)GetValue(XYFocusUpNavigationStrategyProperty);
		set => SetValue(XYFocusUpNavigationStrategyProperty, value);
	}

	public XYFocusNavigationStrategy XYFocusDownNavigationStrategy
	{
		get => (XYFocusNavigationStrategy)GetValue(XYFocusDownNavigationStrategyProperty);
		set => SetValue(XYFocusDownNavigationStrategyProperty, value);
	}

	public XYFocusNavigationStrategy XYFocusLeftNavigationStrategy
	{
		get => (XYFocusNavigationStrategy)GetValue(XYFocusLeftNavigationStrategyProperty);
		set => SetValue(XYFocusLeftNavigationStrategyProperty, value);
	}

	public XYFocusNavigationStrategy XYFocusRightNavigationStrategy
	{
		get => (XYFocusNavigationStrategy)GetValue(XYFocusRightNavigationStrategyProperty);
		set => SetValue(XYFocusRightNavigationStrategyProperty, value);
	}

	/// <summary>Raised before an element in this subtree takes focus; a handler can cancel or redirect it.</summary>
	public event TypedEventHandler<UIElement, GettingFocusEventArgs> GettingFocus
	{
		add { _gettingFocus += value; HookFocusPreview(); }
		remove => _gettingFocus -= value;
	}

	/// <summary>Raised before the focused element of this subtree loses focus; a handler can cancel or redirect.</summary>
	public event TypedEventHandler<UIElement, LosingFocusEventArgs> LosingFocus
	{
		add { _losingFocus += value; HookFocusPreview(); }
		remove => _losingFocus -= value;
	}

	/// <summary>Raised when a directional move from the focused element finds nothing to move to.</summary>
	public event TypedEventHandler<UIElement, NoFocusCandidateFoundEventArgs> NoFocusCandidateFound
	{
		add => _noFocusCandidate += value;
		remove => _noFocusCandidate -= value;
	}

	/// <summary>The focusable descendants in the order Tab visits them (TabIndex first, then tree order).</summary>
	protected IEnumerable<DependencyObject> GetChildrenInTabFocusOrder() => TabOrderBelow(this);

	internal static IEnumerable<DependencyObject> TabOrderBelow(UIElement scope) => FocusCandidates(scope).Where(c => c != scope);

	/// <summary>Called by the focus manager after it set <paramref name="direction"/>, to tell handlers why.</summary>
	internal static FocusNavigationDirection PendingDirection { get; set; } = FocusNavigationDirection.None;

	/// <summary>Raises NoFocusCandidateFound up the tree from here; true when a handler marked it handled.</summary>
	internal bool RaiseNoFocusCandidate(FocusNavigationDirection direction)
	{
		var args = new NoFocusCandidateFoundEventArgs(direction, FocusInputDeviceKind.Keyboard);
		for (DependencyObject? node = this; node != null; node = (node as FrameworkElement)?.ParentCore)
		{
			if (node is UIElement element)
			{
				element._noFocusCandidate?.Invoke(element, args);
				element.InvokeHandledToo(NoFocusCandidateFoundEvent, args);
			}
			if (args.Handled)
			{
				InvokeHandledTooAbove(node, NoFocusCandidateFoundEvent, args);
				break;
			}
		}
		return args.Handled;
	}

	void ApplyNavigationToPeer(DependencyProperty dp, object? value)
	{
		if (dp == TabFocusNavigationProperty)
		{
			WpfInput.KeyboardNavigation.SetTabNavigation(Peer, (KeyboardNavigationMode)value! switch
			{
				KeyboardNavigationMode.Cycle => WpfInput.KeyboardNavigationMode.Cycle,
				KeyboardNavigationMode.Once => WpfInput.KeyboardNavigationMode.Once,
				_ => WpfInput.KeyboardNavigationMode.Continue,
			});
		}
		else if (dp == XYFocusKeyboardNavigationProperty && (XYFocusKeyboardNavigationMode)value!
			== XYFocusKeyboardNavigationMode.Enabled)
			HookXYKeys();
	}

	void HookXYKeys()
	{
		if (_xyKeysHooked)
			return;
		_xyKeysHooked = true;
		Peer.AddHandler(Wpf.UIElement.KeyDownEvent, new WpfInput.KeyEventHandler(OnXYKeyDown));
	}

	void OnXYKeyDown(object sender, WpfInput.KeyEventArgs e)
	{
		if (e.Handled || XYFocusKeyboardNavigation != XYFocusKeyboardNavigationMode.Enabled)
			return;
		var direction = e.Key switch
		{
			WpfInput.Key.Up => FocusNavigationDirection.Up,
			WpfInput.Key.Down => FocusNavigationDirection.Down,
			WpfInput.Key.Left => FocusNavigationDirection.Left,
			WpfInput.Key.Right => FocusNavigationDirection.Right,
			_ => FocusNavigationDirection.None,
		};
		if (direction != FocusNavigationDirection.None && FocusManager.TryMoveFocus(direction))
			e.Handled = true;
	}

	void HookFocusPreview()
	{
		if (_focusPreviewHooked)
			return;
		_focusPreviewHooked = true;
		Peer.AddHandler(WpfInput.Keyboard.PreviewGotKeyboardFocusEvent,
			new WpfInput.KeyboardFocusChangedEventHandler(OnPreviewGotKeyboardFocus), true);
		Peer.AddHandler(WpfInput.Keyboard.PreviewLostKeyboardFocusEvent,
			new WpfInput.KeyboardFocusChangedEventHandler(OnPreviewLostKeyboardFocus), true);
	}

	static FocusState StateOf(UIElement element) =>
		element._requestedFocusState != FocusState.Unfocused ? element._requestedFocusState : FocusState.Keyboard;

	void OnPreviewGotKeyboardFocus(object sender, WpfInput.KeyboardFocusChangedEventArgs e)
	{
		bool handledToo = HasHandledTooFor(GettingFocusEvent);
		if ((_gettingFocus == null && !handledToo) || OwnerOf(e.NewFocus as Wpf.DependencyObject) is not { } target)
			return;
		GettingFocusEventArgs? args;
		if (e.Handled)
		{
			// Already cancelled or redirected: only handledEventsToo handlers still see it, with the arguments in use.
			if (!handledToo || !_gettingArgs.TryGetValue(e, out args))
				return;
		}
		else
		{
			args = _gettingArgs.GetValue(e, key => new GettingFocusEventArgs(
				OwnerOf(key.OldFocus as Wpf.DependencyObject), target, StateOf(target), PendingDirection,
				FocusInputDeviceKind.Keyboard) { Original = target });
		}
		bool open = !e.Handled && !args.Handled;
		if (open)
			_gettingFocus?.Invoke(this, args);
		InvokeHandledToo(GettingFocusEvent, args);
		if (!open)
			return;
		if (args.Cancel)
		{
			e.Handled = true;
			return;
		}
		if (args.Redirected && args.NewFocusedElement is UIElement redirect && !ReferenceEquals(redirect, target))
		{
			e.Handled = true;
			redirect.Focus(StateOf(target));
		}
	}

	void OnPreviewLostKeyboardFocus(object sender, WpfInput.KeyboardFocusChangedEventArgs e)
	{
		bool handledToo = HasHandledTooFor(LosingFocusEvent);
		if ((_losingFocus == null && !handledToo) || OwnerOf(e.OldFocus as Wpf.DependencyObject) is not { } loser)
			return;
		var next = OwnerOf(e.NewFocus as Wpf.DependencyObject);
		LosingFocusEventArgs? args;
		if (e.Handled)
		{
			if (!handledToo || !_losingArgs.TryGetValue(e, out args))
				return;
		}
		else
		{
			args = _losingArgs.GetValue(e, key => new LosingFocusEventArgs(
				loser, next, next == null ? FocusState.Unfocused : StateOf(next), PendingDirection,
				FocusInputDeviceKind.Keyboard) { Original = next });
		}
		bool open = !e.Handled && !args.Handled;
		if (open)
			_losingFocus?.Invoke(this, args);
		InvokeHandledToo(LosingFocusEvent, args);
		if (!open)
			return;
		if (args.Cancel)
		{
			e.Handled = true;
			return;
		}
		if (args.Redirected && args.NewFocusedElement is UIElement redirect && !ReferenceEquals(redirect, next))
		{
			e.Handled = true;
			redirect.Focus(FocusState.Keyboard);
		}
	}

	/// <summary>The children of <paramref name="children"/> ordered by TabIndex, ties kept in tree order.</summary>
	static IEnumerable<DependencyObject> ByTabIndex(IEnumerable<DependencyObject> children) =>
		children.Select((child, index) => (child, index))
			.OrderBy(pair => pair.child is UIElement element ? element.TabIndex : int.MaxValue)
			.ThenBy(pair => pair.index)
			.Select(pair => pair.child);
}
