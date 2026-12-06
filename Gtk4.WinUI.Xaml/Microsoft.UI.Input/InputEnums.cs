using System;

namespace Microsoft.UI.Input;

/// <summary>The state of a key as <c>InputKeyboardSource</c> reports it; the layer reports Down and None only.</summary>
[Flags]
public enum VirtualKeyStates
{
	None = 0,
	Down = 1,
	Locked = 2,
}

[Flags]
public enum InputPointerSourceDeviceKinds
{
	None = 0,
	Touch = 1,
	Pen = 2,
	Mouse = 4,
}

public enum FocusNavigationReason
{
	Programmatic = 0,
	Restore = 1,
	First = 2,
	Last = 3,
	Left = 4,
	Up = 5,
	Right = 6,
	Down = 7,
}

public enum FocusNavigationResult
{
	NotMoved = 0,
	Moved = 1,
	NoFocusableElements = 2,
}

/// <summary>The hardware state of a key press.</summary>
public struct PhysicalKeyStatus : IEquatable<PhysicalKeyStatus>
{
	public uint RepeatCount;

	public uint ScanCode;

	public bool IsExtendedKey;

	public bool IsMenuKeyDown;

	public bool WasKeyDown;

	public bool IsKeyReleased;

	public PhysicalKeyStatus(
		uint _RepeatCount, uint _ScanCode, bool _IsExtendedKey, bool _IsMenuKeyDown, bool _WasKeyDown,
		bool _IsKeyReleased)
	{
		RepeatCount = _RepeatCount;
		ScanCode = _ScanCode;
		IsExtendedKey = _IsExtendedKey;
		IsMenuKeyDown = _IsMenuKeyDown;
		WasKeyDown = _WasKeyDown;
		IsKeyReleased = _IsKeyReleased;
	}

	public bool Equals(PhysicalKeyStatus other) =>
		RepeatCount == other.RepeatCount && ScanCode == other.ScanCode && IsExtendedKey == other.IsExtendedKey
		&& IsMenuKeyDown == other.IsMenuKeyDown && WasKeyDown == other.WasKeyDown && IsKeyReleased == other.IsKeyReleased;

	public override bool Equals(object? obj) => obj is PhysicalKeyStatus other && Equals(other);

	public override int GetHashCode() => HashCode.Combine(
		RepeatCount, ScanCode, IsExtendedKey, IsMenuKeyDown, WasKeyDown, IsKeyReleased);

	public static bool operator ==(PhysicalKeyStatus left, PhysicalKeyStatus right) => left.Equals(right);

	public static bool operator !=(PhysicalKeyStatus left, PhysicalKeyStatus right) => !left.Equals(right);
}
