namespace Microsoft.UI.Xaml.Automation;

/// <summary>
/// An annotation attached to an element (a comment, a spelling error) that points at the element carrying the
/// annotation's content. Put in <see cref="AutomationProperties.GetAnnotations"/>; the peer reports it through
/// <see cref="Peers.AutomationPeer.GetAnnotations"/>.
/// </summary>
public sealed class AutomationAnnotation : DependencyObject
{
	public AutomationAnnotation()
	{
	}

	public AutomationAnnotation(AnnotationType type)
	{
		Type = type;
	}

	public AutomationAnnotation(AnnotationType type, UIElement element)
	{
		Type = type;
		Element = element;
	}

	public static DependencyProperty ElementProperty { get; } = DependencyProperty.Register(
		nameof(Element), typeof(UIElement), typeof(AutomationAnnotation), new PropertyMetadata(null!));

	public static DependencyProperty TypeProperty { get; } = DependencyProperty.Register(
		nameof(Type), typeof(AnnotationType), typeof(AutomationAnnotation),
		new PropertyMetadata(AnnotationType.Unknown));

	public UIElement Element
	{
		get => (UIElement)GetValue(ElementProperty);
		set => SetValue(ElementProperty, value);
	}

	public AnnotationType Type
	{
		get => (AnnotationType)GetValue(TypeProperty);
		set => SetValue(TypeProperty, value);
	}
}
