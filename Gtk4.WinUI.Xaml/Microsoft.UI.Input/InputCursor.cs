using System;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input;

public enum InputSystemCursorShape
{
	Arrow = 0,
	Cross = 1,
	Hand = 3,
	Help = 4,
	IBeam = 5,
	SizeAll = 6,
	SizeNortheastSouthwest = 7,
	SizeNorthSouth = 8,
	SizeNorthwestSoutheast = 9,
	SizeWestEast = 10,
	UniversalNo = 11,
	UpArrow = 12,
	Wait = 13,
	Pin = 14,
	Person = 15,
	AppStarting = 16,
}

/// <summary>A mouse cursor an element can show with <c>UIElement.ProtectedCursor</c>.</summary>
public partial class InputCursor : IDisposable
{
	internal InputCursor()
	{
	}

	/// <summary>The GTK cursor this one stands for.</summary>
	internal virtual WpfInput.Cursor ToWpf() => WpfInput.Cursors.Arrow;

	public virtual void Dispose()
	{
	}
}

/// <summary>One of the standard cursors, drawn by GTK from the user's cursor theme.</summary>
public sealed class InputSystemCursor : InputCursor
{
	InputSystemCursor(InputSystemCursorShape shape)
	{
		CursorShape = shape;
	}

	public InputSystemCursorShape CursorShape { get; }

	public static InputSystemCursor Create(InputSystemCursorShape type)
	{
		if (!Enum.IsDefined(typeof(InputSystemCursorShape), type))
			throw new ArgumentException("The cursor shape is not defined.", nameof(type));
		return new InputSystemCursor(type);
	}

	/// <summary>Pin and Person have no GTK counterpart and show the hand.</summary>
	internal override WpfInput.Cursor ToWpf() => CursorShape switch
	{
		InputSystemCursorShape.Arrow => WpfInput.Cursors.Arrow,
		InputSystemCursorShape.Cross => WpfInput.Cursors.Cross,
		InputSystemCursorShape.Hand => WpfInput.Cursors.Hand,
		InputSystemCursorShape.Help => WpfInput.Cursors.Help,
		InputSystemCursorShape.IBeam => WpfInput.Cursors.IBeam,
		InputSystemCursorShape.SizeAll => WpfInput.Cursors.SizeAll,
		InputSystemCursorShape.SizeNortheastSouthwest => WpfInput.Cursors.SizeNESW,
		InputSystemCursorShape.SizeNorthSouth => WpfInput.Cursors.SizeNS,
		InputSystemCursorShape.SizeNorthwestSoutheast => WpfInput.Cursors.SizeNWSE,
		InputSystemCursorShape.SizeWestEast => WpfInput.Cursors.SizeWE,
		InputSystemCursorShape.UniversalNo => WpfInput.Cursors.No,
		InputSystemCursorShape.UpArrow => WpfInput.Cursors.UpArrow,
		InputSystemCursorShape.Wait => WpfInput.Cursors.Wait,
		InputSystemCursorShape.AppStarting => WpfInput.Cursors.AppStarting,
		_ => WpfInput.Cursors.Hand,
	};
}
