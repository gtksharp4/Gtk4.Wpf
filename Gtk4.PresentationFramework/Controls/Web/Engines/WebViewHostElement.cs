using System;

namespace System.Windows.Controls.Web.Engines;

/// <summary>
/// The WPF element behind a WinUI <c>WebView2</c>: it holds the engine's widget, or an empty placeholder while there
/// is none (not initialized yet, closed, or no engine on this OS). It tells the engine about its layout slot through
/// <see cref="IWebViewEngine.OnHostLayout"/> after every arrange and when it is mapped, unmapped or changes visibility.
/// </summary>
internal sealed class WebViewHostElement : FrameworkElement
{
	Gtk.Box? _box;
	Gtk.Widget? _hosted;
	IWebViewEngine? _engine;

	public WebViewHostElement()
	{
		IsVisibleChanged += (s, e) => NotifyLayout();
	}

	/// <summary>The engine whose widget is shown, or <c>null</c> for the placeholder.</summary>
	public IWebViewEngine? Engine => _engine;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_box = new Gtk.Box(Gtk.Orientation.Vertical, 0) { Hexpand = true, Vexpand = true, Overflow = Gtk.Overflow.Hidden };
		_box.Mapped += (s, e) => NotifyLayout();
		_box.Unmapped += (s, e) => NotifyLayout();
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
		NotifyLayout();
	}

	/// <inheritdoc/>
	protected override Size MeasureOverride(Size availableSize) => new Size(0, 0);

	/// <inheritdoc/>
	protected override Size ArrangeOverride(Size finalSize)
	{
		var size = base.ArrangeOverride(finalSize);
		NotifyLayout();
		return size;
	}

	void NotifyLayout()
	{
		if (_engine == null)
			return;
		bool visible = IsVisible && _box != null && _box.IsMapped;
		_engine.OnHostLayout(visible);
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
