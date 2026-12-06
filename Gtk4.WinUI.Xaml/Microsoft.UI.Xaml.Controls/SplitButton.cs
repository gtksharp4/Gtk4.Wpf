using System.Collections.Generic;
using System.Windows.Input;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public sealed class SplitButtonClickEventArgs
{
	internal SplitButtonClickEventArgs()
	{
	}
}

public sealed class ToggleSplitButtonIsCheckedChangedEventArgs
{
	internal ToggleSplitButtonIsCheckedChangedEventArgs()
	{
	}
}

/// <summary>
/// Two buttons side by side: the primary one shows <see cref="ContentControl.Content"/> and raises <see cref="Click"/>
/// (and runs <see cref="Command"/>), the secondary one (a chevron) opens <see cref="Flyout"/> under the whole control.
/// Alt+Down and F4 also open the flyout. The two parts are separate focus targets (the real control has one tab
/// stop).
/// </summary>
public class SplitButton : ContentControl
{
	const string Chevron = "\u2304";

	readonly Grid _grid = new Grid();
	readonly ButtonBase _primary;
	readonly Button _secondary;
	TypedEventHandler<SplitButton, SplitButtonClickEventArgs>? _click;

	public SplitButton() : this(new Button())
	{
	}

	internal SplitButton(ButtonBase primary)
	{
		_primary = primary;
		_secondary = new Button
		{
			Content = new TextBlock { Text = Chevron, FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center },
			Padding = new Thickness(8, 0, 8, 0), MinWidth = 32, Margin = new Thickness(1, 0, 0, 0),
			CornerRadius = new CornerRadius(0, 4, 4, 0),
		};
		_primary.CornerRadius = new CornerRadius(4, 0, 0, 4);
		_primary.HorizontalContentAlignment = HorizontalAlignment.Center;
		_primary.VerticalAlignment = VerticalAlignment.Stretch;
		_secondary.VerticalAlignment = VerticalAlignment.Stretch;
		_grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(_secondary, 1);
		_grid.Children.Add(_primary);
		_grid.Children.Add(_secondary);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _grid);
		_primary.Click += (s, e) => OnPrimaryInvoked();
		_secondary.Click += (s, e) => OpenFlyout();
		HorizontalAlignment = HorizontalAlignment.Left;
	}

	public static DependencyProperty CommandProperty { get; } = DependencyProperty.Register(
		nameof(Command), typeof(ICommand), typeof(SplitButton), new PropertyMetadata(null!));

	public static DependencyProperty CommandParameterProperty { get; } = DependencyProperty.Register(
		nameof(CommandParameter), typeof(object), typeof(SplitButton), new PropertyMetadata(null!));

	public static DependencyProperty FlyoutProperty { get; } = DependencyProperty.Register(
		nameof(Flyout), typeof(FlyoutBase), typeof(SplitButton), new PropertyMetadata(null!));

	public ICommand Command
	{
		get => (ICommand)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	public object CommandParameter
	{
		get => GetValue(CommandParameterProperty);
		set => SetValue(CommandParameterProperty, value);
	}

	/// <summary>The flyout the secondary part (or the Down arrow) opens.</summary>
	public FlyoutBase Flyout
	{
		get => (FlyoutBase)GetValue(FlyoutProperty);
		set => SetValue(FlyoutProperty, value);
	}

	public event TypedEventHandler<SplitButton, SplitButtonClickEventArgs> Click
	{
		add => _click += value;
		remove => _click -= value;
	}

	/// <summary>The part that shows the content and is invoked by a tap.</summary>
	internal ButtonBase Primary => _primary;

	/// <summary>The chevron part that opens the flyout.</summary>
	internal Button Secondary => _secondary;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _grid };

	/// <summary>What invoking the primary part does besides the Command; the toggle variant flips its state.</summary>
	internal virtual void OnPrimaryInvoked()
	{
		_click?.Invoke(this, new SplitButtonClickEventArgs());
	}

	internal override void PresentContent(object? content)
	{
		_primary.ContentTemplate = ContentTemplate;
		_primary.ContentTemplateSelector = ContentTemplateSelector;
		_primary.Content = content!;
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme) => UpdateLook();

	internal virtual void UpdateLook()
	{
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == CommandProperty)
			_primary.Command = (ICommand)value!;
		else if (dp == CommandParameterProperty)
			_primary.CommandParameter = value!;
		else if (dp == PaddingProperty)
			_primary.Padding = (Thickness)value!;
		else if (dp == ForegroundProperty)
			_primary.Foreground = (Media.Brush)value!;
		else if (dp == FontSizeProperty)
			_primary.FontSize = (double)value!;
		else if (dp == CornerRadiusProperty)
		{
			var r = (CornerRadius)value!;
			_primary.CornerRadius = new CornerRadius(r.TopLeft, 0, 0, r.BottomLeft);
			_secondary.CornerRadius = new CornerRadius(0, r.TopRight, r.BottomRight, 0);
		}
		else if (dp == IsEnabledProperty)
		{
			_primary.IsEnabled = (bool)value!;
			_secondary.IsEnabled = (bool)value!;
		}
	}

	protected override void OnKeyDown(Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Handled || !IsEnabled)
			return;
		bool alt = (global::System.Windows.Input.Keyboard.Modifiers & global::System.Windows.Input.ModifierKeys.Alt) != 0;
		if ((e.Key == global::Windows.System.VirtualKey.Down && alt) || e.Key == global::Windows.System.VirtualKey.F4)
		{
			OpenFlyout();
			e.Handled = true;
		}
	}

	internal void OpenFlyout() => Flyout?.ShowAt(this);
}

