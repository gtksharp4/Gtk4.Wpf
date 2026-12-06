using System;

namespace Microsoft.Windows.Foundation;

/// <summary>
/// The 16-byte OLE <c>DECIMAL</c> layout that crosses the Windows Runtime boundary: a 96-bit magnitude
/// (<see cref="Hi32"/> and <see cref="Lo64"/>), a <see cref="Scale"/> of 0 to 28 and a <see cref="Sign"/> that is
/// 0 or 0x80 (negative). <see cref="DecimalExtensions"/> and <see cref="DecimalHelper"/> convert it to and from
/// <see cref="decimal"/>.
/// </summary>
public struct DecimalValue : IEquatable<DecimalValue>
{
	public DecimalValue(ushort _Reserved, byte _Scale, byte _Sign, uint _Hi32, ulong _Lo64)
	{
		Reserved = _Reserved;
		Scale = _Scale;
		Sign = _Sign;
		Hi32 = _Hi32;
		Lo64 = _Lo64;
	}

	public ushort Reserved;

	public byte Scale;

	public byte Sign;

	public uint Hi32;

	public ulong Lo64;

	public bool Equals(DecimalValue other) =>
		Reserved == other.Reserved && Scale == other.Scale && Sign == other.Sign && Hi32 == other.Hi32
		&& Lo64 == other.Lo64;

	public override bool Equals(object? obj) => obj is DecimalValue other && Equals(other);

	public override int GetHashCode() => HashCode(Reserved, Scale, Sign, Hi32, Lo64);

	public static bool operator ==(DecimalValue left, DecimalValue right) => left.Equals(right);

	public static bool operator !=(DecimalValue left, DecimalValue right) => !left.Equals(right);

	static int HashCode(ushort reserved, byte scale, byte sign, uint hi, ulong lo)
	{
		unchecked
		{
			int hash = 17;
			hash = hash * 31 + reserved;
			hash = hash * 31 + scale;
			hash = hash * 31 + sign;
			hash = hash * 31 + (int)hi;
			hash = hash * 31 + lo.GetHashCode();
			return hash;
		}
	}
}
