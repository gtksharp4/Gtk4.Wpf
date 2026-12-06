using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.UI.Content;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using global::Windows.Foundation;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Hosting;

/// <summary>Where focus enters an island's content, or leaves it.</summary>
enum FocusKind
{
	First,
	Last,
	Left,
	Up,
	Right,
	Down,
}

sealed partial class XamlContentHost
{
	static readonly ConditionalWeakTable<ContentIsland, XamlContentHost> Hosts =
		new ConditionalWeakTable<ContentIsland, XamlContentHost>();

	/// <summary>The host of the content of <paramref name="island"/>, or null when the island has none.</summary>
	public static XamlContentHost? For(ContentIsland island) => Hosts.TryGetValue(island, out var host) ? host : null;

	/// <summary>
	/// Raised when Tab, Shift+Tab or an arrow key was not handled and would leave the content; a handler that took the
	/// request returns true, and the key is then handled so that focus stays until the receiver moves it.
	/// </summary>
	public event Func<FocusKind, Rect, bool>? Departing;

	void RegisterFocus()
	{
		Hosts.Remove(_island);
		Hosts.Add(_island, this);
		_host.KeyDown += OnKeyDown;
	}

	public bool HasFocus => _host.IsKeyboardFocusWithin;

	/// <summary>
	/// Moves focus into the content: the first focusable element for <see cref="FocusKind.First"/>, the last one for
	/// <see cref="FocusKind.Last"/>, and for a direction the nearest one to <paramref name="hint"/> (the first when none).
	/// </summary>
	public FocusNavigationResult MoveFocusInto(FocusKind kind, Rect hint)
	{
		if (_content == null)
			return FocusNavigationResult.NoFocusableElements;
		DependencyObject? target;
		switch (kind)
		{
			case FocusKind.Last:
				target = FocusManager.FindLastFocusableElement(_content);
				break;
			case FocusKind.First:
				target = FocusManager.FindFirstFocusableElement(_content);
				break;
			default:
				target = FocusManager.FindNextElement(ToDirection(kind), new FindNextElementOptions
				{
					SearchRoot = _content,
					HintRect = hint,
				}) ?? FocusManager.FindFirstFocusableElement(_content);
				break;
		}
		if (target == null)
			return FocusNavigationResult.NoFocusableElements;
		return target is UIElement element && element.Focus(FocusState.Programmatic)
			? FocusNavigationResult.Moved : FocusNavigationResult.NotMoved;
	}

	void OnKeyDown(object sender, WpfInput.KeyEventArgs e)
	{
		if (e.Handled || _content == null || Departing == null)
			return;
		var modifiers = WpfInput.Keyboard.Modifiers;
		if ((modifiers & (WpfInput.ModifierKeys.Control | WpfInput.ModifierKeys.Alt)) != 0)
			return;
		var focused = FocusManager.GetFocusedElement() as UIElement;
		var kind = KindToLeave(e.Key, (modifiers & WpfInput.ModifierKeys.Shift) != 0, focused);
		if (kind == null)
			return;
		var hint = HintOf(focused);
		foreach (Func<FocusKind, Rect, bool> handler in Departing.GetInvocationList())
		{
			if (handler(kind.Value, hint))
				e.Handled = true;
		}
	}

	FocusKind? KindToLeave(WpfInput.Key key, bool shift, UIElement? focused)
	{
		var content = _content!;
		if (key == WpfInput.Key.Tab)
		{
			var order = UIElement.TabOrderBelow(content).ToList();
			if (order.Count == 0 || focused == null)
				return shift ? FocusKind.Last : FocusKind.First;
			bool atEdge = ReferenceEquals(order[shift ? 0 : order.Count - 1], focused);
			return atEdge ? (shift ? FocusKind.Last : FocusKind.First) : (FocusKind?)null;
		}
		var direction = key switch
		{
			WpfInput.Key.Left => FocusNavigationDirection.Left,
			WpfInput.Key.Right => FocusNavigationDirection.Right,
			WpfInput.Key.Up => FocusNavigationDirection.Up,
			WpfInput.Key.Down => FocusNavigationDirection.Down,
			_ => FocusNavigationDirection.None,
		};
		if (direction == FocusNavigationDirection.None || focused == null)
			return null;
		var next = FocusManager.FindNextElement(direction, new FindNextElementOptions { SearchRoot = content });
		return next == null ? ToKind(direction) : (FocusKind?)null;
	}

	Rect HintOf(UIElement? focused)
	{
		if (focused == null)
			return default;
		try
		{
			var origin = focused.Peer.TranslatePoint(new global::System.Windows.Point(0, 0), _host);
			return new Rect(origin.X, origin.Y, focused.Peer.ActualWidth, focused.Peer.ActualHeight);
		}
		catch (InvalidOperationException)
		{
			return default;
		}
	}

	static FocusNavigationDirection ToDirection(FocusKind kind) => kind switch
	{
		FocusKind.Left => FocusNavigationDirection.Left,
		FocusKind.Up => FocusNavigationDirection.Up,
		FocusKind.Right => FocusNavigationDirection.Right,
		_ => FocusNavigationDirection.Down,
	};

	static FocusKind ToKind(FocusNavigationDirection direction) => direction switch
	{
		FocusNavigationDirection.Left => FocusKind.Left,
		FocusNavigationDirection.Up => FocusKind.Up,
		FocusNavigationDirection.Right => FocusKind.Right,
		_ => FocusKind.Down,
	};
}
