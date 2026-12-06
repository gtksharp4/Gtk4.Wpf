using Microsoft.UI.Input;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

public partial class Window
{
	InputNonClientPointerSource? NonClientSource => InputNonClientPointerSource.Existing(this);

	/// <summary>The drawn caption buttons report their pointer events to the window's non-client pointer source.</summary>
	void HookNonClientButton(WpfC.Button button, NonClientRegionKind kind)
	{
		global::Windows.Foundation.Point At(WpfInput.MouseEventArgs e)
		{
			var p = e.GetPosition(_peer);
			return new global::Windows.Foundation.Point(p.X, p.Y);
		}
		button.MouseEnter += (s, e) => NonClientSource?.RaisePointer("entered", kind, At(e));
		button.MouseLeave += (s, e) => NonClientSource?.RaisePointer("exited", kind, At(e));
		button.MouseMove += (s, e) => NonClientSource?.RaisePointer("moved", kind, At(e));
		button.PreviewMouseLeftButtonDown += (s, e) => NonClientSource?.RaisePointer("pressed", kind, At(e));
		button.PreviewMouseLeftButtonUp += (s, e) => NonClientSource?.RaisePointer("released", kind, At(e));
	}

	/// <summary>A release over the caption strip, outside the caption buttons, is a caption tap.</summary>
	void HookCaptionTap() =>
		_peer.PreviewMouseLeftButtonUp += (s, e) =>
		{
			var source = NonClientSource;
			if (source == null || !_extends)
				return;
			var p = e.GetPosition(_peer);
			if (p.Y < 0 || p.Y >= CaptionHeight || e.OriginalSource is Wpf.DependencyObject d && IsInCaptionButtons(d))
				return;
			source.RaiseCaptionTapped(new global::Windows.Foundation.Point(p.X, p.Y));
		};

	bool IsInCaptionButtons(Wpf.DependencyObject element)
	{
		for (var node = element; node != null; node = global::System.Windows.Media.VisualTreeHelper.GetParent(node))
			if (ReferenceEquals(node, _captionButtons))
				return true;
		return false;
	}
}
