using System;

namespace Windows.ApplicationModel.DataTransfer.DragDrop;

/// <summary>The keys and buttons held while a drag is over a target.</summary>
[Flags]
public enum DragDropModifiers : uint
{
	None = 0,
	Shift = 1,
	Control = 2,
	Alt = 4,
	LeftButton = 8,
	MiddleButton = 16,
	RightButton = 32,
}
