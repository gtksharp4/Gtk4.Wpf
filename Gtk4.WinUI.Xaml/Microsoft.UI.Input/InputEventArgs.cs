using System;
using System.Collections.Generic;
using global::Windows.Foundation;
using global::Windows.System;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input;

/// <summary>A key press or release seen by <see cref="InputKeyboardSource"/>.</summary>
public sealed class KeyEventArgs
{
	internal KeyEventArgs(VirtualKey key, PhysicalKeyStatus status, ulong timestamp)
	{
		VirtualKey = key;
		KeyStatus = status;
		Timestamp = timestamp;
	}

	public bool Handled { get; set; }

	public PhysicalKeyStatus KeyStatus { get; }

	public ulong Timestamp { get; }

	public VirtualKey VirtualKey { get; }
}

/// <summary>A character typed, seen by <see cref="InputKeyboardSource"/>.</summary>
public sealed class CharacterReceivedEventArgs
{
	internal CharacterReceivedEventArgs(uint keyCode, PhysicalKeyStatus status)
	{
		KeyCode = keyCode;
		KeyStatus = status;
	}

	public bool Handled { get; set; }

	public uint KeyCode { get; }

	public PhysicalKeyStatus KeyStatus { get; }
}

/// <summary>The context menu key (Apps, or Shift+F10) was pressed.</summary>
public sealed class ContextMenuKeyEventArgs
{
	internal ContextMenuKeyEventArgs()
	{
	}

	public bool Handled { get; set; }
}

/// <summary>Maps points between coordinate spaces; <see cref="PointerEventArgs.GetIntermediateTransformedPoints"/> applies one.</summary>
public interface IPointerPointTransform
{
	IPointerPointTransform Inverse { get; }

	bool TryTransform(Point inPoint, out Point outPoint);

	bool TryTransformBounds(Rect inRect, out Rect outRect);
}

/// <summary>A pointer event of an <see cref="InputPointerSource"/>.</summary>
public sealed class PointerEventArgs
{
	readonly PointerPoint _point;

	internal PointerEventArgs(PointerPoint point, VirtualKeyModifiers modifiers)
	{
		_point = point;
		KeyModifiers = modifiers;
	}

	public PointerPoint CurrentPoint => _point;

	public bool Handled { get; set; }

	public VirtualKeyModifiers KeyModifiers { get; }

	/// <summary>The engine delivers one sample per event, so the list holds the current point.</summary>
	public IList<PointerPoint> GetIntermediatePoints() => new List<PointerPoint> { _point };

	/// <summary>The current point with its position run through <paramref name="transform"/>; the point is left as is when the transform fails.</summary>
	public IList<PointerPoint> GetIntermediateTransformedPoints(IPointerPointTransform transform)
	{
		if (transform == null)
			throw new ArgumentNullException(nameof(transform));
		var point = transform.TryTransform(_point.Position, out var moved)
			? new PointerPoint(moved, _point.Properties, _point.IsInContact, _point.FrameId)
			: _point;
		return new List<PointerPoint> { point };
	}
}

/// <summary>Focus entered or left an island.</summary>
public sealed class FocusChangedEventArgs
{
	internal FocusChangedEventArgs()
	{
	}

	public bool Handled { get; set; }
}

/// <summary>A request to move focus into an island, from a given direction or to its first or last element.</summary>
public sealed class FocusNavigationRequest
{
	FocusNavigationRequest(FocusNavigationReason reason, Rect? hintRect, Guid correlationId)
	{
		Reason = reason;
		HintRect = hintRect;
		CorrelationId = correlationId;
	}

	public Guid CorrelationId { get; }

	public Rect? HintRect { get; }

	public FocusNavigationReason Reason { get; }

	public static FocusNavigationRequest Create(FocusNavigationReason reason) =>
		new FocusNavigationRequest(reason, null, Guid.NewGuid());

	public static FocusNavigationRequest Create(FocusNavigationReason reason, Rect hintRect) =>
		new FocusNavigationRequest(reason, hintRect, Guid.NewGuid());

	public static FocusNavigationRequest Create(FocusNavigationReason reason, Rect hintRect, Guid correlationId) =>
		new FocusNavigationRequest(reason, hintRect, correlationId);
}

public sealed class FocusNavigationRequestEventArgs
{
	internal FocusNavigationRequestEventArgs(FocusNavigationRequest request)
	{
		Request = request;
	}

	public FocusNavigationRequest Request { get; }

	FocusNavigationResult _result;

	public FocusNavigationResult Result
	{
		get => _result;
		set
		{
			_result = value;
			ResultAssigned = true;
		}
	}

	internal bool ResultAssigned { get; private set; }
}
