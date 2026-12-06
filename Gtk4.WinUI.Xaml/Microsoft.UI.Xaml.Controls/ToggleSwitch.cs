using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

public sealed partial class ToggleSwitch : Control
{
	RoutedEventHandler? _toggled;

	public ToggleSwitch()
	{
		HorizontalContentAlignment = HorizontalAlignment.Left;
		Switch.UserToggled += on =>
		{
			if (IsOn != on)
				IsOn = on;
		};
		Tapped += (s, e) =>
		{
			if (IsEnabled && !e.Handled)
			{
				e.Handled = true;
				IsOn = !IsOn;
			}
		};
		KeyUp += (s, e) =>
		{
			if (IsEnabled && !e.Handled
				&& (e.Key == global::Windows.System.VirtualKey.Space || e.Key == global::Windows.System.VirtualKey.GamepadA))
			{
				e.Handled = true;
				IsOn = !IsOn;
			}
		};
		ApplyFluentLook(ThemeResources.LookupTheme);
		Configure();
	}

	public static DependencyProperty IsOnProperty { get; } = DependencyProperty.Register(
		nameof(IsOn), typeof(bool), typeof(ToggleSwitch), new PropertyMetadata(false));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(ToggleSwitch), new PropertyMetadata(null!));

	public static DependencyProperty OnContentProperty { get; } = DependencyProperty.Register(
		nameof(OnContent), typeof(object), typeof(ToggleSwitch), new PropertyMetadata("On"));

	public static DependencyProperty OffContentProperty { get; } = DependencyProperty.Register(
		nameof(OffContent), typeof(object), typeof(ToggleSwitch), new PropertyMetadata("Off"));

	public bool IsOn
	{
		get => (bool)GetValue(IsOnProperty);
		set => SetValue(IsOnProperty, value);
	}

	/// <summary>A string (or an object shown through ToString); a template-drawn header needs DataTemplate.</summary>
	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public object OnContent
	{
		get => GetValue(OnContentProperty);
		set => SetValue(OnContentProperty, value);
	}

	public object OffContent
	{
		get => GetValue(OffContentProperty);
		set => SetValue(OffContentProperty, value);
	}

	public event RoutedEventHandler Toggled
	{
		add => _toggled += value;
		remove => _toggled -= value;
	}

	internal override Wpf.FrameworkElement CreatePeer() => new SwitchPeer();

	SwitchPeer Switch => (SwitchPeer)Peer;

	void Configure() => Switch.Configure(IsOn);

	internal override void OnAcceleratorDefault() => IsOn = !IsOn;

	/// <summary>The check state lives in its own groups, next to the common one: On/Off and the shown content.</summary>
	internal override void UpdateExtraStates(bool useTransitions)
	{
		VisualStateManager.GoToState(this, IsOn ? "On" : "Off", useTransitions);
		VisualStateManager.GoToState(this, IsOn ? "OnContent" : "OffContent", useTransitions);
	}

	protected override void OnApplyTemplate() => UpdateHeaderVisibility();

	/// <summary>The header shows only when there is one, as in the real template.</summary>
	void UpdateHeaderVisibility()
	{
		if (GetTemplateChild("HeaderContentPresenter") is UIElement header)
			header.Visibility = Header != null ? Visibility.Visible : Visibility.Collapsed;
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == IsOnProperty || dp == OnContentProperty || dp == OffContentProperty)
			Configure();
		if (dp == HeaderProperty)
			UpdateHeaderVisibility();
		if (dp == IsOnProperty)
		{
			UpdateVisualState(true);
			_toggled?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
		}
	}

	internal override void ApplyFluentLook(ElementTheme theme) => ApplyLook(
		theme, IsEnabled ? "TextFillColorPrimaryBrush" : "TextFillColorDisabledBrush", null, null);
}
