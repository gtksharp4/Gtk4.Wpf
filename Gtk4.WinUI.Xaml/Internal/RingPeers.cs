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

/// <summary>
/// The peer of a ToggleSwitch: a plain WPF control that hosts the ToggleSwitch's control template (the Fluent track and
/// knob). It keeps the on state so a user flip (a tap, or a test) reaches the ToggleSwitch.
/// </summary>
sealed class SwitchPeer : WpfC.Control
{
	bool _on;

	public event Action<bool>? UserToggled;

	public void Configure(bool on) => _on = on;

	/// <summary>Flips the switch as a click on it does (tests and accelerators use it).</summary>
	public void Flip()
	{
		_on = !_on;
		UserToggled?.Invoke(_on);
	}

	public bool WidgetActive => _on;
}

/// <summary>The peer of a ProgressBar: the WPF progress bar with the GTK bar replaced by the control template.</summary>
sealed class TemplatedProgressBarPeer : WpfC.ProgressBar
{
	internal override bool HostsTemplate => true;
}
