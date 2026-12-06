namespace Microsoft.UI.Xaml.Controls;

/// <summary>The read-only look values of an InfoBadge: the icon element and the corner radius.</summary>
public class InfoBadgeTemplateSettings : DependencyObject
{
	public InfoBadgeTemplateSettings()
	{
	}

	public static DependencyProperty IconElementProperty { get; } = DependencyProperty.Register(
		nameof(IconElement), typeof(IconElement), typeof(InfoBadgeTemplateSettings), new PropertyMetadata(null!));

	public static DependencyProperty InfoBadgeCornerRadiusProperty { get; } = DependencyProperty.Register(
		nameof(InfoBadgeCornerRadius), typeof(CornerRadius), typeof(InfoBadgeTemplateSettings),
		new PropertyMetadata(default(CornerRadius)));

	public IconElement IconElement
	{
		get => (IconElement)GetValue(IconElementProperty);
		set => SetValue(IconElementProperty, value);
	}

	public CornerRadius InfoBadgeCornerRadius
	{
		get => (CornerRadius)GetValue(InfoBadgeCornerRadiusProperty);
		set => SetValue(InfoBadgeCornerRadiusProperty, value);
	}
}

/// <summary>
/// A small badge: a dot (no Value, no IconSource), a number (Value of 0 or more) or an icon (IconSource), in a pill
/// filled with Background (default: the attention colour) and with Foreground text. The InfoBadge styles of the Fluent
/// resources (for example CriticalValueInfoBadgeStyle) are not provided; set Background and Foreground instead.
/// </summary>
public class InfoBadge : Control
{
	readonly Border _pill = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
	readonly TextBlock _text = new TextBlock
	{
		FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
		FontWeight = new global::Windows.UI.Text.FontWeight(600),
	};
	readonly InfoBadgeTemplateSettings _settings = new InfoBadgeTemplateSettings();

	public InfoBadge()
	{
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _pill);
		HorizontalAlignment = HorizontalAlignment.Center;
		VerticalAlignment = VerticalAlignment.Center;
		Update();
	}

	public static DependencyProperty IconSourceProperty { get; } = DependencyProperty.Register(
		nameof(IconSource), typeof(IconSource), typeof(InfoBadge), new PropertyMetadata(null!));

	public static DependencyProperty TemplateSettingsProperty { get; } = DependencyProperty.Register(
		nameof(TemplateSettings), typeof(InfoBadgeTemplateSettings), typeof(InfoBadge), new PropertyMetadata(null!));

	public static DependencyProperty ValueProperty { get; } = DependencyProperty.Register(
		nameof(Value), typeof(int), typeof(InfoBadge), new PropertyMetadata(-1));

	public IconSource IconSource
	{
		get => (IconSource)GetValue(IconSourceProperty);
		set => SetValue(IconSourceProperty, value);
	}

	public InfoBadgeTemplateSettings TemplateSettings => _settings;

	/// <summary>The number shown; -1 (the default) shows none.</summary>
	public int Value
	{
		get => (int)GetValue(ValueProperty);
		set
		{
			if (value < -1)
				throw new global::System.ArgumentOutOfRangeException(nameof(value));
			SetValue(ValueProperty, value);
		}
	}

	internal override global::System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren =>
		new DependencyObject[] { _pill };

	internal override void OnActualThemeChangedCore(ElementTheme theme) => Update();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ValueProperty || dp == IconSourceProperty || dp == BackgroundProperty || dp == ForegroundProperty
			|| dp == FontSizeProperty)
			Update();
	}

	void Update()
	{
		int value = Value;
		var icon = value >= 0 ? null : IconSourceElements.Create(IconSource) as IconElement;
		_settings.IconElement = icon!;
		if (value >= 0)
		{
			_text.Text = value.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
			_pill.Child = _text;
			_pill.Height = 16;
			_pill.Width = double.NaN;
			_pill.MinWidth = 16;
			_pill.Padding = new Thickness(4, 0, 4, 0);
		}
		else if (icon != null)
		{
			icon.TextPeer.FontSize = 10;
			_pill.Child = icon;
			_pill.Width = _pill.Height = 16;
			_pill.MinWidth = 16;
			_pill.Padding = new Thickness(0);
		}
		else
		{
			_pill.Child = null!;
			_pill.Width = _pill.Height = 6;
			_pill.MinWidth = 0;
			_pill.Padding = new Thickness(0);
		}
		var radius = new CornerRadius(_pill.Height / 2);
		_pill.CornerRadius = radius;
		_settings.InfoBadgeCornerRadius = radius;
		_pill.Background = Background ?? FluentBrush.Get(this, "SystemFillColorAttentionBrush");
		var foreground = Foreground ?? FluentBrush.Get(this, "TextOnAccentFillColorPrimaryBrush");
		_text.Foreground = foreground;
		if (icon != null && !icon.HasLocalValue(IconElement.ForegroundProperty))
			icon.Foreground = foreground;
	}
}
