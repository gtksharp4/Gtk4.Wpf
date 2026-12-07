using System;

namespace Gtk4.Uwp.Conformance.Tests;

public sealed class SurfaceFixture : IDisposable
{
	internal Reference Context { get; } = new Reference();

	public void Dispose() => Context.Dispose();
}
