using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;

namespace Microsoft.UI.Composition;

/// <summary>
/// What <c>window.As&lt;ICompositionSupportsSystemBackdrop&gt;()</c> returns. On Windows the native window answers that
/// interface query; the layer's <see cref="Window"/> must not declare the interface (the public surface is a subset of
/// the real one), so the cast helper hands out this adapter. It stores the brush and is never accepted as a target by
/// the layer's controllers, which return false from <c>AddSystemBackdropTarget</c>.
/// </summary>
sealed class WindowBackdropTarget : ICompositionSupportsSystemBackdrop
{
	static readonly ConditionalWeakTable<Window, WindowBackdropTarget> Adapters = new();

#pragma warning disable CA2255 // A library module initialiser: the cast hook must be set before any As<T>() call.
	[ModuleInitializer]
	internal static void Register() => global::WinRT.CastExtensions.Resolve = Resolve;
#pragma warning restore CA2255

	public global::Windows.UI.Composition.CompositionBrush SystemBackdrop { get; set; } = null!;

	static object? Resolve(object value, global::System.Type type) =>
		value is Window window && type == typeof(ICompositionSupportsSystemBackdrop)
			? Adapters.GetValue(window, _ => new WindowBackdropTarget())
			: null;
}
