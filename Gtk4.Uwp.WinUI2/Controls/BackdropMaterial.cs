namespace Microsoft.UI.Xaml.Controls
{
	using DependencyObject = global::Windows.UI.Xaml.DependencyObject;
	using DependencyProperty = global::Windows.UI.Xaml.DependencyProperty;
	using PropertyMetadata = global::Windows.UI.Xaml.PropertyMetadata;
	using WinControl = global::Windows.UI.Xaml.Controls.Control;

	/// <summary>
	/// Asks for the system backdrop material behind a root or page. The attached value is stored; GTK has no
	/// translucent window material, so the background stays as the page sets it.
	/// </summary>
	public sealed class BackdropMaterial : DependencyObject
	{
		internal BackdropMaterial()
		{
		}

		public static DependencyProperty ApplyToRootOrPageBackgroundProperty { get; } = DependencyProperty.RegisterAttached(
			"ApplyToRootOrPageBackground", typeof(bool), typeof(BackdropMaterial), new PropertyMetadata(false));

		public static bool GetApplyToRootOrPageBackground(WinControl element) =>
			(bool)element.GetValue(ApplyToRootOrPageBackgroundProperty);

		public static void SetApplyToRootOrPageBackground(WinControl element, bool value) =>
			element.SetValue(ApplyToRootOrPageBackgroundProperty, value);
	}
}
