namespace Microsoft.UI.Composition;

/// <summary>
/// An object a system backdrop controller can draw its material behind. GTK has no system backdrop material, so the
/// controllers never accept a target (see <see cref="SystemBackdrops.MicaController"/>). <c>Window</c> and
/// <c>AppWindow</c> do not declare it in the Windows App SDK metadata, but on Windows the native window answers the
/// <c>As&lt;ICompositionSupportsSystemBackdrop&gt;()</c> query at run time; the layer's cast helper returns an adapter
/// for a <c>Window</c> so that call works and the controller then declines the target.
/// </summary>
public interface ICompositionSupportsSystemBackdrop
{
	global::Windows.UI.Composition.CompositionBrush SystemBackdrop { get; set; }
}
