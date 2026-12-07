namespace Microsoft.UI.Xaml.Controls
{
	using DependencyProperty = global::Windows.UI.Xaml.DependencyProperty;
	using PropertyMetadata = global::Windows.UI.Xaml.PropertyMetadata;

	/// <summary>
	/// The version of the WinUI 2 styles. The layer has one set of Fluent resources, so the value is stored and bindable
	/// and does not switch styles.
	/// </summary>
	public sealed partial class XamlControlsResources
	{
		public static DependencyProperty ControlsResourcesVersionProperty { get; } = DependencyProperty.Register(
			nameof(ControlsResourcesVersion), typeof(ControlsResourcesVersion), typeof(XamlControlsResources),
			new PropertyMetadata(ControlsResourcesVersion.Version2));

		public static DependencyProperty VersionProperty { get; } = DependencyProperty.Register(
			nameof(Version), typeof(StylesVersion), typeof(XamlControlsResources),
			new PropertyMetadata(StylesVersion.Latest));

		public ControlsResourcesVersion ControlsResourcesVersion
		{
			get => (ControlsResourcesVersion)GetValue(ControlsResourcesVersionProperty);
			set => SetValue(ControlsResourcesVersionProperty, value);
		}

		public StylesVersion Version
		{
			get => (StylesVersion)GetValue(VersionProperty);
			set => SetValue(VersionProperty, value);
		}
	}
}
