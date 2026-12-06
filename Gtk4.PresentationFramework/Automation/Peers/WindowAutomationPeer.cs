using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>The automation peer of a <see cref="Window"/>.</summary>
public class WindowAutomationPeer : FrameworkElementAutomationPeer
{
	public WindowAutomationPeer(Window owner) : base(owner) { }

	public override object? GetPattern(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Window ? new WindowProvider((Window)Owner, this)
		: patternInterface == PatternInterface.Transform ? new WindowTransformProvider((Window)Owner, this)
			: base.GetPattern(patternInterface);

	protected override string GetClassNameCore() => "Window";

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Window;

	protected override bool IsDialogCore() => ((Window)Owner).IsShowingAsDialog;

	internal override string ContentName() => ((Window)Owner).Title ?? string.Empty;

	// GTK's window role is abstract (gtk_widget_set_accessible_role rejects it): a plain window keeps the role its
	// GtkWindow reports.
	internal override Gtk.AccessibleRole? AccessibleRole => IsDialog() ? Gtk.AccessibleRole.Dialog : null;

	internal override bool AffectsAccessible(DependencyProperty property) =>
		property == Window.TitleProperty || base.AffectsAccessible(property);
}

/// <summary>The <see cref="IWindowProvider"/> of a <see cref="Window"/>, backed by its chrome properties.</summary>
sealed class WindowProvider : IWindowProvider
{
	readonly Window _window;
	readonly AutomationPeer _peer;

	internal WindowProvider(Window window, AutomationPeer peer)
	{
		_window = window;
		_peer = peer;
	}

	public bool IsModal => _window.IsShowingAsDialog;

	public bool IsTopmost => _window.Topmost;

	public bool Maximizable => _window.ResizeMode >= ResizeMode.CanResize;

	public bool Minimizable => _window.ResizeMode != ResizeMode.NoResize;

	public WindowInteractionState InteractionState => WindowInteractionState.ReadyForUserInteraction;

	public WindowVisualState VisualState => _window.WindowState switch
	{
		WindowState.Maximized => WindowVisualState.Maximized,
		WindowState.Minimized => WindowVisualState.Minimized,
		_ => WindowVisualState.Normal,
	};

	public void Close()
	{
		if (!_peer.IsEnabled()) throw new ElementNotEnabledException();
		_window.Close();
	}

	public void SetVisualState(WindowVisualState state)
	{
		if (!_peer.IsEnabled()) throw new ElementNotEnabledException();
		if (state == WindowVisualState.Maximized && !Maximizable) throw new InvalidOperationException();
		if (state == WindowVisualState.Minimized && !Minimizable) throw new InvalidOperationException();
		_window.WindowState = state switch
		{
			WindowVisualState.Maximized => WindowState.Maximized,
			WindowVisualState.Minimized => WindowState.Minimized,
			_ => WindowState.Normal,
		};
	}

	public bool WaitForInputIdle(int milliseconds) => true;
}

/// <summary>
/// The <see cref="ITransformProvider"/> of a <see cref="Window"/>. Resize sets the window's Width and Height.
/// GTK 4 gives clients no way to position a toplevel (Wayland and X11 leave placement to the compositor or window
/// manager), so Move is only available where the window has a native Windows handle: it then calls
/// <c>SetWindowPos</c> on that HWND with screen pixels. Elsewhere <see cref="CanMove"/> is false and Move throws.
/// Rotation is never supported.
/// </summary>
sealed class WindowTransformProvider : ITransformProvider
{
	const uint SwpNoSize = 0x1, SwpNoZOrder = 0x4, SwpNoActivate = 0x10;

	[System.Runtime.InteropServices.DllImport("user32.dll")]
	[return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
	static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

	readonly Window _window;
	readonly AutomationPeer _peer;

	internal WindowTransformProvider(Window window, AutomationPeer peer)
	{
		_window = window;
		_peer = peer;
	}

	public bool CanMove => _window.NativeHandle != IntPtr.Zero;

	public bool CanResize => _window.ResizeMode >= ResizeMode.CanResize;

	public bool CanRotate => false;

	public void Move(double x, double y)
	{
		if (!_peer.IsEnabled()) throw new ElementNotEnabledException();
		var handle = _window.NativeHandle;
		if (handle == IntPtr.Zero) throw new InvalidOperationException("The window cannot be positioned.");
		if (!SetWindowPos(handle, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0,
			SwpNoSize | SwpNoZOrder | SwpNoActivate))
			throw new InvalidOperationException("The window could not be positioned.");
	}

	public void Resize(double width, double height)
	{
		if (!_peer.IsEnabled()) throw new ElementNotEnabledException();
		if (!CanResize) throw new InvalidOperationException("The window cannot be resized.");
		if (width < 0 || height < 0 || double.IsNaN(width) || double.IsNaN(height))
			throw new ArgumentOutOfRangeException(width < 0 || double.IsNaN(width) ? nameof(width) : nameof(height));
		_window.Width = width;
		_window.Height = height;
	}

	public void Rotate(double degrees) => throw new InvalidOperationException("The window cannot be rotated.");
}
