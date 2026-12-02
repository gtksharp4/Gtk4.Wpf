using System;

namespace Gtk4.WinUI.Foundation.Tests;

public sealed class SurfaceFixture : IDisposable
{
	internal SurfaceContext Context { get; } = new SurfaceContext();

	public void Dispose() => Context.Dispose();
}
