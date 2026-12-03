using Microsoft.UI.Xaml.Input;

namespace Microsoft.UI.Xaml.Controls;

public partial class TextBox
{
	public static DependencyProperty InputScopeProperty { get; } = DependencyProperty.Register(
		nameof(InputScope), typeof(InputScope), typeof(TextBox), new PropertyMetadata(null!));

	/// <summary>See <see cref="Microsoft.UI.Xaml.Input.InputScope"/>: stored, no on-screen keyboard to steer.</summary>
	public InputScope InputScope
	{
		get => (InputScope)GetValue(InputScopeProperty);
		set => SetValue(InputScopeProperty, value);
	}
}
