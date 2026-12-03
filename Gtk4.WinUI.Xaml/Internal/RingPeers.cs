using System;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>The peer of a ProgressRing: a GTK spinner while indeterminate, a progress bar once it has a value.</summary>
sealed class SpinnerPeer : WpfC.Control
{
	Gtk.Box? _box;
	Gtk.Spinner? _spinner;
	Gtk.ProgressBar? _bar;
	bool _active = true;
	bool _indeterminate = true;
	double _fraction;

	protected override Gtk.Widget CreateWidget()
	{
		_box = new Gtk.Box(Gtk.Orientation.Vertical, 0);
		_spinner = new Gtk.Spinner { Hexpand = true, Vexpand = true };
		_bar = new Gtk.ProgressBar { Valign = Gtk.Align.Center };
		_box.Append(_spinner);
		_box.Append(_bar);
		Apply();
		return _box;
	}

	public void Configure(bool active, bool indeterminate, double fraction)
	{
		_active = active;
		_indeterminate = indeterminate;
		_fraction = Math.Max(0, Math.Min(1, fraction));
		if (IsWidgetCreated)
			Apply();
	}

	void Apply()
	{
		if (_box == null)
			return;
		_box.Visible = _active;
		_spinner!.Visible = _indeterminate;
		_spinner.Spinning = _active && _indeterminate;
		_bar!.Visible = !_indeterminate;
		_bar.Fraction = _fraction;
	}

	/// <summary>Whether the spinner is turning (tests read it).</summary>
	public bool IsSpinning => _spinner?.Spinning ?? false;

	public bool IsRingVisible => _box?.Visible ?? false;
}

/// <summary>The peer of a ToggleSwitch: a GTK switch with the on/off text beside it and a header above.</summary>
sealed class SwitchPeer : WpfC.Control
{
	Gtk.Box? _root;
	Gtk.Label? _header;
	Gtk.Label? _state;
	Gtk.Switch? _switch;
	bool _on;
	bool _updating;
	string? _headerText;
	string? _stateText = "Off";

	public event Action<bool>? UserToggled;

	protected override Gtk.Widget CreateWidget()
	{
		_root = new Gtk.Box(Gtk.Orientation.Vertical, 4);
		_header = new Gtk.Label { Halign = Gtk.Align.Start, Xalign = 0 };
		var row = new Gtk.Box(Gtk.Orientation.Horizontal, 12);
		_switch = new Gtk.Switch { Valign = Gtk.Align.Center };
		_state = new Gtk.Label { Halign = Gtk.Align.Start, Xalign = 0 };
		row.Append(_switch);
		row.Append(_state);
		_root.Append(_header);
		_root.Append(row);
		_switch.AddNotification("active", (_, _) =>
		{
			if (_updating || _switch == null)
				return;
			_on = _switch.Active;
			UserToggled?.Invoke(_on);
		});
		Apply();
		return _root;
	}

	public void Configure(bool on, string? header, string? stateText)
	{
		_on = on;
		_headerText = header;
		_stateText = stateText;
		if (IsWidgetCreated)
			Apply();
	}

	void Apply()
	{
		if (_root == null)
			return;
		_updating = true;
		try
		{
			_switch!.Active = _on;
			_header!.Text = _headerText ?? string.Empty;
			_header.Visible = !string.IsNullOrEmpty(_headerText);
			_state!.Text = _stateText ?? string.Empty;
			_state.Visible = !string.IsNullOrEmpty(_stateText);
		}
		finally { _updating = false; }
	}

	/// <summary>Flips the switch as a click on it does (tests and accelerators use it).</summary>
	public void Flip()
	{
		if (_switch != null)
			_switch.Active = !_switch.Active;
	}

	public bool WidgetActive => _switch?.Active ?? _on;

	/// <summary>The visible header text, empty when the header is hidden (tests read what is drawn).</summary>
	public string VisibleHeader => _header is { Visible: true } ? _header.Text : string.Empty;

	/// <summary>The visible state text, empty when it is hidden.</summary>
	public string VisibleState => _state is { Visible: true } ? _state.Text : string.Empty;
}
