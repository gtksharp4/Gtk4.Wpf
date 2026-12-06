using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>The contract between a data template's compiled bindings and the control that hosts its content.</summary>
public interface IDataTemplateExtension
{
	void ResetTemplate();

	bool ProcessBinding(uint phase);

	int ProcessBindings(ContainerContentChangingEventArgs arg);
}

public partial class DataTemplate
{
	public static DependencyProperty ExtensionInstanceProperty { get; } = DependencyProperty.RegisterAttached(
		"ExtensionInstance", typeof(IDataTemplateExtension), typeof(DataTemplate), new PropertyMetadata(null!));

	/// <summary>
	/// The extension a template instance registered on its root element. A hosting control may call it; the layer
	/// stores and returns it and does not call it itself (its compiled bindings are refreshed on their own).
	/// </summary>
	public static IDataTemplateExtension GetExtensionInstance(FrameworkElement element) =>
		(IDataTemplateExtension)(element ?? throw new global::System.ArgumentNullException(nameof(element)))
			.GetValue(ExtensionInstanceProperty);

	public static void SetExtensionInstance(FrameworkElement element, IDataTemplateExtension value) =>
		(element ?? throw new global::System.ArgumentNullException(nameof(element))).SetValue(ExtensionInstanceProperty, value);
}
