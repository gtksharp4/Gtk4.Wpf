using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

public sealed class ToggleSwitch : Control
{
	RoutedEventHandler? _toggled;

	public ToggleSwitch()
	{
		HorizontalContentAlignment = HorizontalAlignment.Left;
		HorizontalAlignment = HorizontalAlignment.Left; // the default style of the real control
		Switch.UserToggled += on =>
		{
			if (IsOn != on)
				IsOn = on;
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

	void Configure() => Switch.Configure(
		IsOn, Header?.ToString(), (IsOn ? OnContent : OffContent)?.ToString());

	internal override void OnAcceleratorDefault() => IsOn = !IsOn;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == IsOnProperty || dp == HeaderProperty || dp == OnContentProperty || dp == OffContentProperty)
			Configure();
		if (dp == IsOnProperty)
			_toggled?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
	}

	internal override void ApplyFluentLook(ElementTheme theme) => ApplyLook(
		theme, IsEnabled ? "TextFillColorPrimaryBrush" : "TextFillColorDisabledBrush", null, null);
}
