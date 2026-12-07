using Windows.Foundation;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input;

/// <summary>The properties of a pointer at one point in time.</summary>
public sealed partial class PointerPointProperties
{
	readonly PointerUpdateKind _kind;
	readonly int _wheelDelta;
	readonly bool _left;
	readonly bool _right;
	readonly bool _middle;
	readonly bool _x1;
	readonly bool _x2;

	internal PointerPointProperties(WpfInput.MouseEventArgs source, PointerUpdateKind kind, int wheelDelta)
	{
		_kind = kind;
		_wheelDelta = wheelDelta;
		_left = source.LeftButton == WpfInput.MouseButtonState.Pressed;
		_right = source.RightButton == WpfInput.MouseButtonState.Pressed;
		_middle = source.MiddleButton == WpfInput.MouseButtonState.Pressed;
		_x1 = source.XButton1 == WpfInput.MouseButtonState.Pressed;
		_x2 = source.XButton2 == WpfInput.MouseButtonState.Pressed;
	}

	internal PointerPointProperties(bool left, bool right, bool middle, bool x1, bool x2)
	{
		_kind = PointerUpdateKind.Other;
		_left = left;
		_right = right;
		_middle = middle;
		_x1 = x1;
		_x2 = x2;
	}

	public Rect ContactRect => default;

	public bool IsBarrelButtonPressed => false;

	public bool IsCanceled => false;

	public bool IsEraser => false;

	public bool IsHorizontalMouseWheel => false;

	public bool IsInRange => true;

	public bool IsInverted => false;

	public bool IsLeftButtonPressed => _left;

	public bool IsMiddleButtonPressed => _middle;

	public bool IsPrimary => true;

	public bool IsRightButtonPressed => _right;

	public bool IsXButton1Pressed => _x1;

	public bool IsXButton2Pressed => _x2;

	public int MouseWheelDelta => _wheelDelta;

	public float Orientation => 0f;

	public PointerUpdateKind PointerUpdateKind => _kind;

	public float Pressure => _left || _right || _middle ? 0.5f : 0f;

	public bool TouchConfidence => false;

	public float Twist => 0f;

	public float XTilt => 0f;

	public float YTilt => 0f;
}

/// <summary>A pointer sample: the mouse, since GTK input reaches the layer as mouse events.</summary>
public sealed partial class PointerPoint
{
	internal PointerPoint(Point position, PointerPointProperties properties, bool inContact, uint frameId)
	{
		Position = position;
		Properties = properties;
		IsInContact = inContact;
		FrameId = frameId;
		Timestamp = (ulong)global::System.Environment.TickCount64 * 1000UL;
	}

	public uint FrameId { get; }

	public bool IsInContact { get; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public uint PointerId => 1;

	public Point Position { get; }

	public PointerPointProperties Properties { get; }

	public ulong Timestamp { get; }
}
