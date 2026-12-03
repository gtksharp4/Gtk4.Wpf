using System.Linq;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Input;

public static partial class FocusManager
{
	/// <summary>
	/// The element an arrow key would move to: the XYFocus* element of the focused element when it names a usable
	/// one, else the nearest candidate in that direction by widget bounds (the engine's directional search).
	/// </summary>
	static UIElement? FindDirectional(UIElement current, FocusNavigationDirection direction)
	{
		var explicitTarget = direction switch
		{
			FocusNavigationDirection.Up => current.XYFocusUp,
			FocusNavigationDirection.Down => current.XYFocusDown,
			FocusNavigationDirection.Left => current.XYFocusLeft,
			_ => current.XYFocusRight,
		};
		if (explicitTarget is UIElement { IsFocusCandidate: true } named)
			return named;
		var wpfDirection = direction switch
		{
			FocusNavigationDirection.Up => WpfInput.FocusNavigationDirection.Up,
			FocusNavigationDirection.Down => WpfInput.FocusNavigationDirection.Down,
			FocusNavigationDirection.Left => WpfInput.FocusNavigationDirection.Left,
			_ => WpfInput.FocusNavigationDirection.Right,
		};
		var found = current.Peer.PredictFocus(wpfDirection);
		for (var node = found; node != null; node = Wpf.LogicalTreeHelper.GetParent(node))
			if (UIElement.OwnerOf(node) is { } owner && !ReferenceEquals(owner, current))
				return owner.IsFocusCandidate ? owner : null;
		return null;
	}
}
