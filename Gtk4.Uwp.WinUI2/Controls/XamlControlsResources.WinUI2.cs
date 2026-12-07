namespace Microsoft.UI.Xaml.Controls
{
	using DependencyProperty = global::Windows.UI.Xaml.DependencyProperty;
	using PropertyMetadata = global::Windows.UI.Xaml.PropertyMetadata;

	/// <summary>
	/// The version of the WinUI 2 styles. The layer has one set of Fluent styles; Version1 and WinUI_2dot5 switch the
	/// corner radius resources to the pre-2.6 radii (ControlCornerRadius 2, OverlayCornerRadius 4). Other old-style differences are not modelled.
	/// </summary>
	public sealed partial class XamlControlsResources
	{
		public static DependencyProperty ControlsResourcesVersionProperty { get; } = DependencyProperty.Register(
			nameof(ControlsResourcesVersion), typeof(ControlsResourcesVersion), typeof(XamlControlsResources),
			new PropertyMetadata(ControlsResourcesVersion.Version2, (d, e) => ((XamlControlsResources)d).RefreshStyles()));

		public static DependencyProperty VersionProperty { get; } = DependencyProperty.Register(
			nameof(Version), typeof(StylesVersion), typeof(XamlControlsResources),
			new PropertyMetadata(StylesVersion.Latest, (d, e) => ((XamlControlsResources)d).RefreshStyles()));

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

		void RefreshStyles() => UseVersion1Corners =
			ControlsResourcesVersion == ControlsResourcesVersion.Version1 || Version == StylesVersion.WinUI_2dot5;
	}
}
