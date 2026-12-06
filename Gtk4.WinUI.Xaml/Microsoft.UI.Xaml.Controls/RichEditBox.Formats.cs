using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Internal;
using Microsoft.UI.Xaml.Media;
using global::Windows.UI.Text;

namespace Microsoft.UI.Xaml.Controls;

public partial class RichEditBox
{
	RichEditTagger? _tagger;

	/// <summary>The tags the formats put on the text of the editor (empty while the editor is not a text view).</summary>
	internal RichEditTagger Tagger => _tagger!;

	void InitializeFormats()
	{
		_document.AttachFormatBase(BaseCharacterFormat, BaseParagraphFormat);
		_tagger = new RichEditTagger((global::System.Windows.Controls.TextBox)_box.Peer, _document.Formats);
		_box.TextChanged += (s, e) => _document.SyncFormats();
	}

	/// <summary>The character format of text with none of its own: the font and colour of the control.</summary>
	CharAttr BaseCharacterFormat() => new CharAttr
	{
		Weight = FontWeight.Weight,
		Style = global::Windows.UI.Text.FontStyle.Normal,
		Stretch = FontStretch.Normal,
		Underline = UnderlineType.None,
		Strikethrough = false,
		Subscript = false,
		Superscript = false,
		AllCaps = false,
		SmallCaps = false,
		Hidden = false,
		Outline = false,
		ProtectedText = false,
		Size = (float)FontSize,
		Position = 0f,
		Spacing = 0f,
		Kerning = 0f,
		Name = FontFamily?.Source ?? string.Empty,
		LanguageTag = string.Empty,
		Foreground = Foreground is SolidColorBrush brush ? brush.Color : global::Windows.UI.Color.FromArgb(255, 0, 0, 0),
		Background = global::Windows.UI.Color.FromArgb(0, 0, 0, 0),
		Script = TextScript.Default,
	};

	/// <summary>The paragraph format of paragraphs with none of their own: the alignment of the control, no indents.</summary>
	ParaAttr BaseParagraphFormat() => new ParaAttr
	{
		Alignment = TextAlignment switch
		{
			TextAlignment.Center => ParagraphAlignment.Center,
			TextAlignment.Right or TextAlignment.End => ParagraphAlignment.Right,
			TextAlignment.Justify => ParagraphAlignment.Justify,
			_ => ParagraphAlignment.Left,
		},
		FirstLineIndent = 0f,
		LeftIndent = 0f,
		RightIndent = 0f,
		SpaceBefore = 0f,
		SpaceAfter = 0f,
		LineSpacingRule = LineSpacingRule.Single,
		LineSpacing = 0f,
		ListType = MarkerType.None,
		ListAlignment = MarkerAlignment.Left,
		ListStyle = MarkerStyle.Plain,
		ListStart = 1,
		ListLevelIndex = 0,
		ListTab = 0f,
		Style = ParagraphStyle.Normal,
		KeepTogether = false,
		KeepWithNext = false,
		PageBreakBefore = false,
		NoLineNumber = false,
		RightToLeft = false,
		WidowControl = false,
	};
}
