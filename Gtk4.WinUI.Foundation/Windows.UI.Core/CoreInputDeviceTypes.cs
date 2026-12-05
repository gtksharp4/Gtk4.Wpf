using System;

namespace Windows.UI.Core;

[Flags]
public enum CoreInputDeviceTypes : uint
{
	None = 0,
	Touch = 1,
	Pen = 2,
	Mouse = 4,
}

[Flags]
public enum CoreVirtualKeyStates : uint
{
	None = 0,
	Down = 1,
	Locked = 2,
}
