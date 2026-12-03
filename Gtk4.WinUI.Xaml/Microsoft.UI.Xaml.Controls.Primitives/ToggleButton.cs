using Wpf = System.Windows;
using WpfP = System.Windows.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public class ToggleButton : ButtonBase
{
	RoutedEventHandler? _checked;
	RoutedEventHandler? _unchecked;
	RoutedEventHandler? _indeterminate;
	bool _syncing;

	public ToggleButton()
	{
		var peer = (WpfP.ToggleButton)Peer;
		peer.Checked += (s, e) => OnPeerStateChanged(_checked);
		peer.Unchecked += (s, e) => OnPeerStateChanged(_unchecked);
		peer.Indeterminate += (s, e) => OnPeerStateChanged(_indeterminate);
		ApplyFluentLook(ThemeResources.LookupTheme);
	}

	public static DependencyProperty IsCheckedProperty { get; } = DependencyProperty.Register(
		nameof(IsChecked), typeof(bool?), typeof(ToggleButton), new PropertyMetadata(false));

	public static DependencyProperty IsThreeStateProperty { get; } = DependencyProperty.Register(
		nameof(IsThreeState), typeof(bool), typeof(ToggleButton), new PropertyMetadata(false));

	public bool? IsChecked
	{
		get => (bool?)GetValue(IsCheckedProperty);
		set => SetValue(IsCheckedProperty, value!);
	}

	public bool IsThreeState
	{
		get => (bool)GetValue(IsThreeStateProperty);
		set => SetValue(IsThreeStateProperty, value);
	}

	public event RoutedEventHandler Checked
	{
		add => _checked += value;
		remove => _checked -= value;
	}

	public event RoutedEventHandler Unchecked
	{
		add => _unchecked += value;
		remove => _unchecked -= value;
	}

	public event RoutedEventHandler Indeterminate
	{
		add => _indeterminate += value;
		remove => _indeterminate -= value;
	}

	internal override Wpf.FrameworkElement CreatePeer() => new Wpf.Controls.Primitives.ToggleButton();

	/// <summary>The next state of a toggle: unchecked, checked and, with IsThreeState, indeterminate.</summary>
	internal virtual void Toggle() =>
		IsChecked = IsChecked == true ? (IsThreeState ? (bool?)null : false) : IsChecked == null ? false : true;

	internal override void OnAcceleratorDefault() => Toggle();

	void OnPeerStateChanged(RoutedEventHandler? handlers)
	{
		SyncFromPeer();
		handlers?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
	}

	void SyncFromPeer()
	{
		if (_syncing)
			return;
		_syncing = true;
		try { SetValue(IsCheckedProperty, ((WpfP.ToggleButton)Peer).IsChecked!); }
		finally { _syncing = false; }
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (WpfP.ToggleButton)Peer;
		if (dp == IsThreeStateProperty)
			peer.IsThreeState = (bool)value!;
		else if (dp == IsCheckedProperty && !_syncing)
		{
			_syncing = true;
			try { peer.IsChecked = (bool?)value; }
			finally { _syncing = false; }
			// The peer raised its event while the guard was set: the DP is already current.
		}
	}

	internal override bool AffectsFluentLook(DependencyProperty dp) =>
		base.AffectsFluentLook(dp) || dp == IsCheckedProperty;

	internal override void ApplyFluentLook(ElementTheme theme)
	{
		if (!IsEnabled)
			ApplyLook(
				theme, "TextFillColorDisabledBrush", "ControlFillColorDisabledBrush",
				"ControlStrokeColorDefaultBrush");
		else if (IsChecked != false)
			ApplyLook(
				theme, "TextOnAccentFillColorPrimaryBrush", "AccentFillColorDefaultBrush",
				"AccentFillColorDefaultBrush");
		else
			ApplyLook(
				theme, "TextFillColorPrimaryBrush", "ControlFillColorDefaultBrush",
				"ControlStrokeColorDefaultBrush");
	}
}
