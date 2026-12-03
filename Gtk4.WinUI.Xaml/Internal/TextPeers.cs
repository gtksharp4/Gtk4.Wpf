using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>The peer of a TextBox: a WPF TextBox whose single-line GTK entry shows a placeholder.</summary>
sealed class PlaceholderTextBox : WpfC.TextBox
{
	string _placeholder = string.Empty;

	public string PlaceholderText
	{
		get => _placeholder;
		set
		{
			_placeholder = value ?? string.Empty;
			if (IsWidgetCreated && Widget is Gtk.Entry entry)
				entry.PlaceholderText = _placeholder;
		}
	}

	protected override Gtk.Widget CreateWidget()
	{
		var widget = base.CreateWidget();
		if (widget is Gtk.Entry entry && _placeholder.Length > 0)
			entry.PlaceholderText = _placeholder;
		return widget;
	}
}

/// <summary>The peer of a PasswordBox: the peek (reveal) button follows the reveal mode.</summary>
sealed class RevealPasswordBox : WpfC.PasswordBox
{
	bool _peek = true;

	public bool ShowPeek
	{
		get => _peek;
		set
		{
			_peek = value;
			if (IsWidgetCreated && Widget is Gtk.PasswordEntry entry)
				entry.ShowPeekIcon = value;
		}
	}

	protected override Gtk.Widget CreateWidget()
	{
		var widget = base.CreateWidget();
		if (widget is Gtk.PasswordEntry entry)
			entry.ShowPeekIcon = _peek;
		return widget;
	}
}
