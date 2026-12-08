using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Automation.Text;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using WpfPeers = System.Windows.Automation.Peers;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>
/// The text of a <see cref="TextBlock"/> or <see cref="RichTextBlock"/> for the text pattern, with the selection
/// model of the control (<c>Select</c>, <c>SelectAll</c>). The engine's text provider works on flat character
/// offsets of <see cref="TextTree"/> text.
/// </summary>
sealed class TextBlockTextSource : WpfPeers.ITextSource
{
	readonly FrameworkElement _host;

	internal TextBlockTextSource(FrameworkElement host) => _host = host;

	public string Text => TextTree.Build(_host).Text;

	public int SelectionStart => Start()?.Offset ?? 0;

	public int SelectionLength => End() is { } end ? end.Offset - SelectionStart : 0;

	public void Select(int start, int length)
	{
		int total = TextTree.Build(_host).Length;
		start = global::System.Math.Max(0, global::System.Math.Min(start, total));
		int end = global::System.Math.Max(start, global::System.Math.Min(start + length, total));
		var a = new TextPointer(_host, start, LogicalDirection.Forward);
		var b = new TextPointer(_host, end, LogicalDirection.Backward);
		if (_host is TextBlock t)
			t.Select(a, b);
		else
			((RichTextBlock)_host).Select(a, b);
	}

	TextPointer? Start() => _host is TextBlock t ? t.SelectionStart : ((RichTextBlock)_host).SelectionStart;

	TextPointer? End() => _host is TextBlock t ? t.SelectionEnd : ((RichTextBlock)_host).SelectionEnd;

	internal bool Selectable => _host is TextBlock t ? t.IsTextSelectionEnabled : ((RichTextBlock)_host).IsTextSelectionEnabled;
}

/// <summary>
/// The text pattern of a text block peer: the engine's text provider over <see cref="TextBlockTextSource"/>, which
/// reports no selection support (and no selected range) while the control's text selection is off.
/// </summary>
sealed class TextBlockTextProvider : ITextProvider
{
	readonly ITextProvider _inner;
	readonly TextBlockTextSource _source;

	internal TextBlockTextProvider(FrameworkElement host, WpfPeers.AutomationPeer engine)
	{
		_source = new TextBlockTextSource(host);
		_inner = (ITextProvider)PatternBridge.ToWinUI(PatternInterface.Text,
			new WpfPeers.TextProvider(_source, engine))!;
	}

	public ITextRangeProvider DocumentRange => _inner.DocumentRange;

	public SupportedTextSelection SupportedTextSelection =>
		_source.Selectable ? SupportedTextSelection.Single : SupportedTextSelection.None;

	public ITextRangeProvider[] GetSelection() =>
		_source.Selectable ? _inner.GetSelection() : new ITextRangeProvider[0];

	public ITextRangeProvider[] GetVisibleRanges() => _inner.GetVisibleRanges();

	public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement) =>
		_inner.RangeFromChild(childElement);

	public ITextRangeProvider RangeFromPoint(global::Windows.Foundation.Point screenLocation) =>
		_inner.RangeFromPoint(screenLocation);
}
