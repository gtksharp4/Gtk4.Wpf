namespace Microsoft.UI.Xaml.Controls;

public partial class Control
{
	DependencyPropertyChangedEventHandler? _isEnabledChanged;
	bool _lastEnabled = true;

	/// <summary>Raised when the effective <see cref="IsEnabled"/> changes: set, inherited or coerced by a command.</summary>
	public event DependencyPropertyChangedEventHandler IsEnabledChanged
	{
		add => _isEnabledChanged += value;
		remove => _isEnabledChanged -= value;
	}

	/// <summary>
	/// The engine peer holds the effective value (a disabled ancestor control or a command that cannot execute
	/// disable a control without touching its own property), and WinUI reports that value.
	/// </summary>
	void HookEffectiveEnabled() => Peer.IsEnabledChanged += (s, e) => OnEffectiveEnabledChanged();

	void OnEffectiveEnabledChanged()
	{
		var enabled = Peer.IsEnabled;
		if (enabled == _lastEnabled)
			return;
		_lastEnabled = enabled;
		ApplyLookAfter(IsEnabledProperty);
		UpdateVisualState(true);
		_isEnabledChanged?.Invoke(this,
			new DependencyPropertyChangedEventArgs(IsEnabledProperty, !enabled, enabled));
	}
}
