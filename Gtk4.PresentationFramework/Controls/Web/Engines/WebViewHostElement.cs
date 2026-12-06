using System;

namespace System.Windows.Controls.Web.Engines;

/// <summary>
/// The WPF element behind a WinUI <c>WebView2</c>: it holds the engine's widget, or an empty placeholder while there
/// is none (not initialized yet, closed, or no engine on this OS). See <see cref="WebViewHostSlot"/>.
/// </summary>
internal sealed class WebViewHostElement : FrameworkElement
{
	readonly WebViewHostSlot _slot;

	public WebViewHostElement()
	{
		_slot = new WebViewHostSlot(() => IsVisible);
		IsVisibleChanged += (s, e) => _slot.NotifyLayout();
	}

	/// <summary>The engine whose widget is shown, or <c>null</c> for the placeholder.</summary>
	public IWebViewEngine? Engine => _slot.Engine;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget() => _slot.CreateBox();

	/// <summary>Shows <paramref name="engine"/>'s widget (<c>null</c> restores the placeholder).</summary>
	public void Attach(IWebViewEngine? engine) => _slot.Attach(engine);

	/// <inheritdoc/>
	protected override Size MeasureOverride(Size availableSize) => new Size(0, 0);

	/// <inheritdoc/>
	protected override Size ArrangeOverride(Size finalSize)
	{
		var size = base.ArrangeOverride(finalSize);
		_slot.NotifyLayout();
		return size;
	}
}
