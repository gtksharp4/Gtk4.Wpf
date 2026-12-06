using System;

namespace Microsoft.UI.Text;

public sealed partial class RichEditTextDocument
{
	TextFormatStore? _formats;
	Func<CharAttr>? _baseChar;
	Func<ParaAttr>? _basePara;

	internal TextFormatStore Formats => _formats ??= new TextFormatStore(
		() => _baseChar?.Invoke() ?? CharAttr.None, () => _basePara?.Invoke() ?? ParaAttr.None);

	/// <summary>The formats the control gives text that has none of its own (its font, colour and alignment).</summary>
	internal void AttachFormatBase(Func<CharAttr> character, Func<ParaAttr> paragraph)
	{
		_baseChar = character;
		_basePara = paragraph;
	}

	/// <summary>Follows an edit of the text made through the box or a range.</summary>
	internal void SyncFormats() => Formats.Sync(StoryOf.Text);

	void ResetFormats() => Formats.Reset(StoryOf.Text);

	/// <summary>The character format of text without one of its own, live; writing it changes how such text is drawn.</summary>
	public ITextCharacterFormat GetDefaultCharacterFormat() => new CharacterFormat(new DefaultCharTarget(Formats));

	/// <summary>The paragraph format of paragraphs without one of their own, live.</summary>
	public ITextParagraphFormat GetDefaultParagraphFormat() => new ParagraphFormat(new DefaultParaTarget(Formats));

	/// <summary>Copies the defined properties of <paramref name="value"/> onto the document default character format.</summary>
	public void SetDefaultCharacterFormat(ITextCharacterFormat value)
	{
		if (value == null)
			throw new ArgumentNullException(nameof(value));
		GetDefaultCharacterFormat().SetClone(value);
	}

	/// <summary>Copies the defined properties of <paramref name="value"/> onto the document default paragraph format.</summary>
	public void SetDefaultParagraphFormat(ITextParagraphFormat value)
	{
		if (value == null)
			throw new ArgumentNullException(nameof(value));
		GetDefaultParagraphFormat().SetClone(value);
	}
}
