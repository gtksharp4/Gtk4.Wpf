using Microsoft.UI.Xaml.Data;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The header template and thumb tooltip converter (stored, like <see cref="Header"/>) and
/// <see cref="IntermediateValue"/>.
/// </summary>
public partial class Slider
{
	bool _userMovedValue;

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(Slider), new PropertyMetadata(null!));

	public static DependencyProperty IntermediateValueProperty { get; } = DependencyProperty.Register(
		nameof(IntermediateValue), typeof(double), typeof(Slider), new PropertyMetadata(0.0));

	public static DependencyProperty ThumbToolTipValueConverterProperty { get; } = DependencyProperty.Register(
		nameof(ThumbToolTipValueConverter), typeof(IValueConverter), typeof(Slider), new PropertyMetadata(null!));

	/// <summary>Stored, like <see cref="Header"/>: the header is drawn by the control template.</summary>
	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	/// <summary>
	/// The value the user's pointer or key put the slider at, before it is snapped to a step or tick; it follows
	/// <see cref="RangeBase.Value"/> when code sets the value.
	/// </summary>
	public double IntermediateValue
	{
		get => (double)GetValue(IntermediateValueProperty);
		set => SetValue(IntermediateValueProperty, value);
	}

	/// <summary>Stored: the layer shows no thumb tooltip (see <see cref="IsThumbToolTipEnabled"/>), so nothing converts.</summary>
	public IValueConverter ThumbToolTipValueConverter
	{
		get => (IValueConverter)GetValue(ThumbToolTipValueConverterProperty);
		set => SetValue(ThumbToolTipValueConverterProperty, value);
	}

	void NoteUserValue(double raw)
	{
		_userMovedValue = true;
		IntermediateValue = global::System.Math.Max(Minimum, global::System.Math.Min(Maximum, raw));
	}

	protected override void OnValueChanged(double oldValue, double newValue)
	{
		base.OnValueChanged(oldValue, newValue);
		if (_userMovedValue)
			_userMovedValue = false;
		else
			IntermediateValue = newValue;
	}
}
