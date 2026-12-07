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

	bool _detectDirection;

	/// <summary>True leaves the direction of the text to its first strong character, whatever the flow direction.</summary>
	internal bool DetectDirectionFromContent
	{
		get => _detectDirection;
		set
		{
			if (_detectDirection == value)
				return;
			_detectDirection = value;
			ApplyToLabel();
		}
	}

	/// <summary>The y of the baseline of the first line, from the top of the block; false before the block has a label.</summary>
	internal bool TryGetFirstBaseline(out double baseline)
	{
		baseline = 0;
		if (_label == null) return false;
		LayoutOrigin(out _, out double top);
		baseline = top + _label.Layout.Baseline / 1024.0;
		return true;
	}

	string WrapWithSpanExtras(string content) =>
		_spanExtras.Length == 0 ? content : "<span " + _spanExtras + ">" + content + "</span>";
}
