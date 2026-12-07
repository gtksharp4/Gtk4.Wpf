namespace System.Windows.Controls;

/// <summary>
/// Pango span attributes (for example <c>letter_spacing</c> and <c>font_stretch</c>) that a host layer wants on all of
/// the text of the block. They wrap the whole markup, as the Typography features do.
/// </summary>
public partial class TextBlock
{
	string _spanExtras = string.Empty;

	/// <summary>The attributes of the outer span, as <c>name='value'</c> pairs; empty for none.</summary>
	internal string SpanExtras
	{
		get => _spanExtras;
		set
		{
			value ??= string.Empty;
			if (_spanExtras == value)
				return;
			_spanExtras = value;
			ApplyToLabel();
			InvalidateMeasure();
		}
	}

	string WrapWithSpanExtras(string content) =>
		_spanExtras.Length == 0 ? content : "<span " + _spanExtras + ">" + content + "</span>";
}
