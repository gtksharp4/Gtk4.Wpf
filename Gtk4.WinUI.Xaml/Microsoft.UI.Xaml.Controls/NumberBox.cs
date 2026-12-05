using System;
using System.Globalization;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.Globalization.NumberFormatting;
using Windows.System;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls;

public sealed class NumberBoxValueChangedEventArgs
{
	internal NumberBoxValueChangedEventArgs(double oldValue, double newValue)
	{
		OldValue = oldValue;
		NewValue = newValue;
	}

	public double NewValue { get; }

	public double OldValue { get; }
}

/// <summary>
/// A numeric input: a text box that holds a Value between Minimum and Maximum, with optional spin buttons (Inline, or
/// Compact in a popup while the box has focus), keyboard stepping (Up/Down by SmallChange, PageUp/PageDown by
/// LargeChange), wrapping and simple expressions (+ - * / ^ and parentheses). The text is committed with Enter or when
/// the box loses focus. TextReadingOrder is stored only. Not implemented: the selection flyout, input scopes.
/// </summary>
public partial class NumberBox : Control
{
	TypedEventHandler<NumberBox, NumberBoxValueChangedEventArgs>? _valueChanged;
	TextBox? _input;
	Popup? _popup;
	bool _syncing;
	bool _valueUpdating;
	INumberFormatter2? _defaultFormatter;

	public NumberBox()
	{
		SetValue(NumberFormatterProperty, NumberFormatter);
		RefreshStyle();
	}

	public static DependencyProperty ValueProperty { get; } = DependencyProperty.Register(
		nameof(Value), typeof(double), typeof(NumberBox), new PropertyMetadata(double.NaN, OnValueChanged));

	public static DependencyProperty MinimumProperty { get; } = DependencyProperty.Register(
		nameof(Minimum), typeof(double), typeof(NumberBox), new PropertyMetadata(double.MinValue, OnRangeChanged));

	public static DependencyProperty MaximumProperty { get; } = DependencyProperty.Register(
		nameof(Maximum), typeof(double), typeof(NumberBox), new PropertyMetadata(double.MaxValue, OnRangeChanged));

	public static DependencyProperty SmallChangeProperty { get; } = DependencyProperty.Register(
		nameof(SmallChange), typeof(double), typeof(NumberBox), new PropertyMetadata(1.0));

	public static DependencyProperty LargeChangeProperty { get; } = DependencyProperty.Register(
		nameof(LargeChange), typeof(double), typeof(NumberBox), new PropertyMetadata(10.0));

