using System;
using System.Collections.Generic;
using System.Linq;

namespace Windows.Devices.Input;

/// <summary>The kind of an input device, as GDK names its source.</summary>
enum InputDeviceKind
{
	Mouse,
	Touchpad,
	Keyboard,
	Touchscreen,
	Other,
}

/// <summary>An input device of the default seat.</summary>
readonly struct InputDevice
{
	public InputDevice(InputDeviceKind kind, uint touches)
	{
		Kind = kind;
		Touches = touches;
	}

	public InputDeviceKind Kind { get; }

	public uint Touches { get; }
}

/// <summary>Lists the input devices of the seat; replaceable, so that tests describe a machine.</summary>
interface IInputDeviceSource
{
	IReadOnlyList<InputDevice> Devices();
}

sealed class GdkInputDeviceSource : IInputDeviceSource
{
	public IReadOnlyList<InputDevice> Devices()
	{
		var result = new List<InputDevice>();
		try
		{
			var seat = Gdk.Display.Default?.DefaultSeat;
			if (seat == null)
				return result;
			foreach (var item in seat.GetDevices(Gdk.SeatCapabilities.All))
			{
				if (item is not Gdk.Device device)
					continue;
				InputDeviceKind kind;
				switch (device.Source)
				{
					case Gdk.InputSource.Mouse:
					case Gdk.InputSource.Trackpoint:
						kind = InputDeviceKind.Mouse;
						break;
					case Gdk.InputSource.Touchpad:
						kind = InputDeviceKind.Touchpad;
						break;
					case Gdk.InputSource.Keyboard:
						kind = InputDeviceKind.Keyboard;
						break;
					case Gdk.InputSource.Touchscreen:
						kind = InputDeviceKind.Touchscreen;
						break;
					default:
						kind = InputDeviceKind.Other;
						break;
				}
				result.Add(new InputDevice(kind, device.NumTouches));
			}
		}
		catch (Exception)
		{
			// No GTK runtime or display: no devices.
		}
		return result;
	}
}

/// <summary>The devices behind the capability classes.</summary>
static class InputDevices
{
	public static IInputDeviceSource Source { get; set; } = new GdkInputDeviceSource();

	public static IReadOnlyList<InputDevice> All => Source.Devices();
}

/// <summary>Whether a keyboard is present: any keyboard device on the default GDK seat.</summary>
public sealed class KeyboardCapabilities
{
	public KeyboardCapabilities()
	{
	}

	public int KeyboardPresent => InputDevices.All.Any(d => d.Kind == InputDeviceKind.Keyboard) ? 1 : 0;
}

/// <summary>
/// The pointing devices of the default GDK seat. A mouse, trackpoint or touchpad counts as a mouse, as Windows
/// counts a laptop's touchpad. GDK does not report the button count, the wheels or a swapped-buttons setting, so
/// with a mouse present they are the conventional values (3 buttons, a vertical wheel, no horizontal wheel,
/// buttons not swapped) and without one they are 0.
/// </summary>
public sealed class MouseCapabilities
{
	public MouseCapabilities()
	{
	}

	public int HorizontalWheelPresent => 0;

	public int MousePresent => Present ? 1 : 0;

	public uint NumberOfButtons => Present ? 3u : 0u;

	public int SwapButtons => 0;

	public int VerticalWheelPresent => Present ? 1 : 0;

	static bool Present =>
		InputDevices.All.Any(d => d.Kind == InputDeviceKind.Mouse || d.Kind == InputDeviceKind.Touchpad);
}

/// <summary>The touch screens of the default GDK seat; <see cref="Contacts"/> is the most touches one of them reports.</summary>
public sealed class TouchCapabilities
{
	public TouchCapabilities()
	{
	}

	public uint Contacts => InputDevices.All
		.Where(d => d.Kind == InputDeviceKind.Touchscreen).Select(d => d.Touches).DefaultIfEmpty(0u).Max();

	public int TouchPresent => InputDevices.All.Any(d => d.Kind == InputDeviceKind.Touchscreen) ? 1 : 0;
}
