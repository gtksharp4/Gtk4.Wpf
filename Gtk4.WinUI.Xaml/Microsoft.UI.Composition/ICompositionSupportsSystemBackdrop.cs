namespace Microsoft.UI.Composition;

/// <summary>
/// An object a system backdrop controller can draw its material behind. No type of the layer implements it: GTK has
/// no system backdrop material, so the controllers never accept a target (see
/// <see cref="SystemBackdrops.MicaController"/>). <c>Window</c> and <c>AppWindow</c> do not implement it in the
/// Windows App SDK either.
/// </summary>
public interface ICompositionSupportsSystemBackdrop
{
	global::Windows.UI.Composition.CompositionBrush SystemBackdrop { get; set; }
}
