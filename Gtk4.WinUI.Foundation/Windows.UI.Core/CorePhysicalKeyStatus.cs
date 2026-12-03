namespace Windows.UI.Core;

public struct CorePhysicalKeyStatus
{
	public uint RepeatCount;

	public uint ScanCode;

	public bool IsExtendedKey;

	public bool IsMenuKeyDown;

	public bool WasKeyDown;

	public bool IsKeyReleased;

	public CorePhysicalKeyStatus(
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
}
