using System;

namespace System.Windows;

public partial class Window
{
	Gtk.Button? _backButton;

	/// <summary>The back button of the header bar, null until <see cref="SetBackButton"/> shows one.</summary>
	internal Gtk.Button? BackButton => _backButton;

	internal Gtk.HeaderBar? HeaderBarWidget => _headerBar;

	/// <summary>
	/// Shows (or hides) a back button at the start of the header bar, before the icon. <paramref name="enabled"/>
	/// greys it out; <paramref name="clicked"/> runs on a click. Used by the shells that have a system back button.
	/// </summary>
	internal void SetBackButton(bool visible, bool enabled, Action? clicked)
	{
		if (_headerBar == null)
			return;
		if (!visible)
		{
			if (_backButton != null)
			{
				_headerBar.Remove(_backButton);
				_backButton = null;
			}
			return;
		}
		if (_backButton == null)
		{
			_backButton = new Gtk.Button { Label = "←" };
			_backButton.AddCssClass("flat");
			_backButton.Clicked += (_, _) => _backClicked?.Invoke();
			ReorderHeaderStart();
		}
		_backClicked = clicked;
		_backButton.Sensitive = enabled;
	}

	Action? _backClicked;

	// The header bar packs at the end of the start side: back button, icon, title.
	void ReorderHeaderStart()
	{
		if (_headerBar == null)
			return;
		if (_backButton != null)
			_headerBar.Remove(_backButton);
		if (_iconImage != null)
			_headerBar.Remove(_iconImage);
		if (_captionTitle != null)
			_headerBar.Remove(_captionTitle);
		if (_backButton != null)
			_headerBar.PackStart(_backButton);
		if (_iconImage != null)
			_headerBar.PackStart(_iconImage);
		if (_captionTitle != null)
			_headerBar.PackStart(_captionTitle);
	}
}
