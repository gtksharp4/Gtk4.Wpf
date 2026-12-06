using System;

namespace System.Windows.Controls.Web.Engines;

/// <summary>
/// The GTK box that holds an engine's widget (or stays empty) inside a WPF element, and tells the engine about the
/// element's layout slot through <see cref="IWebViewEngine.OnHostLayout"/>. Shared by the WinUI <c>WebView2</c> peer
/// and the WPF <c>WebBrowser</c>.
/// </summary>
internal sealed class WebViewHostSlot
{
	readonly Func<bool> _isElementVisible;
	Gtk.Box? _box;
	Gtk.Widget? _hosted;

	public WebViewHostSlot(Func<bool> isElementVisible) => _isElementVisible = isElementVisible;

	/// <summary>The engine whose widget is shown, or <c>null</c> for the empty box.</summary>
	public IWebViewEngine? Engine { get; private set; }

	/// <summary>Creates the box (the element's widget).</summary>
	public Gtk.Box CreateBox()
	{
		_box = new Gtk.Box(Gtk.Orientation.Vertical, 0) { Hexpand = true, Vexpand = true, Overflow = Gtk.Overflow.Hidden };
		_box.Mapped += (s, e) => NotifyLayout();
		_box.Unmapped += (s, e) => NotifyLayout();
		if (Engine != null)
			Host(Engine.Widget);
		return _box;
	}

	/// <summary>Shows <paramref name="engine"/>'s widget (<c>null</c> restores the empty box).</summary>
	public void Attach(IWebViewEngine? engine)
	{
		if (ReferenceEquals(engine, Engine))
			return;
		Unhost();
		Engine = engine;
		if (engine != null && _box != null)
			Host(engine.Widget);
		NotifyLayout();
	}

	/// <summary>Tells the engine the slot's current visibility.</summary>
	public void NotifyLayout()
	{
		if (Engine == null)
			return;
		bool visible = _isElementVisible() && _box != null && _box.IsMapped;
		Engine.OnHostLayout(visible);
	}

	void Host(Gtk.Widget widget)
	{
		widget.Hexpand = true;
		widget.Vexpand = true;
		_box!.Append(widget);
		_hosted = widget;
	}

	void Unhost()
	{
		if (_hosted != null && _box != null)
			_box.Remove(_hosted);
		_hosted = null;
	}
}
