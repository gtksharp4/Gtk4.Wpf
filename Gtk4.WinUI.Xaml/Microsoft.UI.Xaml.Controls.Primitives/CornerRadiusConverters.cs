using Microsoft.UI.Xaml.Data;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>Which corners of a <see cref="CornerRadius"/> a <see cref="CornerRadiusFilterConverter"/> keeps.</summary>
public enum CornerRadiusFilterKind
{
	None = 0,
	Top = 1,
	Right = 2,
	Bottom = 3,
	Left = 4,
	TopLeftValue = 5,
	BottomRightValue = 6,
}

/// <summary>Which side thicknesses a <see cref="CornerRadiusToThicknessConverter"/> takes from which corner.</summary>
public enum CornerRadiusToThicknessConverterKind
{
	FilterTopAndBottomFromLeft = 0,
	FilterTopAndBottomFromRight = 1,
	FilterLeftAndRightFromTop = 2,
	FilterLeftAndRightFromBottom = 3,
	FilterTopFromTopLeft = 4,
	FilterTopFromTopRight = 5,
	FilterRightFromTopRight = 6,
	FilterRightFromBottomRight = 7,
	FilterBottomFromBottomRight = 8,
	FilterBottomFromBottomLeft = 9,
	FilterLeftFromBottomLeft = 10,
	FilterLeftFromTopLeft = 11,
}

/// <summary>
/// Keeps the corners of a <see cref="CornerRadius"/> that belong to one side (Top, Right, Bottom or Left), zeroing
/// the others, and multiplies the result by <see cref="Scale"/>. With TopLeftValue or BottomRightValue it returns that
/// single corner, scaled, as a double. Only the forward direction exists, as in WinUI.
/// </summary>
public sealed class CornerRadiusFilterConverter : DependencyObject, IValueConverter
{
	public CornerRadiusFilterConverter()
	{
	}

	public static DependencyProperty FilterProperty { get; } = DependencyProperty.Register(
		nameof(Filter), typeof(CornerRadiusFilterKind), typeof(CornerRadiusFilterConverter),
		new PropertyMetadata(CornerRadiusFilterKind.None));

	public static DependencyProperty ScaleProperty { get; } = DependencyProperty.Register(
		nameof(Scale), typeof(double), typeof(CornerRadiusFilterConverter), new PropertyMetadata(1.0));

	public CornerRadiusFilterKind Filter
	{
		get => (CornerRadiusFilterKind)GetValue(FilterProperty);
		set => SetValue(FilterProperty, value);
	}

	public double Scale
	{
		get => (double)GetValue(ScaleProperty);
		set => SetValue(ScaleProperty, value);
	}

	public object Convert(object value, global::System.Type targetType, object parameter, string language)
	{
		var radius = value is CornerRadius r ? r : default;
		double scale = Scale;
		switch (Filter)
		{
			case CornerRadiusFilterKind.Top:
				return new CornerRadius(radius.TopLeft * scale, radius.TopRight * scale, 0, 0);
			case CornerRadiusFilterKind.Right:
				return new CornerRadius(0, radius.TopRight * scale, radius.BottomRight * scale, 0);
			case CornerRadiusFilterKind.Bottom:
				return new CornerRadius(0, 0, radius.BottomRight * scale, radius.BottomLeft * scale);
			case CornerRadiusFilterKind.Left:
				return new CornerRadius(radius.TopLeft * scale, 0, 0, radius.BottomLeft * scale);
			case CornerRadiusFilterKind.TopLeftValue:
				return radius.TopLeft * scale;
			case CornerRadiusFilterKind.BottomRightValue:
				return radius.BottomRight * scale;
			default:
				return new CornerRadius(
					radius.TopLeft * scale, radius.TopRight * scale, radius.BottomRight * scale, radius.BottomLeft * scale);
		}
	}

	public object ConvertBack(object value, global::System.Type targetType, object parameter, string language) =>
		throw new global::System.NotImplementedException();
}

/// <summary>
/// Turns a <see cref="CornerRadius"/> into a <see cref="Thickness"/>: the side or sides named by
/// <see cref="ConversionKind"/> take the radius of the named corner, scaled by <see cref="Multiplier"/>, and the other
/// sides are 0. Only the forward direction exists, as in WinUI.
/// </summary>
public sealed class CornerRadiusToThicknessConverter : DependencyObject, IValueConverter
{
	public CornerRadiusToThicknessConverter()
	{
	}

	public static DependencyProperty ConversionKindProperty { get; } = DependencyProperty.Register(
		nameof(ConversionKind), typeof(CornerRadiusToThicknessConverterKind), typeof(CornerRadiusToThicknessConverter),
		new PropertyMetadata(CornerRadiusToThicknessConverterKind.FilterTopAndBottomFromLeft));

	public static DependencyProperty MultiplierProperty { get; } = DependencyProperty.Register(
		nameof(Multiplier), typeof(double), typeof(CornerRadiusToThicknessConverter), new PropertyMetadata(1.0));

	public CornerRadiusToThicknessConverterKind ConversionKind
	{
		get => (CornerRadiusToThicknessConverterKind)GetValue(ConversionKindProperty);
		set => SetValue(ConversionKindProperty, value);
	}

	public double Multiplier
	{
		get => (double)GetValue(MultiplierProperty);
		set => SetValue(MultiplierProperty, value);
	}

	public object Convert(object value, global::System.Type targetType, object parameter, string language)
	{
		var radius = value is CornerRadius r ? r : default;
		double m = Multiplier;
		return ConversionKind switch
		{
			CornerRadiusToThicknessConverterKind.FilterTopAndBottomFromLeft =>
				new Thickness(0, radius.TopLeft * m, 0, radius.BottomLeft * m),
			CornerRadiusToThicknessConverterKind.FilterTopAndBottomFromRight =>
				new Thickness(0, radius.TopRight * m, 0, radius.BottomRight * m),
			CornerRadiusToThicknessConverterKind.FilterLeftAndRightFromTop =>
				new Thickness(radius.TopLeft * m, 0, radius.TopRight * m, 0),
			CornerRadiusToThicknessConverterKind.FilterLeftAndRightFromBottom =>
				new Thickness(radius.BottomLeft * m, 0, radius.BottomRight * m, 0),
			CornerRadiusToThicknessConverterKind.FilterTopFromTopLeft => new Thickness(0, radius.TopLeft * m, 0, 0),
			CornerRadiusToThicknessConverterKind.FilterTopFromTopRight => new Thickness(0, radius.TopRight * m, 0, 0),
			CornerRadiusToThicknessConverterKind.FilterRightFromTopRight => new Thickness(0, 0, radius.TopRight * m, 0),
			CornerRadiusToThicknessConverterKind.FilterRightFromBottomRight =>
				new Thickness(0, 0, radius.BottomRight * m, 0),
			CornerRadiusToThicknessConverterKind.FilterBottomFromBottomRight =>
				new Thickness(0, 0, 0, radius.BottomRight * m),
			CornerRadiusToThicknessConverterKind.FilterBottomFromBottomLeft =>
				new Thickness(0, 0, 0, radius.BottomLeft * m),
			CornerRadiusToThicknessConverterKind.FilterLeftFromBottomLeft =>
				new Thickness(radius.BottomLeft * m, 0, 0, 0),
			CornerRadiusToThicknessConverterKind.FilterLeftFromTopLeft => new Thickness(radius.TopLeft * m, 0, 0, 0),
			_ => default(Thickness),
		};
	}

	public object ConvertBack(object value, global::System.Type targetType, object parameter, string language) =>
		throw new global::System.NotImplementedException();
}