	public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
		nameof(Text), typeof(string), typeof(NumberBox), new PropertyMetadata(string.Empty, OnTextChanged));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(NumberBox), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(NumberBox), new PropertyMetadata(null!));

	public static DependencyProperty DescriptionProperty { get; } = DependencyProperty.Register(
		nameof(Description), typeof(object), typeof(NumberBox), new PropertyMetadata(null!));

	public static DependencyProperty PlaceholderTextProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderText), typeof(string), typeof(NumberBox), new PropertyMetadata(string.Empty));

	public static DependencyProperty AcceptsExpressionProperty { get; } = DependencyProperty.Register(
		nameof(AcceptsExpression), typeof(bool), typeof(NumberBox), new PropertyMetadata(false));

	public static DependencyProperty IsWrapEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsWrapEnabled), typeof(bool), typeof(NumberBox), new PropertyMetadata(false, OnLookChanged));

	public static DependencyProperty SpinButtonPlacementModeProperty { get; } = DependencyProperty.Register(
		nameof(SpinButtonPlacementMode), typeof(NumberBoxSpinButtonPlacementMode), typeof(NumberBox),
		new PropertyMetadata(NumberBoxSpinButtonPlacementMode.Hidden, OnLookChanged));

	public static DependencyProperty ValidationModeProperty { get; } = DependencyProperty.Register(
		nameof(ValidationMode), typeof(NumberBoxValidationMode), typeof(NumberBox),
		new PropertyMetadata(NumberBoxValidationMode.InvalidInputOverwritten));

	public static DependencyProperty NumberFormatterProperty { get; } = DependencyProperty.Register(
		nameof(NumberFormatter), typeof(INumberFormatter2), typeof(NumberBox), new PropertyMetadata(null!, OnFormatterChanged));

	public static DependencyProperty SelectionFlyoutProperty { get; } = DependencyProperty.Register(
		nameof(SelectionFlyout), typeof(FlyoutBase), typeof(NumberBox), new PropertyMetadata(null!));

	public static DependencyProperty SelectionHighlightColorProperty { get; } = DependencyProperty.Register(
		nameof(SelectionHighlightColor), typeof(SolidColorBrush), typeof(NumberBox), new PropertyMetadata(null!));

	public static DependencyProperty PreventKeyboardDisplayOnProgrammaticFocusProperty { get; } =
		DependencyProperty.Register(nameof(PreventKeyboardDisplayOnProgrammaticFocus), typeof(bool), typeof(NumberBox),
			new PropertyMetadata(false));

	public double Value
	{
		get => (double)GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}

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

	/// <summary>The text shown, formatted from <see cref="Value"/>; set it to enter a value as text.</summary>
	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value ?? string.Empty);
	}

	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	public object Description
	{
		get => GetValue(DescriptionProperty);
		set => SetValue(DescriptionProperty, value);
	}

	public string PlaceholderText
	{
		get => (string)GetValue(PlaceholderTextProperty);
		set => SetValue(PlaceholderTextProperty, value ?? string.Empty);
	}

	public bool AcceptsExpression
	{
		get => (bool)GetValue(AcceptsExpressionProperty);
		set => SetValue(AcceptsExpressionProperty, value);
	}

	/// <summary>Whether stepping past Maximum goes to Minimum and the other way round.</summary>
	public bool IsWrapEnabled
	{
		get => (bool)GetValue(IsWrapEnabledProperty);
		set => SetValue(IsWrapEnabledProperty, value);
	}

	public NumberBoxSpinButtonPlacementMode SpinButtonPlacementMode
	{
		get => (NumberBoxSpinButtonPlacementMode)GetValue(SpinButtonPlacementModeProperty);
		set => SetValue(SpinButtonPlacementModeProperty, value);
	}

	public NumberBoxValidationMode ValidationMode
	{
		get => (NumberBoxValidationMode)GetValue(ValidationModeProperty);
		set => SetValue(ValidationModeProperty, value);
	}

	/// <summary>Formats the value for the text; when it is also an <see cref="INumberParser"/> it parses the input.</summary>
	public INumberFormatter2 NumberFormatter
	{
		get => (INumberFormatter2)GetValue(NumberFormatterProperty) ?? (_defaultFormatter ??= new DecimalFormatter());
		set => SetValue(NumberFormatterProperty, value);
	}

	public FlyoutBase SelectionFlyout
	{
		get => (FlyoutBase)GetValue(SelectionFlyoutProperty);
		set => SetValue(SelectionFlyoutProperty, value);
	}

	public SolidColorBrush SelectionHighlightColor
	{
		get => (SolidColorBrush)GetValue(SelectionHighlightColorProperty);
		set => SetValue(SelectionHighlightColorProperty, value);
	}

	public bool PreventKeyboardDisplayOnProgrammaticFocus
	{
		get => (bool)GetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty);
		set => SetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty, value);
	}

	public event TypedEventHandler<NumberBox, NumberBoxValueChangedEventArgs> ValueChanged
	{
		add => _valueChanged += value;
		remove => _valueChanged -= value;
	}

	protected override void OnApplyTemplate()
	{
		base.OnApplyTemplate();
		_input = GetTemplateChild("InputBox") as TextBox;
		_popup = GetTemplateChild("UpDownPopup") as Popup;
		if (_input != null)
		{
			_input.LostFocus += (s, e) => Commit();
			_input.GotFocus += (s, e) => UpdatePopup();
			_input.LostFocus += (s, e) => UpdatePopup();
		}
		Hook("UpSpinButton", +1, false);
		Hook("DownSpinButton", -1, false);
		Hook("PopupUpSpinButton", +1, false);
		Hook("PopupDownSpinButton", -1, false);
		PushText();
		UpdateVisualState(false);
	}

	void Hook(string name, int direction, bool large)
	{
		if (GetTemplateChild(name) is RepeatButton button)
			button.Click += (s, e) => Step(direction * (large ? LargeChange : SmallChange));
	}

	void UpdatePopup()
	{
		if (_popup == null || _input == null || _popup.XamlRoot == null)
			return;
		bool open = SpinButtonPlacementMode == NumberBoxSpinButtonPlacementMode.Compact && IsEnabled
			&& _input.FocusState != FocusState.Unfocused;
		if (_popup.IsOpen != open)
		{
			_popup.PlacementTarget = _input;
			_popup.IsOpen = open;
		}
	}

	internal TextBox? InputBox => _input;

	/// <summary>Reads the text of the input box into <see cref="Value"/>; invalid text follows <see cref="ValidationMode"/>.</summary>
	internal void Commit()
	{
		if (_input == null || _syncing)
			return;
		string text = _input.Text ?? string.Empty;
		if (text == Text)
			return;
		SetValue(TextProperty, text);
	}

	internal void Step(double delta)
	{
		Commit();
		if (double.IsNaN(Value))
			return;
		double next = Value + delta;
		if (IsWrapEnabled)
		{
			if (next > Maximum)
				next = Minimum;
			else if (next < Minimum)
				next = Maximum;
		}
		Value = next;
	}

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Handled || !IsEnabled)
			return;
		e.Handled = HandleKey(e.Key);
	}

	internal bool HandleKey(VirtualKey key)
	{
		switch (key)
		{
			case VirtualKey.Up: Step(SmallChange); return true;
			case VirtualKey.Down: Step(-SmallChange); return true;
			case VirtualKey.PageUp: Step(LargeChange); return true;
			case VirtualKey.PageDown: Step(-LargeChange); return true;
			case VirtualKey.Enter: Commit(); return true;
			case VirtualKey.Escape:
				PushText();
				return true;
			default: return false;
		}
	}

	string Format(double value) => double.IsNaN(value) ? string.Empty : NumberFormatter.FormatDouble(value);

	double? Parse(string text)
	{
		text = text.Trim();
		if (text.Length == 0)
			return double.NaN;
		double? plain = NumberFormatter is INumberParser parser
			? parser.ParseDouble(text)
			: double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out double v) ? v : (double?)null;
		if (plain.HasValue || !AcceptsExpression)
			return plain;
		return NumberExpression.TryEvaluate(text, t => NumberFormatter is INumberParser p ? p.ParseDouble(t) : null);
	}

	void PushText()
	{
		if (_input == null)
			return;
		_syncing = true;
		try { _input.Text = Text; }
		finally { _syncing = false; }
	}

	static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var box = (NumberBox)d;
		if (box._valueUpdating)
			return;
		double old = (double)e.OldValue;
		double value = (double)e.NewValue;
		box._valueUpdating = true;
		try
		{
			// Coerce in place; the event reports the value before the set and the one the box ends up with.
			if (!double.IsNaN(value) && (value > box.Maximum || value < box.Minimum))
			{
				value = Math.Max(box.Minimum, Math.Min(box.Maximum, value));
				box.Value = value;
			}
			box._syncing = true;
			try { box.Text = box.Format(value); }
			finally { box._syncing = false; }
			box.PushText();
			box.UpdateVisualState(false);
			bool same = old.Equals(value) || (double.IsNaN(old) && double.IsNaN(value));
			if (!same)
				box._valueChanged?.Invoke(box, new NumberBoxValueChangedEventArgs(old, value));
		}
		finally { box._valueUpdating = false; }
	}

	static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var box = (NumberBox)d;
		double value = box.Value;
		if (!double.IsNaN(value) && (value > box.Maximum || value < box.Minimum))
			box.Value = Math.Max(box.Minimum, Math.Min(box.Maximum, value));
		box.UpdateVisualState(false);
	}

	static void OnFormatterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var box = (NumberBox)d;
		if (e.NewValue is null)
			return;
		box._syncing = true;
		try { box.Text = box.Format(box.Value); }
		finally { box._syncing = false; }
		box.PushText();
	}

	static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var box = (NumberBox)d;
		if (box._syncing)
		{
			box.PushText();
			return;
		}
		double? parsed = box.Parse((string)e.NewValue);
		if (parsed.HasValue)
		{
			double value = parsed.Value;
			if (!double.IsNaN(value))
				value = Math.Max(box.Minimum, Math.Min(box.Maximum, value));
			if (value.Equals(box.Value))
			{
				box._syncing = true;
				try { box.Text = box.Format(value); }
				finally { box._syncing = false; }
				box.PushText();
			}
			else
				box.Value = value;
		}
		else if (box.ValidationMode == NumberBoxValidationMode.InvalidInputOverwritten)
		{
			box._syncing = true;
			try { box.Text = box.Format(box.Value); }
			finally { box._syncing = false; }
			box.PushText();
		}
	}

	static void OnLookChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((NumberBox)d).UpdateVisualState(false);

	internal override void UpdateVisualState(bool useTransitions)
	{
		if (VisualStateRoot == null)
			return;
		VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", useTransitions);
		VisualStateManager.GoToState(
			this, SpinButtonPlacementMode == NumberBoxSpinButtonPlacementMode.Inline ? "SpinButtonsVisible"
				: SpinButtonPlacementMode == NumberBoxSpinButtonPlacementMode.Compact ? "SpinButtonsPopup"
				: "SpinButtonsCollapsed", useTransitions);
		double value = Value;
		bool canUp = !IsWrapEnabled ? double.IsNaN(value) || value < Maximum : true;
		bool canDown = !IsWrapEnabled ? double.IsNaN(value) || value > Minimum : true;
		VisualStateManager.GoToState(this, canUp ? "UpSpinButtonEnabled" : "UpSpinButtonDisabled", useTransitions);
		VisualStateManager.GoToState(this, canDown ? "DownSpinButtonEnabled" : "DownSpinButtonDisabled", useTransitions);
	}
}
