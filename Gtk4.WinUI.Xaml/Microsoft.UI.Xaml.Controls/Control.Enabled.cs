namespace Microsoft.UI.Xaml.Controls;

public partial class Control
{
	DependencyPropertyChangedEventHandler? _isEnabledChanged;
	bool _lastEnabled = true;

	/// <summary>Raised when the effective <see cref="IsEnabled"/> changes: set in code or coerced by a command.</summary>
	public event DependencyPropertyChangedEventHandler IsEnabledChanged
	{
		add => _isEnabledChanged += value;
		remove => _isEnabledChanged -= value;
	}

	/// <summary>
	/// What <see cref="IsEnabled"/> reports: the property, and for a button the command's CanExecute, which disables
	/// the control without touching the property.
	/// </summary>
	internal virtual bool EffectiveEnabled => (bool)GetValue(IsEnabledProperty);

	/// <summary>The engine peer holds the coerced value; a change of it is a change of <see cref="IsEnabled"/>.</summary>
	void HookEffectiveEnabled() => Peer.IsEnabledChanged += (s, e) => OnEffectiveEnabledChanged();

	internal void OnEffectiveEnabledChanged()
	{
		var enabled = EffectiveEnabled;
		if (enabled == _lastEnabled)
			return;
		_lastEnabled = enabled;
		ApplyLookAfter(IsEnabledProperty);
		UpdateVisualState(true);
		_isEnabledChanged?.Invoke(this,
			new DependencyPropertyChangedEventArgs(IsEnabledProperty, !enabled, enabled));
	}
}
