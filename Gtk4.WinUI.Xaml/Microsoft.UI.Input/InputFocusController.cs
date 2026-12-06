using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.UI.Content;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using global::Windows.Foundation;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input;

/// <summary>
/// The keyboard focus of an island. <see cref="HasFocus"/> is whether focus is inside the window that hosts the
/// island, and GotFocus and LostFocus follow it. <see cref="DepartFocus"/> hands a request to the island that contains
/// this one, which raises <see cref="NavigateFocusRequested"/> and, when no handler set a result, moves focus into its
/// own content: to the first or last focusable element, or the nearest one in the direction of the request from its
/// hint rectangle. An island with no parent has nothing to depart to and the result is NotMoved.
/// <see cref="ShouldShowKeyboardCues"/> is true while the focused element took focus from the keyboard.
/// </summary>
public sealed class InputFocusController : InputObject
{
	static readonly ConditionalWeakTable<ContentIsland, InputFocusController> _controllers =
		new ConditionalWeakTable<ContentIsland, InputFocusController>();

	readonly ContentIsland _island;
	WeakReference<UIElement>? _lastFocused;
	TypedEventHandler<InputFocusController, FocusChangedEventArgs>? _gotFocus;
	TypedEventHandler<InputFocusController, FocusChangedEventArgs>? _lostFocus;
	TypedEventHandler<InputFocusController, FocusNavigationRequestEventArgs>? _navigate;

	InputFocusController(ContentIsland island)
	{
		_island = island;
		if (island.RootWindow is { } window)
		{
			window.Peer.AddHandler(WpfInput.Keyboard.GotKeyboardFocusEvent,
				new WpfInput.KeyboardFocusChangedEventHandler((s, e) =>
					_lastFocused = UIElement.OwnerOf(e.NewFocus as Wpf.DependencyObject) is { } owner
						? new WeakReference<UIElement>(owner) : null), true);
			window.Peer.IsKeyboardFocusWithinChanged += (s, e) =>
			{
				var args = new FocusChangedEventArgs();
				if (e.NewValue is true)
					_gotFocus?.Invoke(this, args);
				else
					_lostFocus?.Invoke(this, args);
			};
		}
	}

	public static InputFocusController GetForIsland(ContentIsland island)
	{
		if (island == null)
			throw new ArgumentNullException(nameof(island));
		return _controllers.GetValue(island, key => new InputFocusController(key));
	}

	public bool HasFocus => _island.RootWindow?.Peer.IsKeyboardFocusWithin == true;

	public bool ShouldShowKeyboardCues =>
		HasFocus && FocusManager.GetFocusedElement() is UIElement { FocusState: FocusState.Keyboard };

	public event TypedEventHandler<InputFocusController, FocusChangedEventArgs> GotFocus
	{
		add => _gotFocus += value;
		remove => _gotFocus -= value;
	}

	public event TypedEventHandler<InputFocusController, FocusChangedEventArgs> LostFocus
	{
		add => _lostFocus += value;
		remove => _lostFocus -= value;
	}

	/// <summary>Raised when another island asks this one to take focus; see <see cref="DepartFocus"/>.</summary>
	public event TypedEventHandler<InputFocusController, FocusNavigationRequestEventArgs> NavigateFocusRequested
	{
		add => _navigate += value;
		remove => _navigate -= value;
	}

	/// <summary>
	/// True at once when the island has focus. Otherwise focus returns to the element that last had it in the window,
	/// when it is still a focus candidate, and else goes to the first focusable element.
	/// </summary>
	public bool TrySetFocus()
	{
		if (HasFocus)
			return true;
		if (_lastFocused != null && _lastFocused.TryGetTarget(out var last) && last.IsFocusCandidate
			&& _island.RootWindow?.Content is { } content && IsWithin(last, content)
			&& last.Focus(FocusState.Programmatic))
			return true;
		return Navigate(FocusNavigationRequest.Create(FocusNavigationReason.Programmatic))
			== FocusNavigationResult.Moved || HasFocus;
	}

	static bool IsWithin(UIElement element, DependencyObject root)
	{
		for (DependencyObject? node = element; node != null; node = (node as FrameworkElement)?.ParentCore)
			if (ReferenceEquals(node, root))
				return true;
		return false;
	}

	public FocusNavigationResult DepartFocus(FocusNavigationRequest request)
	{
		if (request == null)
			throw new ArgumentNullException(nameof(request));
		var parent = _island.Link?.Parent;
		return parent == null ? FocusNavigationResult.NotMoved : GetForIsland(parent).Receive(request);
	}

	FocusNavigationResult Receive(FocusNavigationRequest request)
	{
		var args = new FocusNavigationRequestEventArgs(request);
		if (_navigate != null)
		{
			_navigate(this, args);
			if (args.ResultAssigned)
				return args.Result;
		}
		return Navigate(request);
	}

	/// <summary>The default handling of a request: move focus inside the window content.</summary>
	FocusNavigationResult Navigate(FocusNavigationRequest request)
	{
		if (_island.RootWindow?.Content is not { } content)
			return FocusNavigationResult.NoFocusableElements;
		DependencyObject? target;
		switch (request.Reason)
		{
			case FocusNavigationReason.Last:
				target = FocusManager.FindLastFocusableElement(content);
				break;
			case FocusNavigationReason.Left:
			case FocusNavigationReason.Up:
			case FocusNavigationReason.Right:
			case FocusNavigationReason.Down:
				target = FocusManager.FindNextElement(DirectionOf(request.Reason), new FindNextElementOptions
				{
					SearchRoot = content, HintRect = request.HintRect ?? default,
				}) ?? FocusManager.FindFirstFocusableElement(content);
				break;
			default:
				target = FocusManager.FindFirstFocusableElement(content);
				break;
		}
		if (target == null)
			return FocusNavigationResult.NoFocusableElements;
		return target is UIElement element && element.Focus(FocusState.Programmatic)
			? FocusNavigationResult.Moved : FocusNavigationResult.NotMoved;
	}

	static FocusNavigationDirection DirectionOf(FocusNavigationReason reason) => reason switch
	{
		FocusNavigationReason.Left => FocusNavigationDirection.Left,
		FocusNavigationReason.Up => FocusNavigationDirection.Up,
		FocusNavigationReason.Right => FocusNavigationDirection.Right,
		_ => FocusNavigationDirection.Down,
	};
}
