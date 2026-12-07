using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using global::Windows.UI.Text;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// SelectAll and the members the engine's password entry has no behaviour for. Description and HeaderTemplate follow
/// the Header convention of the layer (drawn only by a custom ControlTemplate); the others are stored.
/// </summary>
public sealed partial class PasswordBox
{
	public static DependencyProperty DescriptionProperty { get; } = DependencyProperty.Register(
		nameof(Description), typeof(object), typeof(PasswordBox), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(PasswordBox), new PropertyMetadata(null!));

	public static DependencyProperty InputScopeProperty { get; } = DependencyProperty.Register(
		nameof(InputScope), typeof(InputScope), typeof(PasswordBox), new PropertyMetadata(null!));

	public static DependencyProperty PreventKeyboardDisplayOnProgrammaticFocusProperty { get; } =
		DependencyProperty.Register(nameof(PreventKeyboardDisplayOnProgrammaticFocus), typeof(bool),
			typeof(PasswordBox), new PropertyMetadata(false));

	public static DependencyProperty SelectionFlyoutProperty { get; } = DependencyProperty.Register(
		nameof(SelectionFlyout), typeof(FlyoutBase), typeof(PasswordBox), new PropertyMetadata(null!));

	public static DependencyProperty SelectionHighlightColorProperty { get; } = DependencyProperty.Register(
		nameof(SelectionHighlightColor), typeof(SolidColorBrush), typeof(PasswordBox), new PropertyMetadata(null!));

	public static DependencyProperty TextReadingOrderProperty { get; } = DependencyProperty.Register(
		nameof(TextReadingOrder), typeof(TextReadingOrder), typeof(PasswordBox),
		new PropertyMetadata(TextReadingOrder.Default));

	/// <summary>Stored: drawn only by a custom ControlTemplate, like Header.</summary>
	public object Description
	{
		get => GetValue(DescriptionProperty);
		set => SetValue(DescriptionProperty, value);
	}

	/// <summary>Stored: drawn only by a custom ControlTemplate, like Header.</summary>
	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	/// <summary>Stored: there is no on-screen keyboard to steer.</summary>
	public InputScope InputScope
	{
		get => (InputScope)GetValue(InputScopeProperty);
		set => SetValue(InputScopeProperty, value);
	}

	/// <summary>Stored: there is no on-screen keyboard.</summary>
	public bool PreventKeyboardDisplayOnProgrammaticFocus
	{
		get => (bool)GetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty);
		set => SetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty, value);
	}

	/// <summary>Stored: the layer has no touch selection to show it for.</summary>
	public FlyoutBase SelectionFlyout
	{
		get => (FlyoutBase)GetValue(SelectionFlyoutProperty);
		set => SetValue(SelectionFlyoutProperty, value);
	}

	/// <summary>Stored: the selection colour of the GTK password entry is not set by the layer.</summary>
	public SolidColorBrush SelectionHighlightColor
	{
		get => (SolidColorBrush)GetValue(SelectionHighlightColorProperty);
		set => SetValue(SelectionHighlightColorProperty, value);
	}

	/// <summary>Stored: the GTK password entry has no reading-order control.</summary>
	public TextReadingOrder TextReadingOrder
	{
		get => (TextReadingOrder)GetValue(TextReadingOrderProperty);
		set => SetValue(TextReadingOrderProperty, value);
	}

	public void SelectAll() => ((RevealPasswordBox)Peer).SelectAllCharacters();
}
