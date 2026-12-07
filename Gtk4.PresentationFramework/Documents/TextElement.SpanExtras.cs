namespace System.Windows.Documents;

public abstract partial class TextElement
{
	string _pangoSpanExtras = string.Empty;

	/// <summary>
	/// Pango span attributes (<c>name='value'</c> pairs, for example <c>letter_spacing</c>) that a host layer wants on
	/// the text of this element; they wrap its content as the font size and language do.
	/// </summary>
	internal string PangoSpanExtras
	{
		get => _pangoSpanExtras;
		set => _pangoSpanExtras = value ?? string.Empty;
	}
}
