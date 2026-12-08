using System;
using global::Windows.Foundation;

namespace Microsoft.UI.Input;

public sealed partial class GestureRecognizer
{
	const double WheelNotch = 120;

	/// <summary>
	/// Turns one mouse wheel step into a manipulation that starts, updates and completes at once, from the
	/// <see cref="MouseWheelParameters"/> of the recognizer and the manipulation flags of <see cref="GestureSettings"/>.
	/// Per notch (<c>MouseWheelDelta</c> / 120, a positive delta is a wheel turned away from the user): the wheel alone
	/// translates vertically by <c>PageTranslation.Y</c> (needs <see cref="GestureSettings.ManipulationTranslateY"/> or its
	/// rails flag); with Shift it translates horizontally by <c>CharTranslation.X</c> (needs the X flag); with Control it
	/// scales by <c>DeltaScale</c> per notch (needs <see cref="GestureSettings.ManipulationScale"/>; a value of 0 leaves
	/// the scale alone); with Control and Shift it rotates by <c>DeltaRotationAngle</c> degrees per notch (needs
	/// <see cref="GestureSettings.ManipulationRotate"/>). This mapping is the layer's reading of the documented
	/// parameters: the real per-notch rules are not in the metadata. Nothing is raised when the flag is off, the
	/// parameter is zero or the wheel did not move. An active pointer manipulation is completed first.
	/// </summary>
	public void ProcessMouseWheelEvent(PointerPoint value, bool isShiftKeyDown, bool isControlKeyDown)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		double notches = value.Properties.MouseWheelDelta / WheelNotch;
		if (notches == 0)
			return;
		var settings = GestureSettings;
		var parameters = MouseWheelParameters;
		var translation = default(Point);
		float scale = 1, rotation = 0;
		bool applies = false;
		if (isControlKeyDown && isShiftKeyDown)
		{
			if ((settings & GestureSettings.ManipulationRotate) != 0 && parameters.DeltaRotationAngle != 0)
			{
				rotation = (float)(parameters.DeltaRotationAngle * notches);
				applies = true;
			}
		}
		else if (isControlKeyDown)
		{
			if ((settings & GestureSettings.ManipulationScale) != 0 && parameters.DeltaScale != 0)
			{
				scale = (float)Math.Pow(parameters.DeltaScale, notches);
				applies = true;
			}
		}
		else if (isShiftKeyDown)
		{
			const GestureSettings x = GestureSettings.ManipulationTranslateX | GestureSettings.ManipulationTranslateRailsX;
			if ((settings & x) != 0 && parameters.CharTranslation.X != 0)
			{
				translation = new Point(parameters.CharTranslation.X * notches, 0);
				applies = true;
			}
		}
		else
		{
			const GestureSettings y = GestureSettings.ManipulationTranslateY | GestureSettings.ManipulationTranslateRailsY;
			if ((settings & y) != 0 && parameters.PageTranslation.Y != 0)
			{
				translation = new Point(0, parameters.PageTranslation.Y * notches);
				applies = true;
			}
		}
		if (!applies)
			return;
		_engine.Complete();
		var delta = new ManipulationDelta(translation, scale, rotation, 0);
		_started?.Invoke(this, new ManipulationStartedEventArgs(value.Position, default));
		_updated?.Invoke(this, new ManipulationUpdatedEventArgs(value.Position, delta, delta, default));
		_completed?.Invoke(this, new ManipulationCompletedEventArgs(value.Position, delta, default));
	}
}
