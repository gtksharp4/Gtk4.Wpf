namespace Microsoft.UI.Input;

public enum PointerDeviceType
{
	Touch = 0,
	Pen = 1,
	Mouse = 2,
	Touchpad = 3,
}

public enum PointerUpdateKind
{
	Other = 0,
	LeftButtonPressed = 1,
	LeftButtonReleased = 2,
	RightButtonPressed = 3,
	RightButtonReleased = 4,
	MiddleButtonPressed = 5,
	MiddleButtonReleased = 6,
	XButton1Pressed = 7,
	XButton1Released = 8,
	XButton2Pressed = 9,
	XButton2Released = 10,
}

public enum HoldingState
{
	Started = 0,
	Completed = 1,
	Canceled = 2,
}
