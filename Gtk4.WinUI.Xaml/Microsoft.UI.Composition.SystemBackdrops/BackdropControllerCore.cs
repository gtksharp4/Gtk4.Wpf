using System;
using Microsoft.UI.Xaml;
using global::Windows.Foundation;
using global::Windows.UI;

namespace Microsoft.UI.Composition.SystemBackdrops;

/// <summary>
/// The behaviour <see cref="MicaController"/> and <see cref="DesktopAcrylicController"/> share. GTK cannot draw the
/// Windows compositor's Mica or acrylic behind a window, so no target is ever accepted and the state is
/// <see cref="SystemBackdropState.Fallback"/>, or <see cref="SystemBackdropState.HighContrast"/> while the stored
/// configuration says so. The window itself paints a flat colour for a <c>SystemBackdrop</c> (see
/// <c>BackdropFallback</c>); the controller properties are stored and read back.
/// </summary>
sealed class BackdropControllerCore
{
	readonly ISystemBackdropControllerWithTargets _owner;
	SystemBackdropConfiguration? _configuration;
	SystemBackdropState _state = SystemBackdropState.Fallback;

	public BackdropControllerCore(ISystemBackdropControllerWithTargets owner)
	{
		_owner = owner;
		ResetProperties();
	}

	public bool IsClosed { get; private set; }

	public Color FallbackColor { get; set; }

	public Color TintColor { get; set; }

	public float TintOpacity { get; set; }

	public float LuminosityOpacity { get; set; }

	public SystemBackdropState State => _state;

	public event TypedEventHandler<ISystemBackdropControllerWithTargets, object>? StateChanged;

	public event ClosableNotifierHandler? Closed;

	public event ClosableNotifierHandler? FrameworkClosed
	{
		add { }
		remove { }
	}

	/// <summary>The material's tint and fallback colours follow the application theme, as in the Windows App SDK.</summary>
	public void ResetProperties()
	{
		ThrowIfClosed();
		bool dark = Application.Current?.RequestedTheme == ApplicationTheme.Dark;
		var color = dark ? Color.FromArgb(0xFF, 0x20, 0x20, 0x20) : Color.FromArgb(0xFF, 0xF3, 0xF3, 0xF3);
		FallbackColor = color;
		TintColor = color;
		TintOpacity = dark ? 0.8f : 0.5f;
		LuminosityOpacity = 1.0f;
	}

	public void SetConfiguration(SystemBackdropConfiguration configuration)
	{
		ThrowIfClosed();
		if (_configuration != null)
			_configuration.Changed -= Refresh;
		_configuration = configuration;
		if (configuration != null)
			configuration.Changed += Refresh;
		Refresh();
	}

	public void Close()
	{
		if (IsClosed)
			return;
		IsClosed = true;
		if (_configuration != null)
			_configuration.Changed -= Refresh;
		Closed?.Invoke();
	}

	/// <summary>A closed WinRT object throws on use, so a closed controller refuses a new configuration.</summary>
	void ThrowIfClosed()
	{
		if (IsClosed)
			throw new ObjectDisposedException(_owner.GetType().Name);
	}

	void Refresh()
	{
		var state = _configuration != null && _configuration.IsHighContrast
			? SystemBackdropState.HighContrast
			: SystemBackdropState.Fallback;
		if (state == _state)
			return;
		_state = state;
		StateChanged?.Invoke(_owner, null!);
	}
}
