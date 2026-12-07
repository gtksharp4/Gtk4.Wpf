using System;

namespace Windows.UI.Core;

public enum CoreCursorType
{
	Arrow = 0,
	Cross = 1,
	Custom = 2,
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
}

/// <summary>A cursor named by a standard type, or by the id of a resource of the app for <see cref="CoreCursorType.Custom"/>.</summary>
public sealed class CoreCursor
{
	public CoreCursor(CoreCursorType type, uint id)
	{
		Type = type;
		Id = id;
	}

	public uint Id { get; }

	public CoreCursorType Type { get; }
}
