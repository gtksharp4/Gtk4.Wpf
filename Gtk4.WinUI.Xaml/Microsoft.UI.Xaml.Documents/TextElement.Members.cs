using Microsoft.UI.Xaml.Controls;
using global::Windows.UI.Text;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// CharacterSpacing and FontStretch (Pango span attributes, as on the text blocks), Language (a <c>lang</c> span
/// attribute), Name, FindName and XamlRoot. IsTextScaleFactorEnabled and AllowFocusOnInteraction are stored. The access
/// key members are not implemented (the access key machinery is for UIElement only).
/// </summary>
public partial class TextElement
{
	public static DependencyProperty AllowFocusOnInteractionProperty { get; } = DependencyProperty.Register(
		nameof(AllowFocusOnInteraction), typeof(bool), typeof(TextElement), new PropertyMetadata(true));

	public static DependencyProperty CharacterSpacingProperty { get; } = DependencyProperty.Register(
		nameof(CharacterSpacing), typeof(int), typeof(TextElement), new PropertyMetadata(0));

	public static DependencyProperty FontStretchProperty { get; } = DependencyProperty.Register(
		nameof(FontStretch), typeof(FontStretch), typeof(TextElement), new PropertyMetadata(FontStretch.Normal));

	public static DependencyProperty IsTextScaleFactorEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextScaleFactorEnabled), typeof(bool), typeof(TextElement), new PropertyMetadata(true));

	public static DependencyProperty LanguageProperty { get; } = DependencyProperty.Register(
		nameof(Language), typeof(string), typeof(TextElement), new PropertyMetadata(string.Empty));

	/// <summary>Stored: only Hyperlink takes focus, and the engine does not consult this.</summary>
	public bool AllowFocusOnInteraction
	{
		get => (bool)GetValue(AllowFocusOnInteractionProperty);
		set => SetValue(AllowFocusOnInteractionProperty, value);
	}

	/// <summary>Extra space after each character, in thousandths of an em (the size of the font).</summary>
	public int CharacterSpacing
	{
		get => (int)GetValue(CharacterSpacingProperty);
		set => SetValue(CharacterSpacingProperty, value);
	}

	/// <summary>The width of the font face; Normal and Undefined leave the face alone.</summary>
	public FontStretch FontStretch
	{
		get => (FontStretch)GetValue(FontStretchProperty);
		set => SetValue(FontStretchProperty, value);
	}

	/// <summary>Stored: the layer has no system text scale factor (it is always 1).</summary>
	public bool IsTextScaleFactorEnabled
	{
		get => (bool)GetValue(IsTextScaleFactorEnabledProperty);
		set => SetValue(IsTextScaleFactorEnabledProperty, value);
	}

	/// <summary>The language tag (for example "en-US") the text is shaped for.</summary>
	public string Language
	{
		get => (string)GetValue(LanguageProperty);
		set => SetValue(LanguageProperty, value);
	}

	/// <summary>The x:Name of the element; the markup sets it.</summary>
	public string Name { get; internal set; } = string.Empty;

	/// <summary>The XamlRoot of the text control the element is in; while it is in none, the value that was set (or null).</summary>
	public XamlRoot XamlRoot
	{
		get => TextTree.HostOf(this)?.XamlRoot ?? _xamlRootOverride!;
		set => _xamlRootOverride = value;
	}

	XamlRoot? _xamlRootOverride;

	/// <summary>Finds a named element in the namescope of the text control the element is in.</summary>
	public object FindName(string name)
	{
		var host = TextTree.HostOf(this);
		return (host == null ? null : FrameworkElement.FindNameIn(host, name))!;
	}

	void ApplyMembersTo(WpfD.TextElement peer)
	{
		bool spacing = HasLocalValue(CharacterSpacingProperty) || HasLocalValue(FontStretchProperty);
		if (spacing)
		{
			double size = HasLocalValue(FontSizeProperty) ? FontSize
				: TextTree.HostOf(this) switch { TextBlock tb => tb.FontSize, RichTextBlock rb => rb.FontSize, _ => 14.0 };
			peer.PangoSpanExtras = TextSpanExtras.Build(CharacterSpacing, FontStretch, size);
		}
		if (HasLocalValue(LanguageProperty) && !string.IsNullOrEmpty(Language))
			peer.Language = global::System.Windows.Markup.XmlLanguage.GetLanguage(Language);
		if (this is Run run && run.HasLocalValue(Run.FlowDirectionProperty) && peer is WpfD.Inline inline)
			inline.FlowDirection = run.FlowDirection == FlowDirection.RightToLeft
				? global::System.Windows.FlowDirection.RightToLeft : global::System.Windows.FlowDirection.LeftToRight;
	}
}
