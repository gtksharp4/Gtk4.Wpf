namespace System.Windows;

/// <summary>
/// <see cref="UseLayoutRounding"/>. GTK gap: stored and inherited only; GTK allocates whole pixels already.
/// </summary>
public abstract partial class FrameworkElement
{
	/// <summary>Identifies the UseLayoutRounding property (default false; inherits).</summary>
	public static readonly DependencyProperty UseLayoutRoundingProperty = DependencyProperty.Register(
		nameof(UseLayoutRounding), typeof(bool), typeof(FrameworkElement),
		new FrameworkPropertyMetadata(
			false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.Inherits));

	/// <summary>Gets or sets whether layout results are rounded to whole device pixels.</summary>
	public bool UseLayoutRounding
	{
		get => (bool)GetValue(UseLayoutRoundingProperty)!;
		set => SetValue(UseLayoutRoundingProperty, value);
	}
}
