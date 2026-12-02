using System;

namespace Windows.ApplicationModel;

/// <summary>Package identity; an unpackaged app has none, so <see cref="Current"/> throws as in WinUI.</summary>
public sealed class Package
{
	Package()
	{
	}

	public static Package Current =>
		throw new InvalidOperationException("The process has no package identity.");
}
