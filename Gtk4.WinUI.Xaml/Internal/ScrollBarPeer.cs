using System;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfP = System.Windows.Controls.Primitives;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The peer of a WinUI ScrollBar: a range element (the WPF scroll bar is not a range) that draws a GTK scroll bar
/// over an adjustment. The adjustment spans Minimum to Maximum plus the viewport size, as a scroll bar's does.
/// </summary>
sealed class ScrollBarPeer : WpfP.RangeBase
{
	Gtk.Scrollbar? _scrollbar;
	Gtk.Adjustment? _adjustment;
	bool _updating;
	WpfC.Orientation _orientation = WpfC.Orientation.Vertical;
	double _viewport;

	/// <summary>Raised when the user moves the thumb or presses the arrows: the new value.</summary>
	public event Action<double>? UserScrolled;

	public WpfC.Orientation Orientation
	{
		get => _orientation;
		set
		{
			_orientation = value;
			if (_scrollbar != null)
				_scrollbar.Orientation = ToGtk(value);
		}
	}

	public double ViewportSize
	{
		get => _viewport;
		set
		{
			_viewport = Math.Max(0, value);
			Configure();
		}
	}

	protected override Gtk.Widget CreateWidget()
	{
		_adjustment = new Gtk.Adjustment(Value, Minimum, Maximum + _viewport, SmallChange, LargeChange, _viewport);
		_adjustment.ValueChanged += OnAdjustmentValueChanged;
		_scrollbar = new Gtk.Scrollbar(ToGtk(_orientation), _adjustment);
		return _scrollbar;
	}

	static Gtk.Orientation ToGtk(WpfC.Orientation orientation) =>
		orientation == WpfC.Orientation.Vertical ? Gtk.Orientation.Vertical : Gtk.Orientation.Horizontal;

	protected override void OnMinimumChanged(double oldMinimum, double newMinimum) => Configure();

	protected override void OnMaximumChanged(double oldMaximum, double newMaximum) => Configure();

	protected override void OnValueChanged(double oldValue, double newValue)
	{
		base.OnValueChanged(oldValue, newValue);
		if (_adjustment == null || _updating || _adjustment.Value == newValue)
			return;
		_updating = true;
		try { _adjustment.Value = newValue; }
		finally { _updating = false; }
	}

	protected override void OnPropertyChanged(Wpf.DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (e.Property == SmallChangeProperty || e.Property == LargeChangeProperty)
			Configure();
	}

	void Configure()
	{
		if (_adjustment == null)
			return;
		_updating = true;
		try { _adjustment.Configure(Value, Minimum, Maximum + _viewport, SmallChange, LargeChange, _viewport); }
		finally { _updating = false; }
	}

	void OnAdjustmentValueChanged(object? sender, EventArgs e)
	{
		if (_updating || _adjustment == null)
			return;
		double value = Math.Max(Minimum, Math.Min(Maximum, _adjustment.Value));
		_updating = true;
		try { Value = value; }
		finally { _updating = false; }
		UserScrolled?.Invoke(value);
	}
}
