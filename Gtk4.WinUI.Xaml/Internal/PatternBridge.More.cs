using System.Linq;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Automation.Text;
using Wpf = System.Windows.Automation.Provider;
using WpfAutomation = System.Windows.Automation;
using WpfPeers = System.Windows.Automation.Peers;
using WpfText = System.Windows.Automation.Text;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>
/// The grid, table, window, transform and text patterns of the bridge (see the main part). Patterns the engine has
/// no provider interface for (dock, multiple view, item container, virtualized item, drag, drop target, styles,
/// annotation, spreadsheet, transform 2) are served by WinUI peers to WinUI callers only; the engine's UI
/// Automation tree does not see them.
/// </summary>
static partial class PatternBridge
{
	static object? ToWinUIMore(PatternInterface pattern, object engine)
	{
		switch (pattern)
		{
			case PatternInterface.Grid: return new GridOut((Wpf.IGridProvider)engine);
			case PatternInterface.GridItem: return new GridItemOut((Wpf.IGridItemProvider)engine);
			case PatternInterface.Table: return new TableOut((Wpf.ITableProvider)engine);
			case PatternInterface.TableItem: return new TableItemOut((Wpf.ITableItemProvider)engine);
			case PatternInterface.Window: return new WindowOut((Wpf.IWindowProvider)engine);
			case PatternInterface.Transform: return new TransformOut((Wpf.ITransformProvider)engine);
			case PatternInterface.Text: return new TextOut((Wpf.ITextProvider)engine);
			default: return null;
		}
	}

	static object? ToEngineMore(WpfPeers.PatternInterface pattern, object winui)
	{
		switch (pattern)
		{
			case WpfPeers.PatternInterface.Grid: return winui is IGridProvider g ? new GridIn(g) : null;
			case WpfPeers.PatternInterface.GridItem: return winui is IGridItemProvider gi ? new GridItemIn(gi) : null;
			case WpfPeers.PatternInterface.Table: return winui is ITableProvider t ? new TableIn(t) : null;
			case WpfPeers.PatternInterface.TableItem: return winui is ITableItemProvider ti ? new TableItemIn(ti) : null;
			case WpfPeers.PatternInterface.Window: return winui is IWindowProvider w ? new WindowIn(w) : null;
			case WpfPeers.PatternInterface.Transform: return winui is ITransformProvider tr ? new TransformIn(tr) : null;
			case WpfPeers.PatternInterface.Text: return winui is ITextProvider tx ? new TextIn(tx) : null;
			default: return null;
		}
	}

	static bool IsBridgedMore(WpfPeers.PatternInterface pattern) =>
		pattern is WpfPeers.PatternInterface.Grid or WpfPeers.PatternInterface.GridItem
			or WpfPeers.PatternInterface.Table or WpfPeers.PatternInterface.TableItem
			or WpfPeers.PatternInterface.Window or WpfPeers.PatternInterface.Transform
			or WpfPeers.PatternInterface.Text;

	static IRawElementProviderSimple[] Many(Wpf.IRawElementProviderSimple[]? engine) =>
		engine == null ? new IRawElementProviderSimple[0] : Providers(engine);

	static Wpf.IRawElementProviderSimple[] ManyEngine(IRawElementProviderSimple[]? winui) =>
		(winui ?? new IRawElementProviderSimple[0]).Select(EngineProvider).Where(p => p != null).ToArray()!;

	static IRawElementProviderSimple One(Wpf.IRawElementProviderSimple? engine) => engine == null
		? null! : Providers(new[] { engine }).FirstOrDefault()!;

	// engine -> WinUI

	sealed class GridOut : IGridProvider
	{
		readonly Wpf.IGridProvider _p;
		public GridOut(Wpf.IGridProvider p) => _p = p;
		public int ColumnCount => _p.ColumnCount;
		public int RowCount => _p.RowCount;
		public IRawElementProviderSimple GetItem(int row, int column) =>
			One(UiaErrors.ForWinUI(() => _p.GetItem(row, column)));
	}

