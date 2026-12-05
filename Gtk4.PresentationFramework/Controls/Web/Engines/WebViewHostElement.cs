using System;

namespace System.Windows.Controls.Web.Engines;

/// <summary>
/// The WPF element behind a WinUI <c>WebView2</c>: it holds the engine's widget, or an empty placeholder while there
/// is none (not initialized yet, closed, or no engine on this OS).
/// </summary>
internal sealed class WebViewHostElement : FrameworkElement
{
	Gtk.Box? _box;
	Gtk.Widget? _hosted;
	IWebViewEngine? _engine;

	/// <summary>The engine whose widget is shown, or <c>null</c> for the placeholder.</summary>
	public IWebViewEngine? Engine => _engine;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_box = new Gtk.Box(Gtk.Orientation.Vertical, 0) { Hexpand = true, Vexpand = true, Overflow = Gtk.Overflow.Hidden };
		if (_engine != null)
			Host(_engine.Widget);
		return _box;
	}

	/// <summary>Shows <paramref name="engine"/>'s widget (<c>null</c> restores the placeholder).</summary>
	public void Attach(IWebViewEngine? engine)
	{
		if (ReferenceEquals(engine, _engine))
			return;
		Unhost();
		_engine = engine;
		if (engine != null && _box != null)
			Host(engine.Widget);
	}

	/// <inheritdoc/>
	protected override Size MeasureOverride(Size availableSize) => new Size(0, 0);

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
