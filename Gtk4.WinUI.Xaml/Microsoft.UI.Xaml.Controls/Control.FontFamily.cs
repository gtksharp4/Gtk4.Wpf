using Microsoft.UI.Xaml.Media;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public partial class Control
{
	public static DependencyProperty FontFamilyProperty { get; } = DependencyProperty.Register(
		nameof(FontFamily), typeof(FontFamily), typeof(Control), new PropertyMetadata(FontFamily.XamlAutoFontFamily));

	public FontFamily FontFamily
	{
		get => (FontFamily)GetValue(FontFamilyProperty);
		set => SetValue(FontFamilyProperty, value);
	}

	void ApplyFontFamily(WpfC.Control peer, object? value) => peer.FontFamily = ((FontFamily)value!).ToWpf();
}
