using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Focus, tab stops and keyboard accelerators. Focus lives in the engine's keyboard focus; <see cref="FocusState"/>
/// is the state the element was asked to take, or Keyboard when it got focus some other way.
/// </summary>
public partial class UIElement
{
	RoutedEventHandler? _gotFocus;
	RoutedEventHandler? _lostFocus;
	FocusState _requestedFocusState;
	List<KeyboardAccelerator>? _accelerators;

	public static DependencyProperty IsTabStopProperty { get; } = DependencyProperty.Register(
		nameof(IsTabStop), typeof(bool), typeof(UIElement), new PropertyMetadata(true));

	public static DependencyProperty TabIndexProperty { get; } = DependencyProperty.Register(
		nameof(TabIndex), typeof(int), typeof(UIElement), new PropertyMetadata(int.MaxValue));

	public bool IsTabStop
	{
		get => (bool)GetValue(IsTabStopProperty);
		set => SetValue(IsTabStopProperty, value);
	}

	public int TabIndex
	{
		get => (int)GetValue(TabIndexProperty);
		set => SetValue(TabIndexProperty, value);
	}

	public FocusState FocusState
	{
		get
		{
			if (!Peer.IsFocused)
				return FocusState.Unfocused;
			return _requestedFocusState != FocusState.Unfocused ? _requestedFocusState : FocusState.Keyboard;
		}
	}

	public IList<KeyboardAccelerator> KeyboardAccelerators => _accelerators ??= new List<KeyboardAccelerator>();

	public event RoutedEventHandler GotFocus
	{
		add { _gotFocus += value; Hook(InputHook.Focus); }
		remove => _gotFocus -= value;
	}

	public event RoutedEventHandler LostFocus
	{
		add { _lostFocus += value; Hook(InputHook.Focus); }
		remove => _lostFocus -= value;
	}

	/// <summary>
	/// Moves keyboard focus here. False when the element cannot take it: not a control, disabled or collapsed.
	/// <paramref name="value"/> becomes <see cref="FocusState"/>; Unfocused is not a state a caller can ask for.
	/// </summary>
	public bool Focus(FocusState value)
	{
		if (value == FocusState.Unfocused || this is not Controls.Control)
			return false;
		if (this is Controls.Control owner && owner.TemplateFocusTarget() is { } target && !ReferenceEquals(target, this))
			return target.Focus(value);
		Hook(InputHook.Focus);
		_requestedFocusState = value;
		if (Peer.Focus())
			return true;
		_requestedFocusState = FocusState.Unfocused;
		return false;
	}

	void ApplyInputToPeer(DependencyProperty dp, object? value)
	{
		ApplyNavigationToPeer(dp, value);
		if (dp == IsTabStopProperty) Peer.IsTabStop = (bool)value!;
		else if (dp == TabIndexProperty) Peer.TabIndex = (int)value!;
	}

	void OnPeerGotFocus(object sender, Wpf.RoutedEventArgs e)
	{
		var args = new RoutedEventArgs { OriginalSource = OriginalOf(e.OriginalSource) };
		ClassGotFocus(args);
		_gotFocus?.Invoke(this, args);
		NotifyFocusStateChanged();
	}

	void OnPeerLostFocus(object sender, Wpf.RoutedEventArgs e)
	{
		if (ReferenceEquals(e.OriginalSource, Peer))
			_requestedFocusState = FocusState.Unfocused;
		var args = new RoutedEventArgs { OriginalSource = OriginalOf(e.OriginalSource) };
		ClassLostFocus(args);
		_lostFocus?.Invoke(this, args);
		NotifyFocusStateChanged();
	}

	/// <summary>Whether keyboard focus can be given to this element by tabbing.</summary>
	internal bool IsFocusCandidate =>
		this is Controls.Control && IsTabStop && Peer.Focusable && Peer.IsEnabled && Visibility == Visibility.Visible;

	/// <summary>The focus candidates at and below <paramref name="scope"/>, in tab order.</summary>
	internal static IEnumerable<UIElement> FocusCandidates(DependencyObject scope)
	{
		if (scope is UIElement element)
		{
			if (element.Visibility != Visibility.Visible)
				yield break;
			if (element.IsFocusCandidate)
				yield return element;
		}
		var children = (scope as UIElement)?.LogicalChildren;
		if (children == null)
			yield break;
		var inner = ByTabIndex(children).SelectMany(FocusCandidates);
		// Once: Tab visits the container as one stop, entering at its first candidate.
		if ((scope as UIElement)?.TabFocusNavigation == KeyboardNavigationMode.Once)
			inner = inner.Take(1);
		foreach (var candidate in inner)
			yield return candidate;
	}

	/// <summary>
	/// Runs the accelerators under <paramref name="root"/> that match a key press: the Invoked handlers first, then
	/// the element's default (a button clicks). True when one ran.
	/// </summary>
	internal static bool ProcessAccelerators(
		DependencyObject root, VirtualKey key, VirtualKeyModifiers modifiers, UIElement? source,
		DependencyObject? skip = null)
	{
		if (key == VirtualKey.None)
			return false;
		// A disabled element, and its subtree, has no accelerators.
		if (root is UIElement { Peer.IsEnabled: false })
			return false;
		if (root is UIElement element && element._accelerators != null)
		{
			foreach (var accelerator in element._accelerators.ToArray())
			{
				if (!accelerator.Matches(key, modifiers) || !InScope(accelerator, source))
					continue;
				var args = new KeyboardAcceleratorInvokedEventArgs(element, accelerator);
				accelerator.RaiseInvoked(args);
				if (!args.Handled)
					element.OnKeyboardAcceleratorInvoked(args);
				if (!args.Handled)
					element.InvokeDefaultAction();
				return true;
			}
		}
		var children = (root as UIElement)?.LogicalChildren;
		if (children == null)
			return false;
		foreach (var child in children)
			if (!ReferenceEquals(child, skip) && ProcessAccelerators(child, key, modifiers, source))
				return true;
		return false;
	}

	static bool InScope(KeyboardAccelerator accelerator, UIElement? source)
	{
		if (accelerator.ScopeOwner is not DependencyObject owner)
			return true;
		for (DependencyObject? node = source; node != null; node = (node as FrameworkElement)?.ParentCore)
			if (ReferenceEquals(node, owner))
				return true;
		return false;
	}

	/// <summary>The default action of a control that is not a plain Button (a toggle, say) when an accelerator
	/// fires.</summary>
	internal virtual void OnAcceleratorDefault()
	{
	}

	/// <summary>What an accelerator does when no handler marks it handled: a button is clicked.</summary>
	void InvokeDefaultAction()
	{
		if (!Peer.IsEnabled)
			return;
		if (Peer is Wpf.Controls.Button button)
			button.ClickFromAccelerator();
		else
			OnAcceleratorDefault();
	}
}