/// <summary>
/// A <see cref="SplitButton"/> whose primary part is a toggle: invoking it flips <see cref="IsChecked"/> and raises
/// <see cref="IsCheckedChanged"/>, then Click. The secondary part takes the accent colour while checked.
/// </summary>
public class ToggleSplitButton : SplitButton
{
	TypedEventHandler<ToggleSplitButton, ToggleSplitButtonIsCheckedChangedEventArgs>? _isCheckedChanged;
	bool _syncing;

	public ToggleSplitButton() : base(new ToggleButton())
	{
		var toggle = (ToggleButton)Primary;
		toggle.Checked += (s, e) => OnToggleChanged(true);
		toggle.Unchecked += (s, e) => OnToggleChanged(false);
	}

	public static DependencyProperty IsCheckedProperty { get; } = DependencyProperty.Register(
		nameof(IsChecked), typeof(bool), typeof(ToggleSplitButton), new PropertyMetadata(false));

	public bool IsChecked
	{
		get => (bool)GetValue(IsCheckedProperty);
		set => SetValue(IsCheckedProperty, value);
	}

	public event TypedEventHandler<ToggleSplitButton, ToggleSplitButtonIsCheckedChangedEventArgs> IsCheckedChanged
	{
		add => _isCheckedChanged += value;
		remove => _isCheckedChanged -= value;
	}

	// The toggle flips itself; its Checked and Unchecked events reach IsChecked, then Click follows.
	void OnToggleChanged(bool isChecked)
	{
		if (_syncing)
			return;
		_syncing = true;
		try { SetValue(IsCheckedProperty, isChecked); }
		finally { _syncing = false; }
		UpdateLook();
		_isCheckedChanged?.Invoke(this, new ToggleSplitButtonIsCheckedChangedEventArgs());
	}

	internal override void UpdateLook()
	{
		bool on = IsChecked;
		Secondary.Background = on ? FluentBrush.Get(this, "AccentFillColorDefaultBrush") : null!;
		Secondary.Foreground = on ? FluentBrush.Get(this, "TextOnAccentFillColorPrimaryBrush") : null!;
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == IsCheckedProperty && !_syncing)
		{
			_syncing = true;
			try { ((ToggleButton)Primary).IsChecked = (bool)value!; }
			finally { _syncing = false; }
			UpdateLook();
			_isCheckedChanged?.Invoke(this, new ToggleSplitButtonIsCheckedChangedEventArgs());
		}
	}
}

/// <summary>
/// A button that opens its <see cref="Button.Flyout"/> on a click and shows a chevron after its content. There is no
/// separate secondary part.
/// </summary>
public class DropDownButton : Button
{
	readonly StackPanel _row = new StackPanel { Orientation = Orientation.Horizontal };
	readonly ContentPresenter _content = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center };
	readonly TextBlock _chevron = new TextBlock
	{
		Text = "\u2304", FontSize = 14, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
	};

	public DropDownButton()
	{
		_row.Children.Add(_content);
		_row.Children.Add(_chevron);
	}

	internal override void PresentContent(object? value)
	{
		_content.ContentTemplate = ContentTemplate;
		_content.ContentTemplateSelector = ContentTemplateSelector;
		_content.Content = value!;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _row);
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _row };
}
