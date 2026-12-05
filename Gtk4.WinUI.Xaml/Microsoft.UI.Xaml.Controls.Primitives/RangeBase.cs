using WpfP = System.Windows.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public sealed class RangeBaseValueChangedEventArgs : RoutedEventArgs
{
	internal RangeBaseValueChangedEventArgs(double oldValue, double newValue)
	{
		OldValue = oldValue;
		NewValue = newValue;
	}

	public double NewValue { get; }

	public double OldValue { get; }
}

public delegate void RangeBaseValueChangedEventHandler(object sender, RangeBaseValueChangedEventArgs e);

/// <summary>
/// A value within a range. The WPF range peer coerces Value into [Minimum, Maximum] as WinUI does, so a value
/// written to the peer is read back into the property.
/// </summary>
public class RangeBase : Control
{
	RangeBaseValueChangedEventHandler? _valueChanged;
	bool _syncing;
	bool _applying;
	bool _adjusting;
	double _adjustFrom;

	/// <summary>The peer of a bare RangeBase subclass; derived controls override it with their own.</summary>
	internal override global::System.Windows.FrameworkElement CreatePeer() => new global::System.Windows.Controls.ProgressBar();

	protected RangeBase()
	{
		var peer = (WpfP.RangeBase)Peer;
		peer.Maximum = 100;
		peer.SmallChange = 1;
		peer.LargeChange = 10;
		peer.ValueChanged += (s, e) => OnPeerValueChanged(e.OldValue, e.NewValue);
	}

	public static DependencyProperty MinimumProperty { get; } = DependencyProperty.Register(
		nameof(Minimum), typeof(double), typeof(RangeBase), new PropertyMetadata(0.0));

	public static DependencyProperty MaximumProperty { get; } = DependencyProperty.Register(
		nameof(Maximum), typeof(double), typeof(RangeBase), new PropertyMetadata(100.0));

	public static DependencyProperty ValueProperty { get; } = DependencyProperty.Register(
		nameof(Value), typeof(double), typeof(RangeBase), new PropertyMetadata(0.0));

	public static DependencyProperty SmallChangeProperty { get; } = DependencyProperty.Register(
		nameof(SmallChange), typeof(double), typeof(RangeBase), new PropertyMetadata(1.0));

	public static DependencyProperty LargeChangeProperty { get; } = DependencyProperty.Register(
		nameof(LargeChange), typeof(double), typeof(RangeBase), new PropertyMetadata(10.0));

	public double Minimum
	{
		get => (double)GetValue(MinimumProperty);
		set => SetValue(MinimumProperty, value);
	}

	public double Maximum
	{
		get => (double)GetValue(MaximumProperty);
		set => SetValue(MaximumProperty, value);
	}

	public double Value
	{
		get => (double)GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}

	public double SmallChange
	{
		get => (double)GetValue(SmallChangeProperty);
		set => SetValue(SmallChangeProperty, value);
	}

	public double LargeChange
	{
		get => (double)GetValue(LargeChangeProperty);
		set => SetValue(LargeChangeProperty, value);
	}

	public event RangeBaseValueChangedEventHandler ValueChanged
	{
		add => _valueChanged += value;
		remove => _valueChanged -= value;
	}

	protected virtual void OnMinimumChanged(double oldMinimum, double newMinimum)
	{
	}

	protected virtual void OnMaximumChanged(double oldMaximum, double newMaximum)
	{
	}

	protected virtual void OnValueChanged(double oldValue, double newValue)
	{
	}

	/// <summary>
	/// The value a change made by the user (not through a property) is adjusted to; Slider snaps it to its step.
	/// </summary>
	internal virtual double AdjustUserValue(double value) => value;

	void OnPeerValueChanged(double oldValue, double newValue)
	{
		if (_adjusting)
		{
			// The peer change that carries the adjusted value: report it from the value before the user's change.
			oldValue = _adjustFrom;
			if (oldValue == newValue)
			{
				SyncFromPeer();
				return;
			}
		}
		else if (!_applying && !_syncing)
		{
			double adjusted = AdjustUserValue(newValue);
			if (adjusted != newValue)
			{
				_adjusting = true;
				_adjustFrom = oldValue;
				try { ((WpfP.RangeBase)Peer).Value = adjusted; }
				finally { _adjusting = false; }
				return;
			}
		}
		SyncFromPeer();
		OnValueChanged(oldValue, newValue);
		_valueChanged?.Invoke(this, new RangeBaseValueChangedEventArgs(oldValue, newValue) { OriginalSource = this });
	}

	/// <summary>Reads the coerced range back from the peer into the properties.</summary>
	void SyncFromPeer()
	{
		if (_syncing)
			return;
		var peer = (WpfP.RangeBase)Peer;
		_syncing = true;
		try
		{
			SetValue(MinimumProperty, peer.Minimum);
			SetValue(MaximumProperty, peer.Maximum);
			SetValue(ValueProperty, peer.Value);
		}
		finally { _syncing = false; }
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (_syncing)
			return;
		var peer = (WpfP.RangeBase)Peer;
		if (dp == MinimumProperty || dp == MaximumProperty || dp == ValueProperty)
		{
			double oldMinimum = peer.Minimum;
			double oldMaximum = peer.Maximum;
			_applying = true;
			try
			{
				if (dp == MinimumProperty) peer.Minimum = (double)value!;
				else if (dp == MaximumProperty) peer.Maximum = (double)value!;
				else peer.Value = (double)value!;
			}
			finally { _applying = false; }
			SyncFromPeer();
			if (dp == MinimumProperty) OnMinimumChanged(oldMinimum, peer.Minimum);
			else if (dp == MaximumProperty) OnMaximumChanged(oldMaximum, peer.Maximum);
		}
		else if (dp == SmallChangeProperty) peer.SmallChange = (double)value!;
		else if (dp == LargeChangeProperty) peer.LargeChange = (double)value!;
	}
}
