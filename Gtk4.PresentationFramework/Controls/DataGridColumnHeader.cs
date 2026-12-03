using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>
/// The header of a <see cref="DataGridColumn"/>. The GTK grid draws its header cells itself, so this type is the
/// WPF object model: a clickable button that knows its <see cref="Column"/>. The grid routes right clicks on the
/// drawn header through it (so its <see cref="FrameworkElement.ContextMenu"/> opens there) and paints its
/// <see cref="Control.Background"/> on the drawn header.
/// </summary>
public class DataGridColumnHeader : ButtonBase
{
	Gtk.Button _button = null!;
	Gtk.Widget? _presentedWidget;
	Gtk.CssProvider? _backgroundCss;

	// Above the grid chrome (590), so a set Background replaces the header gradient.
	const uint BackgroundPriority = 600;

	/// <summary>The column this header belongs to, or null.</summary>
	public DataGridColumn? Column { get; internal set; }

	/// <summary>The header cell the GTK grid shows for this header; null until the grid is built.</summary>
	internal Gtk.Widget? PresentedWidget
	{
		get => _presentedWidget;
		set
		{
			if (_presentedWidget != null && _backgroundCss != null)
				_presentedWidget.StyleContext.RemoveProvider(_backgroundCss);
			_presentedWidget = value;
			ApplyBackground();
		}
	}

	internal override Gtk.Widget PopupAnchorWidget => _presentedWidget ?? Widget;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_button = new Gtk.Button { Label = (Content as string) ?? string.Empty };
		_button.Clicked += (_, _) => OnClick();
		return _button;
	}

	/// <inheritdoc/>
	protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (e.Property == ContentProperty && _button != null && e.NewValue is string s)
			_button.Label = s;
		else if (e.Property == BackgroundProperty)
			ApplyBackground();
	}

	// A set Background paints the drawn header; none leaves the grid chrome.
	void ApplyBackground()
	{
		if (_presentedWidget == null) return;
		var css = Background is Brush brush ? BrushCss.Background(brush) : string.Empty;
		if (css.Length == 0)
		{
			if (_backgroundCss != null) _presentedWidget.StyleContext.RemoveProvider(_backgroundCss);
			return;
		}
		_backgroundCss ??= new Gtk.CssProvider();
		_backgroundCss.LoadFromData($"* {{ background-image: none; {css} }}");
		_presentedWidget.StyleContext.AddProvider(_backgroundCss, BackgroundPriority);
	}
}