	sealed class GridItemOut : IGridItemProvider
	{
		readonly Wpf.IGridItemProvider _p;
		public GridItemOut(Wpf.IGridItemProvider p) => _p = p;
		public int Column => _p.Column;
		public int ColumnSpan => _p.ColumnSpan;
		public IRawElementProviderSimple ContainingGrid => One(_p.ContainingGrid);
		public int Row => _p.Row;
		public int RowSpan => _p.RowSpan;
	}

	sealed class TableOut : ITableProvider, IGridProvider
	{
		readonly Wpf.ITableProvider _p;
		public TableOut(Wpf.ITableProvider p) => _p = p;
		public RowOrColumnMajor RowOrColumnMajor => (RowOrColumnMajor)(int)_p.RowOrColumnMajor;
		public int ColumnCount => _p.ColumnCount;
		public int RowCount => _p.RowCount;
		public IRawElementProviderSimple[] GetColumnHeaders() => Many(_p.GetColumnHeaders());
		public IRawElementProviderSimple[] GetRowHeaders() => Many(_p.GetRowHeaders());
		public IRawElementProviderSimple GetItem(int row, int column) => One(_p.GetItem(row, column));
	}

	sealed class TableItemOut : ITableItemProvider, IGridItemProvider
	{
		readonly Wpf.ITableItemProvider _p;
		public TableItemOut(Wpf.ITableItemProvider p) => _p = p;
		public int Column => _p.Column;
		public int ColumnSpan => _p.ColumnSpan;
		public IRawElementProviderSimple ContainingGrid => One(_p.ContainingGrid);
		public int Row => _p.Row;
		public int RowSpan => _p.RowSpan;
		public IRawElementProviderSimple[] GetColumnHeaderItems() => Many(_p.GetColumnHeaderItems());
		public IRawElementProviderSimple[] GetRowHeaderItems() => Many(_p.GetRowHeaderItems());
	}

	sealed class WindowOut : IWindowProvider
	{
		readonly Wpf.IWindowProvider _p;
		public WindowOut(Wpf.IWindowProvider p) => _p = p;
		public WindowInteractionState InteractionState => (WindowInteractionState)(int)_p.InteractionState;
		public bool IsModal => _p.IsModal;
		public bool IsTopmost => _p.IsTopmost;
		public bool Maximizable => _p.Maximizable;
		public bool Minimizable => _p.Minimizable;
		public WindowVisualState VisualState => (WindowVisualState)(int)_p.VisualState;
		public void Close() => UiaErrors.ForWinUI(_p.Close);
		public void SetVisualState(WindowVisualState state) =>
			UiaErrors.ForWinUI(() => _p.SetVisualState((WpfAutomation.WindowVisualState)(int)state));
		public bool WaitForInputIdle(int milliseconds) => _p.WaitForInputIdle(milliseconds);
	}

	sealed class TransformOut : ITransformProvider
	{
		readonly Wpf.ITransformProvider _p;
		public TransformOut(Wpf.ITransformProvider p) => _p = p;
		public bool CanMove => _p.CanMove;
		public bool CanResize => _p.CanResize;
		public bool CanRotate => _p.CanRotate;
		public void Move(double x, double y) => UiaErrors.ForWinUI(() => _p.Move(x, y));
		public void Resize(double width, double height) => UiaErrors.ForWinUI(() => _p.Resize(width, height));
		public void Rotate(double degrees) => UiaErrors.ForWinUI(() => _p.Rotate(degrees));
	}

