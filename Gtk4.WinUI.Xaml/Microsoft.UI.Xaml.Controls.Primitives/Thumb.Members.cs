namespace Microsoft.UI.Xaml.Controls.Primitives;

public sealed partial class Thumb
{
	public static DependencyProperty IsDraggingProperty { get; } = DependencyProperty.Register(
		nameof(IsDragging), typeof(bool), typeof(Thumb), new PropertyMetadata(false));

	internal override bool TryGetComputed(DependencyProperty dp, out object? value)
	{
		value = IsDragging;
		return dp == IsDraggingProperty || base.TryGetComputed(dp, out value);
	}
}
