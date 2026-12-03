using Windows.Foundation;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	public static DependencyProperty RenderTransformOriginProperty { get; } = DependencyProperty.Register(
		nameof(RenderTransformOrigin), typeof(Point), typeof(UIElement), new PropertyMetadata(default(Point)));

	/// <summary>The origin of the render transform, relative to the element's bounds; the WPF peer holds it.</summary>
	public Point RenderTransformOrigin
	{
		get => (Point)GetValue(RenderTransformOriginProperty);
		set => SetValue(RenderTransformOriginProperty, value);
	}
}
