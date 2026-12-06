namespace Microsoft.Windows.ApplicationModel.DynamicDependency;

/// <summary>A four-part package version that also travels as one 64-bit value (major in the high 16 bits).</summary>
public struct PackageVersion
{
	public PackageVersion(ushort major)
		: this(major, 0, 0, 0)
	{
	}

	public PackageVersion(ushort major, ushort minor)
		: this(major, minor, 0, 0)
	{
	}

	public PackageVersion(ushort major, ushort minor, ushort build)
		: this(major, minor, build, 0)
	{
	}

	public PackageVersion(ushort major, ushort minor, ushort build, ushort revision)
	{
		Revision = revision;
		Build = build;
		Minor = minor;
		Major = major;
	}

	public PackageVersion(ulong version)
	{
		Revision = (ushort)version;
		Build = (ushort)(version >> 16);
		Minor = (ushort)(version >> 32);
		Major = (ushort)(version >> 48);
	}

	public ushort Revision;

	public ushort Build;

	public ushort Minor;

	public ushort Major;

	public ulong ToVersion() =>
		((ulong)Major << 48) | ((ulong)Minor << 32) | ((ulong)Build << 16) | Revision;

	public override string ToString() => Major + "." + Minor + "." + Build + "." + Revision;
}
