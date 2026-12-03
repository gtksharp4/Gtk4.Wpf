using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The default-style values of the TextBox and ToggleSwitch that the real generic.xaml sets and a control must not
/// hold as local values: a user style or <c>ClearValue</c> sees them as defaults.
/// </summary>
[GenericStyleProvider]
static class InputDefaultStyles
{
	static void Register()
	{
		GenericStyles.Register(typeof(TextBox), () =>
		{
			var style = new Style(typeof(TextBox));
			style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 32.0)); // TextControlThemeMinHeight
			return style;
		});
		GenericStyles.Register(typeof(ToggleSwitch), () =>
		{
			var style = new Style(typeof(ToggleSwitch));
			style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
			return style;
		});
	}
}
