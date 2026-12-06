using System;

namespace Microsoft.UI;

/// <summary>Identifies an icon of a window (the icon of the window's title bar and taskbar entry).</summary>
public struct IconId : IEquatable<IconId>
{
	public ulong Value;

	public IconId(ulong _Value)
	{
		Value = _Value;
	}

	public bool Equals(IconId other) => Value == other.Value;

	public override bool Equals(object? obj) => obj is IconId other && Equals(other);

	public override int GetHashCode() => Value.GetHashCode();

	public static bool operator ==(IconId left, IconId right) => left.Equals(right);

	public static bool operator !=(IconId left, IconId right) => !left.Equals(right);
}
