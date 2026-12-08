using System;
using System.Collections.Generic;
using System.Linq;
using global::Windows.Foundation;
using global::Windows.System;

namespace Microsoft.UI.Xaml.Input;

/// <summary>
/// Access keys: Alt pressed and released on its own, or <see cref="EnterDisplayMode"/>, starts display mode, which
/// raises <see cref="UIElement.AccessKeyDisplayRequested"/> on every element of the window that has an
/// <see cref="UIElement.AccessKey"/> in the current scope. Typing the characters of an access key narrows the set
/// (Requested again with the typed characters, Dismissed on the others) and invokes the element once its access key is
/// complete: <see cref="UIElement.AccessKeyInvoked"/> and then, unless handled, the default action (a button clicks,
/// anything else takes focus). An element with <see cref="UIElement.IsAccessKeyScope"/> enters its own scope instead
/// of leaving display mode. Alt held with an access key does the same without the display step. Escape leaves a scope,
/// then display mode; a mouse press leaves display mode. A window with no access key never enters display mode, so the keys stay with
/// its elements (a MenuBar opens on Alt itself). Setting <see cref="AreKeyTipsEnabled"/> to false turns all of
/// this off. The text elements of a laid-out TextBlock or RichTextBlock that have an access key
/// (<see cref="Documents.TextElement.AccessKey"/>) take part like elements; a typed key clicks a Hyperlink.
/// The layer draws the key tips (see <see cref="KeyTipPresenter"/>) of the UI elements that match the typed characters,
/// in an overlay of the window, and removes them when an element is dismissed or display mode ends. Text elements get
/// no drawn tip (their KeyTip* properties are stored only). Elements in popups, flyouts and menus are not found (only
/// the window content is walked).
/// </summary>
public static class AccessKeyManager
{
	static bool _areKeyTipsEnabled = true;
	static bool _displayMode;
	static bool _altAlone;
	static Window? _window;
	static string _pressed = string.Empty;
	static readonly Stack<AccessKeyTarget> _scopes = new Stack<AccessKeyTarget>();
	static List<AccessKeyTarget> _showing = new List<AccessKeyTarget>();
	static TypedEventHandler<object, object>? _displayModeChanged;

	/// <summary>False turns access keys off; true is the default.</summary>
	public static bool AreKeyTipsEnabled
	{
		get => _areKeyTipsEnabled;
		set
		{
			_areKeyTipsEnabled = value;
			if (!value)
				ExitDisplayMode();
		}
	}

	public static bool IsDisplayModeEnabled => _displayMode;

	public static event TypedEventHandler<object, object> IsDisplayModeEnabledChanged
	{
		add => _displayModeChanged += value;
		remove => _displayModeChanged -= value;
	}

	/// <summary>Starts display mode in the window of <paramref name="XamlRoot"/>.</summary>
	public static void EnterDisplayMode(XamlRoot XamlRoot)
	{
		if (XamlRoot == null)
			throw new ArgumentNullException(nameof(XamlRoot));
		if (!_areKeyTipsEnabled)
			return;
		if (_displayMode && !ReferenceEquals(_window, XamlRoot.Window))
			ExitDisplayMode();
		if (_displayMode)
			return;
		// With no access key in the window there is nothing to show, and the keys stay with the elements (a MenuBar
		// opens on Alt itself).
		if (InScope(XamlRoot.Window, null).Count == 0)
			return;
		_window = XamlRoot.Window;
		_pressed = string.Empty;
		_scopes.Clear();
		_displayMode = true;
		_displayModeChanged?.Invoke(null!, null!);
		Show();
	}

	public static void ExitDisplayMode()
	{
		if (!_displayMode)
			return;
		foreach (var element in _showing)
			element.RaiseAccessKeyDisplayDismissed();
		_showing = new List<AccessKeyTarget>();
		KeyTipPresenter.HideAll();
		_displayMode = false;
		_pressed = string.Empty;
		_scopes.Clear();
		_window = null;
		_displayModeChanged?.Invoke(null!, null!);
	}

	/// <summary>Every element of the window with an access key in <paramref name="scope"/>.</summary>
	static List<AccessKeyTarget> InScope(Window window, AccessKeyTarget? scope)
	{
		var found = new List<(AccessKeyTarget Element, AccessKeyTarget? Scope)>();
		if (window.Content is { } content)
			Collect(content, null, found);
		return found.Where(f => Equals(f.Scope, scope)).Select(f => f.Element).ToList();
	}

	static AccessKeyTarget? CurrentScope() => _scopes.Count == 0 ? null : _scopes.Peek();

	static void Collect(UIElement node, AccessKeyTarget? scope, List<(AccessKeyTarget Element, AccessKeyTarget? Scope)> found)
	{
		if (node.Visibility != Visibility.Visible || !node.Peer.IsEnabled)
			return;
		if (!string.IsNullOrEmpty(node.AccessKey))
			found.Add((AccessKeyTarget.Of(node), AccessKeyTarget.From(node.AccessKeyScopeOwner) ?? scope));
		var inner = node.IsAccessKeyScope ? AccessKeyTarget.Of(node) : scope;
		// The text elements of a text block are not logical children; their access keys count with the block.
		foreach (var root in Documents.TextElement.RootsIn(node))
			CollectText(root, inner, found);
		foreach (var child in node.LogicalChildren.OfType<UIElement>())
			Collect(child, inner, found);
	}

