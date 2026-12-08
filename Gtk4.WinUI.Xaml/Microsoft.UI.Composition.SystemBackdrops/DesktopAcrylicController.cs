using System;
using global::Windows.Foundation;
using global::Windows.UI;

namespace Microsoft.UI.Composition.SystemBackdrops;

/// <summary>
/// A controller of the desktop acrylic material.
/// <see cref="IsSupported"/> is false: GTK cannot draw the Windows compositor's material behind a window, as on a
/// Windows system without the feature. <see cref="AddSystemBackdropTarget"/> and
/// <see cref="RemoveSystemBackdropTarget"/> return false and keep no target.
/// <see cref="SetSystemBackdropConfiguration"/> stores the configuration, and <see cref="State"/> follows its
/// <see cref="SystemBackdropConfiguration.IsHighContrast"/> (<see cref="SystemBackdropState.HighContrast"/>, else
/// <see cref="SystemBackdropState.Fallback"/>). The colour and opacity properties keep their values.
/// <see cref="SetTarget(WindowId, global::Windows.UI.Composition.CompositionTarget)"/> returns false and keeps no target; the
/// <c>CoreWindow</c> overload is not declared (no UWP window model).
/// </summary>
public sealed class DesktopAcrylicController : ISystemBackdropControllerWithTargets, IClosableNotifier
{
	readonly BackdropControllerCore _core;

	public DesktopAcrylicController()
	{
		_core = new BackdropControllerCore(this);
	}

	public Color FallbackColor
	{
		get => _core.FallbackColor;
		set => _core.FallbackColor = value;
	}

	public bool IsClosed => _core.IsClosed;

	public DesktopAcrylicKind Kind { get; set; }

	public float LuminosityOpacity
	{
		get => _core.LuminosityOpacity;
		set => _core.LuminosityOpacity = value;
	}

	public SystemBackdropState State => _core.State;

	public Color TintColor
	{
		get => _core.TintColor;
		set => _core.TintColor = value;
	}

	public float TintOpacity
	{
		get => _core.TintOpacity;
		set => _core.TintOpacity = value;
	}

	public event TypedEventHandler<ISystemBackdropControllerWithTargets, object> StateChanged
	{
		add => _core.StateChanged += value;
		remove => _core.StateChanged -= value;
	}

	public event ClosableNotifierHandler Closed
	{
		add => _core.Closed += value;
		remove => _core.Closed -= value;
	}

	/// <summary>Never raised: the layer has no framework shutdown notification.</summary>
	public event ClosableNotifierHandler FrameworkClosed
	{
		add => _core.FrameworkClosed += value;
		remove => _core.FrameworkClosed -= value;
	}

	/// <summary>False: GTK cannot draw this material.</summary>
	public static bool IsSupported() => false;

	/// <summary>Restores the tint, fallback and opacity values to those of the application theme.</summary>
	public void ResetProperties()
	{
		_core.ResetProperties();
	}

	/// <summary>Always false: GTK cannot draw this material behind a target.</summary>
	public bool AddSystemBackdropTarget(ICompositionSupportsSystemBackdrop systemBackdropTarget) => false;

	public void RemoveAllSystemBackdropTargets()
	{
	}

	/// <summary>Always false: no target is ever added.</summary>
	public bool RemoveSystemBackdropTarget(ICompositionSupportsSystemBackdrop systemBackdropTarget) => false;

	/// <summary>Always false: GTK cannot draw this material behind a window, so nothing is attached.</summary>
	public bool SetTarget(WindowId windowId, global::Windows.UI.Composition.CompositionTarget desktopWindowTarget) => false;

	public void SetSystemBackdropConfiguration(SystemBackdropConfiguration configuration)
	{
		_core.SetConfiguration(configuration);
	}

	/// <summary>Closes the controller: <see cref="IsClosed"/> becomes true and <see cref="Closed"/> is raised once.</summary>
	public void Dispose()
	{
		_core.Close();
	}
}
