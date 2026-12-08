using System;

namespace Microsoft.UI.Text;

partial class TextRange
{
	/// <summary>
	/// The character format of the range, live: it reads the characters the range covers now and writes to them (see
	/// <see cref="ITextCharacterFormat"/>). Setting it copies the defined properties of the value onto the range.
	/// </summary>
	public ITextCharacterFormat CharacterFormat
	{
		get
		{
			bool Following() => Gravity is RangeGravity.Forward or RangeGravity.Inward;
			return new CharacterFormat(new RangeCharTarget(_story.Formats, () => (Start, End), Following));
		}
		set
		{
			if (value == null)
				throw new ArgumentNullException(nameof(value));
			CharacterFormat.SetClone(value);
		}
	}

	/// <summary>The paragraph format of the range, live; it answers for every paragraph the range touches.</summary>
	public ITextParagraphFormat ParagraphFormat
	{
		get => new ParagraphFormat(new RangeParaTarget(_story.Formats, () => (Start, End)));
		set
		{
			if (value == null)
				throw new ArgumentNullException(nameof(value));
			ParagraphFormat.SetClone(value);
		}
	}
}
