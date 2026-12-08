using System;
using global::Windows.Foundation;

namespace Microsoft.UI.Composition.SystemBackdrops;

/// <summary>
/// A controller of a system backdrop. The Windows App SDK declares two <c>SetTarget</c> overloads here; the one that
/// takes a <c>Windows.UI.Core.CoreWindow</c> has no counterpart in the layer (the UWP window model), so only the
/// <see cref="WindowId"/> overload is declared.
/// </summary>
public interface ISystemBackdropController : IDisposable
{
	/// <summary>Returns false: GTK cannot draw a system backdrop behind a window (see the controllers).</summary>
	bool SetTarget(WindowId windowId, global::Windows.UI.Composition.CompositionTarget desktopWindowTarget);
}

/// <summary>A system backdrop controller that draws behind a set of targets.</summary>
public interface ISystemBackdropControllerWithTargets : ISystemBackdropController
{
	SystemBackdropState State { get; }

	event TypedEventHandler<ISystemBackdropControllerWithTargets, object> StateChanged;

	bool AddSystemBackdropTarget(ICompositionSupportsSystemBackdrop systemBackdropTarget);

	void RemoveAllSystemBackdropTargets();

	bool RemoveSystemBackdropTarget(ICompositionSupportsSystemBackdrop systemBackdropTarget);

	void SetSystemBackdropConfiguration(SystemBackdropConfiguration configuration);
}

/// <summary>What a system backdrop controller draws.</summary>
public enum SystemBackdropState
{
	Active = 0,
	Fallback = 1,
	HighContrast = 2,
}

/// <summary>The theme a system backdrop follows.</summary>
public enum SystemBackdropTheme
{
	Default = 0,
	Light = 1,
	Dark = 2,
}

/// <summary>The kinds of the desktop acrylic material.</summary>
public enum DesktopAcrylicKind
{
	Default = 0,
	Base = 1,
	Thin = 2,
}
