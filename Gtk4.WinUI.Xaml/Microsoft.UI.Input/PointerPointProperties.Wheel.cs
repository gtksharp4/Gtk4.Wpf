namespace Microsoft.UI.Input;

public sealed partial class PointerPointProperties
{
	/// <summary>A mouse sample with a wheel delta (a notch is 120), for the wheel input of a recognizer.</summary>
	internal PointerPointProperties(int wheelDelta)
		: this(false, false, false, false, false)
	{
		_wheelDelta = wheelDelta;
	}
}