	sealed class TextOut : ITextProvider
	{
		readonly Wpf.ITextProvider _p;
		public TextOut(Wpf.ITextProvider p) => _p = p;
		public ITextRangeProvider DocumentRange => TextRangeToWinUI(_p.DocumentRange)!;
		public SupportedTextSelection SupportedTextSelection => (SupportedTextSelection)(int)_p.SupportedTextSelection;
		public ITextRangeProvider[] GetSelection() => _p.GetSelection().Select(TextRangeToWinUI).ToArray()!;
		public ITextRangeProvider[] GetVisibleRanges() => _p.GetVisibleRanges().Select(TextRangeToWinUI).ToArray()!;
		public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement) =>
			TextRangeToWinUI(_p.RangeFromChild(EngineProvider(childElement)!))!;
		public ITextRangeProvider RangeFromPoint(global::Windows.Foundation.Point screenLocation) =>
			TextRangeToWinUI(_p.RangeFromPoint(new global::System.Windows.Point(screenLocation.X, screenLocation.Y)))!;
	}

	sealed class TextRangeOut : ITextRangeProvider
	{
		internal Wpf.ITextRangeProvider Inner { get; }
		public TextRangeOut(Wpf.ITextRangeProvider p) => Inner = p;
		public ITextRangeProvider Clone() => TextRangeToWinUI(Inner.Clone())!;
		public bool Compare(ITextRangeProvider textRangeProvider) => Inner.Compare(TextRangeToEngine(textRangeProvider)!);
		public int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider textRangeProvider,
			TextPatternRangeEndpoint targetEndpoint) => Inner.CompareEndpoints(
				(WpfText.TextPatternRangeEndpoint)(int)endpoint, TextRangeToEngine(textRangeProvider)!,
				(WpfText.TextPatternRangeEndpoint)(int)targetEndpoint);
		public void ExpandToEnclosingUnit(TextUnit unit) => Inner.ExpandToEnclosingUnit((WpfText.TextUnit)(int)unit);
		public ITextRangeProvider FindAttribute(int attributeId, object value, bool backward) =>
			TextRangeToWinUI(Inner.FindAttribute(attributeId, value, backward))!;
		public ITextRangeProvider FindText(string text, bool backward, bool ignoreCase) =>
			TextRangeToWinUI(Inner.FindText(text, backward, ignoreCase))!;
		public object GetAttributeValue(int attributeId) => Inner.GetAttributeValue(attributeId);
		public void GetBoundingRectangles(out double[] returnValue) => returnValue = Inner.GetBoundingRectangles();
		public IRawElementProviderSimple GetEnclosingElement() => One(Inner.GetEnclosingElement());
		public string GetText(int maxLength) => Inner.GetText(maxLength);
		public int Move(TextUnit unit, int count) => Inner.Move((WpfText.TextUnit)(int)unit, count);
		public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count) =>
			Inner.MoveEndpointByUnit((WpfText.TextPatternRangeEndpoint)(int)endpoint, (WpfText.TextUnit)(int)unit, count);
		public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider textRangeProvider,
			TextPatternRangeEndpoint targetEndpoint) => Inner.MoveEndpointByRange(
				(WpfText.TextPatternRangeEndpoint)(int)endpoint, TextRangeToEngine(textRangeProvider)!,
				(WpfText.TextPatternRangeEndpoint)(int)targetEndpoint);
		public void Select() => Inner.Select();
		public void AddToSelection() => Inner.AddToSelection();
		public void RemoveFromSelection() => Inner.RemoveFromSelection();
		public void ScrollIntoView(bool alignToTop) => Inner.ScrollIntoView(alignToTop);
		public IRawElementProviderSimple[] GetChildren() => Many(Inner.GetChildren());
	}

	static ITextRangeProvider? TextRangeToWinUI(Wpf.ITextRangeProvider? range) => range switch
	{
		null => null,
		TextRangeIn wrapped => wrapped.Inner,
		_ => new TextRangeOut(range),
	};

	// WinUI -> engine

	sealed class GridIn : Wpf.IGridProvider
	{
		readonly IGridProvider _p;
		public GridIn(IGridProvider p) => _p = p;
		public int ColumnCount => _p.ColumnCount;
		public int RowCount => _p.RowCount;
		public Wpf.IRawElementProviderSimple GetItem(int row, int column) =>
			EngineProvider(UiaErrors.ForEngine(() => _p.GetItem(row, column)))!;
	}

	sealed class GridItemIn : Wpf.IGridItemProvider
	{
		readonly IGridItemProvider _p;
		public GridItemIn(IGridItemProvider p) => _p = p;
		public int Column => _p.Column;
		public int ColumnSpan => _p.ColumnSpan;
		public Wpf.IRawElementProviderSimple ContainingGrid => EngineProvider(_p.ContainingGrid)!;
		public int Row => _p.Row;
		public int RowSpan => _p.RowSpan;
	}

	// The engine's table is a grid; a WinUI peer that provides the table pattern provides the grid one too.
	sealed class TableIn : Wpf.ITableProvider
	{
		readonly ITableProvider _p;
		public TableIn(ITableProvider p) => _p = p;
		public WpfAutomation.RowOrColumnMajor RowOrColumnMajor =>
			(WpfAutomation.RowOrColumnMajor)(int)_p.RowOrColumnMajor;
		public int ColumnCount => (_p as IGridProvider)?.ColumnCount ?? 0;
		public int RowCount => (_p as IGridProvider)?.RowCount ?? 0;
		public Wpf.IRawElementProviderSimple GetItem(int row, int column) =>
			(_p as IGridProvider) is { } grid ? EngineProvider(grid.GetItem(row, column))!
				: throw new global::System.NotSupportedException("The table provider does not provide the grid pattern.");
		public Wpf.IRawElementProviderSimple[] GetColumnHeaders() => ManyEngine(_p.GetColumnHeaders());
		public Wpf.IRawElementProviderSimple[] GetRowHeaders() => ManyEngine(_p.GetRowHeaders());
	}

	sealed class TableItemIn : Wpf.ITableItemProvider
	{
		readonly ITableItemProvider _p;
		public TableItemIn(ITableItemProvider p) => _p = p;
		public int Column => (_p as IGridItemProvider)?.Column ?? 0;
		public int ColumnSpan => (_p as IGridItemProvider)?.ColumnSpan ?? 1;
		public Wpf.IRawElementProviderSimple ContainingGrid => EngineProvider((_p as IGridItemProvider)?.ContainingGrid)!;
		public int Row => (_p as IGridItemProvider)?.Row ?? 0;
		public int RowSpan => (_p as IGridItemProvider)?.RowSpan ?? 1;
		public Wpf.IRawElementProviderSimple[] GetColumnHeaderItems() => ManyEngine(_p.GetColumnHeaderItems());
		public Wpf.IRawElementProviderSimple[] GetRowHeaderItems() => ManyEngine(_p.GetRowHeaderItems());
	}

	sealed class WindowIn : Wpf.IWindowProvider
	{
		readonly IWindowProvider _p;
		public WindowIn(IWindowProvider p) => _p = p;
		public WpfAutomation.WindowInteractionState InteractionState =>
			(WpfAutomation.WindowInteractionState)(int)_p.InteractionState;
		public bool IsModal => _p.IsModal;
		public bool IsTopmost => _p.IsTopmost;
		public bool Maximizable => _p.Maximizable;
		public bool Minimizable => _p.Minimizable;
		public WpfAutomation.WindowVisualState VisualState => (WpfAutomation.WindowVisualState)(int)_p.VisualState;
		public void Close() => UiaErrors.ForEngine(_p.Close);
		public void SetVisualState(WpfAutomation.WindowVisualState state) =>
			UiaErrors.ForEngine(() => _p.SetVisualState((WindowVisualState)(int)state));
		public bool WaitForInputIdle(int milliseconds) => _p.WaitForInputIdle(milliseconds);
	}

	sealed class TransformIn : Wpf.ITransformProvider
	{
		readonly ITransformProvider _p;
		public TransformIn(ITransformProvider p) => _p = p;
		public bool CanMove => _p.CanMove;
		public bool CanResize => _p.CanResize;
		public bool CanRotate => _p.CanRotate;
		public void Move(double x, double y) => UiaErrors.ForEngine(() => _p.Move(x, y));
		public void Resize(double width, double height) => UiaErrors.ForEngine(() => _p.Resize(width, height));
		public void Rotate(double degrees) => UiaErrors.ForEngine(() => _p.Rotate(degrees));
	}

	sealed class TextIn : Wpf.ITextProvider
	{
		readonly ITextProvider _p;
		public TextIn(ITextProvider p) => _p = p;
		public Wpf.ITextRangeProvider DocumentRange => TextRangeToEngine(_p.DocumentRange)!;
		public WpfAutomation.SupportedTextSelection SupportedTextSelection =>
			(WpfAutomation.SupportedTextSelection)(int)_p.SupportedTextSelection;
		public Wpf.ITextRangeProvider[] GetSelection() => _p.GetSelection().Select(TextRangeToEngine).ToArray()!;
		public Wpf.ITextRangeProvider[] GetVisibleRanges() => _p.GetVisibleRanges().Select(TextRangeToEngine).ToArray()!;
		public Wpf.ITextRangeProvider RangeFromChild(Wpf.IRawElementProviderSimple childElement) =>
			TextRangeToEngine(_p.RangeFromChild(One(childElement)))!;
		public Wpf.ITextRangeProvider RangeFromPoint(global::System.Windows.Point screenLocation) =>
			TextRangeToEngine(_p.RangeFromPoint(new global::Windows.Foundation.Point(screenLocation.X, screenLocation.Y)))!;
	}

	sealed class TextRangeIn : Wpf.ITextRangeProvider
	{
		internal ITextRangeProvider Inner { get; }
		public TextRangeIn(ITextRangeProvider p) => Inner = p;
		public Wpf.ITextRangeProvider Clone() => TextRangeToEngine(Inner.Clone())!;
		public bool Compare(Wpf.ITextRangeProvider range) => Inner.Compare(TextRangeToWinUI(range)!);
		public int CompareEndpoints(WpfText.TextPatternRangeEndpoint endpoint, Wpf.ITextRangeProvider targetRange,
			WpfText.TextPatternRangeEndpoint targetEndpoint) => Inner.CompareEndpoints(
				(TextPatternRangeEndpoint)(int)endpoint, TextRangeToWinUI(targetRange)!, (TextPatternRangeEndpoint)(int)targetEndpoint);
		public void ExpandToEnclosingUnit(WpfText.TextUnit unit) => Inner.ExpandToEnclosingUnit((TextUnit)(int)unit);
		public Wpf.ITextRangeProvider FindAttribute(int attribute, object value, bool backward) =>
			TextRangeToEngine(Inner.FindAttribute(attribute, value, backward))!;
		public Wpf.ITextRangeProvider FindText(string text, bool backward, bool ignoreCase) =>
			TextRangeToEngine(Inner.FindText(text, backward, ignoreCase))!;
		public object GetAttributeValue(int attribute) => Inner.GetAttributeValue(attribute);
		public double[] GetBoundingRectangles()
		{
			Inner.GetBoundingRectangles(out var rectangles);
			return rectangles;
		}
		public Wpf.IRawElementProviderSimple GetEnclosingElement() => EngineProvider(Inner.GetEnclosingElement())!;
		public string GetText(int maxLength) => Inner.GetText(maxLength);
		public int Move(WpfText.TextUnit unit, int count) => Inner.Move((TextUnit)(int)unit, count);
		public int MoveEndpointByUnit(WpfText.TextPatternRangeEndpoint endpoint, WpfText.TextUnit unit, int count) =>
			Inner.MoveEndpointByUnit((TextPatternRangeEndpoint)(int)endpoint, (TextUnit)(int)unit, count);
		public void MoveEndpointByRange(WpfText.TextPatternRangeEndpoint endpoint, Wpf.ITextRangeProvider targetRange,
			WpfText.TextPatternRangeEndpoint targetEndpoint) => Inner.MoveEndpointByRange(
				(TextPatternRangeEndpoint)(int)endpoint, TextRangeToWinUI(targetRange)!, (TextPatternRangeEndpoint)(int)targetEndpoint);
		public void Select() => Inner.Select();
		public void AddToSelection() => Inner.AddToSelection();
		public void RemoveFromSelection() => Inner.RemoveFromSelection();
		public void ScrollIntoView(bool alignToTop) => Inner.ScrollIntoView(alignToTop);
		public Wpf.IRawElementProviderSimple[] GetChildren() => ManyEngine(Inner.GetChildren());
	}

	static Wpf.ITextRangeProvider? TextRangeToEngine(ITextRangeProvider? range) => range switch
	{
		null => null,
		TextRangeOut wrapped => wrapped.Inner,
		_ => new TextRangeIn(range),
	};
}
