namespace Microsoft.UI.Xaml.Controls;

public partial class Panel
{
	public static DependencyProperty IsItemsHostProperty { get; } = DependencyProperty.Register(
		nameof(IsItemsHost), typeof(bool), typeof(Panel), new PropertyMetadata(false));

	/// <summary>True while the panel is the items panel of an <see cref="ItemsControl"/>.</summary>
	public bool IsItemsHost => (bool)GetValue(IsItemsHostProperty);

	internal void SetItemsHost(bool value) => SetValue(IsItemsHostProperty, value);
}
