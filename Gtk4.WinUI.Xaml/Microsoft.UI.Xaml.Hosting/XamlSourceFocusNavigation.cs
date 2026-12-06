using System;
using global::Windows.Foundation;

namespace Microsoft.UI.Xaml.Hosting;

/// <summary>Why focus moves into or out of a XAML source; the numeric values are the ones of the real enum.</summary>
public enum XamlSourceFocusNavigationReason
{
	Programmatic = 0,
	Restore = 1,
	First = 3,
	Last = 4,
	Left = 7,
	Up = 8,
	Right = 9,
	Down = 10,
}

/// <summary>A request to move focus into (or, from <c>TakeFocusRequested</c>, out of) a XAML source.</summary>
public sealed class XamlSourceFocusNavigationRequest
{
	public XamlSourceFocusNavigationRequest(XamlSourceFocusNavigationReason reason)
		: this(reason, default, Guid.Empty)
	{
	}

	public XamlSourceFocusNavigationRequest(XamlSourceFocusNavigationReason reason, Rect hintRect)
		: this(reason, hintRect, Guid.Empty)
	{
	}

	public XamlSourceFocusNavigationRequest(XamlSourceFocusNavigationReason reason, Rect hintRect, Guid correlationId)
	{
		Reason = reason;
		HintRect = hintRect;
		CorrelationId = correlationId;
	}

	public Guid CorrelationId { get; }

	/// <summary>Where focus comes from, for the directional reasons, in the coordinates of the source.</summary>
	public Rect HintRect { get; }

	public XamlSourceFocusNavigationReason Reason { get; }
}

/// <summary>What <c>DesktopWindowXamlSource.NavigateFocus</c> did.</summary>
public sealed class XamlSourceFocusNavigationResult
{
	public XamlSourceFocusNavigationResult(bool focusMoved)
	{
		WasFocusMoved = focusMoved;
	}

	public bool WasFocusMoved { get; }
}

public sealed class DesktopWindowXamlSourceGotFocusEventArgs
{
	internal DesktopWindowXamlSourceGotFocusEventArgs(XamlSourceFocusNavigationRequest request)
	{
		Request = request;
	}

	public XamlSourceFocusNavigationRequest Request { get; }
}

public sealed class DesktopWindowXamlSourceTakeFocusRequestedEventArgs
{
	internal DesktopWindowXamlSourceTakeFocusRequestedEventArgs(XamlSourceFocusNavigationRequest request)
	{
		Request = request;
	}

	public XamlSourceFocusNavigationRequest Request { get; }
}
