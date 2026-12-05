using System;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>The compiled bindings of a data template instance, as the markup compiler's template component.</summary>
public interface IDataTemplateComponent
{
	void ProcessBindings(object item, int itemIndex, int phase, out int nextPhase);

	void Recycle();
}

public sealed partial class XamlBindingHelper
{
	public static DependencyProperty DataTemplateComponentProperty { get; } = DependencyProperty.RegisterAttached(
		"DataTemplateComponent", typeof(IDataTemplateComponent), typeof(XamlBindingHelper), new PropertyMetadata(null!));

	public static IDataTemplateComponent GetDataTemplateComponent(DependencyObject element) =>
		(IDataTemplateComponent)Require(element).GetValue(DataTemplateComponentProperty);

	public static void SetDataTemplateComponent(DependencyObject element, IDataTemplateComponent value) =>
		Require(element).SetValue(DataTemplateComponentProperty, value);

	/// <summary>
	/// A rendering hint: WinUI stops painting the element until <see cref="ResumeRendering"/> so a template can be
	/// filled without flicker. The GTK engine paints on its own frame clock and has no per-element switch, so the
	/// element keeps rendering; the pair is accepted and has no effect.
	/// </summary>
	public static void SuspendRendering(UIElement target)
	{
		if (target == null) throw new ArgumentNullException(nameof(target));
	}

	/// <summary>Ends <see cref="SuspendRendering"/>; has no effect (see there).</summary>
	public static void ResumeRendering(UIElement target)
	{
		if (target == null) throw new ArgumentNullException(nameof(target));
	}

	static DependencyObject Require(DependencyObject element) =>
		element ?? throw new ArgumentNullException(nameof(element));
}