	static void CollectText(Documents.TextElement element, AccessKeyTarget? scope,
		List<(AccessKeyTarget Element, AccessKeyTarget? Scope)> found)
	{
		if (!string.IsNullOrEmpty(element.AccessKey))
			found.Add((AccessKeyTarget.Of(element), AccessKeyTarget.From(element.AccessKeyScopeOwner) ?? scope));
		var inner = element.IsAccessKeyScope ? AccessKeyTarget.Of(element) : scope;
		foreach (var nested in element.NestedTextElements)
			CollectText(nested, inner, found);
	}

	static bool Matches(AccessKeyTarget element, string pressed) =>
		element.AccessKey.StartsWith(pressed, StringComparison.OrdinalIgnoreCase);

	/// <summary>Raises Requested on the elements of the scope that match the typed characters, Dismissed on the rest.</summary>
	static void Show()
	{
		var matching = InScope(_window!, CurrentScope()).Where(e => Matches(e, _pressed)).ToList();
		foreach (var gone in _showing.Except(matching).ToList())
			gone.RaiseAccessKeyDisplayDismissed();
		_showing = matching;
		foreach (var element in matching)
			element.RaiseAccessKeyDisplayRequested(_pressed);
		KeyTipPresenter.Sync(_window!, matching.Select(t => t.Element).OfType<UIElement>().ToList());
	}

	static char? CharOf(VirtualKey key)
	{
		if (key >= VirtualKey.A && key <= VirtualKey.Z)
			return (char)('A' + (key - VirtualKey.A));
		if (key >= VirtualKey.Number0 && key <= VirtualKey.Number9)
			return (char)('0' + (key - VirtualKey.Number0));
		if (key >= VirtualKey.NumberPad0 && key <= VirtualKey.NumberPad9)
			return (char)('0' + (key - VirtualKey.NumberPad0));
		return null;
	}

	/// <summary>Types one character into display mode. True when the key was an access key character.</summary>
	static bool Type(char c)
	{
		var candidate = _pressed + c;
		var matches = InScope(_window!, CurrentScope()).Where(e => Matches(e, candidate)).ToList();
		if (matches.Count == 0)
			return true;
		_pressed = candidate;
		var exact = matches.FirstOrDefault(e => string.Equals(e.AccessKey, _pressed, StringComparison.OrdinalIgnoreCase));
		if (exact != null)
			Invoke(exact);
		else
			Show();
		return true;
	}

	static void Invoke(AccessKeyTarget element)
	{
		var args = new AccessKeyInvokedEventArgs();
		element.RaiseAccessKeyInvoked(args);
		if (!args.Handled)
			element.InvokeAccessKeyDefault();
		if (element.IsAccessKeyScope)
		{
			// Enter the scope of the element: its members are shown, and Escape comes back out.
			foreach (var shown in _showing)
				shown.RaiseAccessKeyDisplayDismissed();
			_showing = new List<AccessKeyTarget>();
			_scopes.Push(element);
			_pressed = string.Empty;
			Show();
		}
		else if (element.ExitDisplayModeOnAccessKeyInvoked)
			ExitDisplayMode();
		else
		{
			_pressed = string.Empty;
			Show();
		}
	}

	/// <summary>PreviewKeyDown of the window: display mode keys and Alt with an access key. True when consumed.</summary>
	internal static bool OnKeyDown(Window window, VirtualKey key, VirtualKeyModifiers modifiers)
	{
		bool isAlt = key is VirtualKey.Menu or VirtualKey.LeftMenu or VirtualKey.RightMenu;
		if (isAlt)
		{
			_altAlone = true;
			return false;
		}
		_altAlone = false;
		if (!_areKeyTipsEnabled)
			return false;
		if (_displayMode && ReferenceEquals(_window, window))
		{
			if (key == VirtualKey.Escape)
			{
				if (_scopes.Count > 0)
				{
					_scopes.Pop();
					_pressed = string.Empty;
					Show();
				}
				else
					ExitDisplayMode();
				return true;
			}
			return CharOf(key) is { } typed && (modifiers & ~VirtualKeyModifiers.Shift) == 0 && Type(typed);
		}
		if ((modifiers & VirtualKeyModifiers.Menu) == 0 || (modifiers & VirtualKeyModifiers.Control) != 0
			|| CharOf(key) is not { } character)
			return false;
		// Alt with an access key: the display step is skipped when the key is not the start of any access key.
		if (!InScope(window, null).Any(e => Matches(e, character.ToString())))
			return false;
		_window = window;
		_pressed = string.Empty;
		_scopes.Clear();
		_displayMode = true;
		_displayModeChanged?.Invoke(null!, null!);
		Show();
		Type(character);
		return true;
	}

	/// <summary>KeyUp of the window: Alt released on its own toggles display mode.</summary>
	internal static void OnKeyUp(Window window, VirtualKey key)
	{
		if (key is not (VirtualKey.Menu or VirtualKey.LeftMenu or VirtualKey.RightMenu) || !_altAlone)
			return;
		_altAlone = false;
		if (!_areKeyTipsEnabled)
			return;
		if (_displayMode)
			ExitDisplayMode();
		else
			EnterDisplayMode(window.XamlRoot);
	}

	/// <summary>The window closed or lost activation: leaves display mode when it is the one in display mode.</summary>
	internal static void OnWindowGone(Window window)
	{
		_altAlone = false;
		if (_displayMode && ReferenceEquals(_window, window))
			ExitDisplayMode();
	}

	internal static void OnPointerDown(Window window)
	{
		_altAlone = false;
		if (_displayMode && ReferenceEquals(_window, window))
			ExitDisplayMode();
	}
}
