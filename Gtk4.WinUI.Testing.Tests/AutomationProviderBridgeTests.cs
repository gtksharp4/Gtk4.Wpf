using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Automation;
using Gtk4.WinUI.Testing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using WinUIAutomation = Microsoft.UI.Xaml.Automation;
using WinUIPatternInterface = Microsoft.UI.Xaml.Automation.Peers.PatternInterface;
using WinUIText = Microsoft.UI.Xaml.Automation.Text;

namespace Gtk4.WinUI.Testing.Tests;

/// <summary>A control whose peer is every one of the providers at once, as an app's custom control can be.</summary>
public sealed class ProviderConsole : Control
{
	public string Text { get; set; } = "hello world";

	public List<string> Calls { get; } = new List<string>();

	protected override AutomationPeer OnCreateAutomationPeer() => new ProviderConsolePeer(this);
}

public sealed class ProviderConsolePeer : FrameworkElementAutomationPeer, IValueProvider, ITransformProvider,
	IWindowProvider, IDockProvider, ITextProvider, IMultipleViewProvider, IVirtualizedItemProvider,
	IItemContainerProvider
{
	readonly ProviderConsole _console;
	WinUIAutomation.WindowVisualState _visual = WinUIAutomation.WindowVisualState.Normal;

	public ProviderConsolePeer(ProviderConsole owner) : base(owner) => _console = owner;

	public bool IsReadOnly => false;

	public string Value => _console.Text;

	public void SetValue(string value)
	{
		if (!IsEnabled())
			throw new WinUIAutomation.ElementNotEnabledException("The console is disabled.");
		_console.Text = value;
	}

	public bool CanMove => true;

	public bool CanResize => false;

	public bool CanRotate => false;

	public void Move(double x, double y) => _console.Calls.Add($"Move {x},{y}");

	public void Resize(double width, double height) => throw new InvalidOperationException("Not resizable.");

	public void Rotate(double degrees) => throw new InvalidOperationException("Not rotatable.");

	public WinUIAutomation.WindowInteractionState InteractionState =>
		WinUIAutomation.WindowInteractionState.ReadyForUserInteraction;

	public bool IsModal => true;

	public bool IsTopmost => false;

	public bool Maximizable => true;

	public bool Minimizable => false;

	public WinUIAutomation.WindowVisualState VisualState => _visual;

	public void Close() => _console.Calls.Add("Close");

	public void SetVisualState(WinUIAutomation.WindowVisualState state) => _visual = state;

	public bool WaitForInputIdle(int milliseconds) => true;

	public WinUIAutomation.DockPosition DockPosition { get; set; } = WinUIAutomation.DockPosition.None;

	public void SetDockPosition(WinUIAutomation.DockPosition dockPosition) => DockPosition = dockPosition;

	public WinUIText.TextPatternRangeEndpoint LastEndpoint { get; set; }

	public ITextRangeProvider DocumentRange => new StringRange(this, 0, _console.Text.Length);

	public WinUIAutomation.SupportedTextSelection SupportedTextSelection => WinUIAutomation.SupportedTextSelection.Single;

	public ITextRangeProvider[] GetSelection() => new ITextRangeProvider[] { new StringRange(this, 0, 5) };

	public ITextRangeProvider[] GetVisibleRanges() => new ITextRangeProvider[] { DocumentRange };

	public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement) => DocumentRange;

	public ITextRangeProvider RangeFromPoint(global::Windows.Foundation.Point screenLocation) => DocumentRange;

	public int CurrentView => 2;

	public int[] GetSupportedViews() => new[] { 1, 2 };

	public string GetViewName(int viewId) => "View" + viewId;

	public void SetCurrentView(int viewId) => _console.Calls.Add("View " + viewId);

	public void Realize() => _console.Calls.Add("Realize");

	public IRawElementProviderSimple FindItemByProperty(IRawElementProviderSimple startAfter,
		WinUIAutomation.AutomationProperty automationProperty, object value) => ProviderFromPeer(this);

	internal string Text => _console.Text;

	protected override object? GetPatternCore(WinUIPatternInterface patternInterface) => patternInterface switch
	{
		WinUIPatternInterface.Value or WinUIPatternInterface.Transform or WinUIPatternInterface.Window
			or WinUIPatternInterface.Dock or WinUIPatternInterface.Text or WinUIPatternInterface.MultipleView
			or WinUIPatternInterface.VirtualizedItem or WinUIPatternInterface.ItemContainer => this,
		_ => base.GetPatternCore(patternInterface),
	};

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;
}

/// <summary>A text range over the console's string; the members the tests use are real, the rest are not offered.</summary>
sealed class StringRange : ITextRangeProvider
{
	readonly ProviderConsolePeer _peer;
	int _start;
	int _end;

	public StringRange(ProviderConsolePeer peer, int start, int end)
	{
		_peer = peer;
		_start = start;
		_end = end;
	}

	public ITextRangeProvider Clone() => new StringRange(_peer, _start, _end);

	public bool Compare(ITextRangeProvider textRangeProvider) =>
		textRangeProvider is StringRange r && r._start == _start && r._end == _end;

	public int CompareEndpoints(WinUIText.TextPatternRangeEndpoint endpoint, ITextRangeProvider textRangeProvider,
		WinUIText.TextPatternRangeEndpoint targetEndpoint) =>
		Position(endpoint).CompareTo(((StringRange)textRangeProvider).Position(targetEndpoint));

	int Position(WinUIText.TextPatternRangeEndpoint endpoint) =>
		endpoint == WinUIText.TextPatternRangeEndpoint.Start ? _start : _end;

	public void ExpandToEnclosingUnit(WinUIText.TextUnit unit)
	{
		_start = 0;
		_end = _peer.Text.Length;
	}

	public ITextRangeProvider FindAttribute(int attributeId, object value, bool backward) => throw new NotSupportedException();

	public ITextRangeProvider FindText(string text, bool backward, bool ignoreCase)
	{
		int at = _peer.Text.IndexOf(text, _start, _end - _start,
			ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
		return at < 0 ? null! : new StringRange(_peer, at, at + text.Length);
	}

	public object GetAttributeValue(int attributeId) => throw new NotSupportedException();

	public void GetBoundingRectangles(out double[] returnValue) => returnValue = new double[] { 1, 2, 3, 4 };

	public IRawElementProviderSimple GetEnclosingElement() => null!;

	public string GetText(int maxLength)
	{
		var text = _peer.Text.Substring(_start, _end - _start);
		return maxLength >= 0 && text.Length > maxLength ? text.Substring(0, maxLength) : text;
	}

	public int Move(WinUIText.TextUnit unit, int count) => throw new NotSupportedException();

	public int MoveEndpointByUnit(WinUIText.TextPatternRangeEndpoint endpoint, WinUIText.TextUnit unit, int count)
	{
		int target = Math.Max(0, Math.Min(_peer.Text.Length, Position(endpoint) + count));
		int moved = target - Position(endpoint);
		if (endpoint == WinUIText.TextPatternRangeEndpoint.Start)
			_start = target;
		else
			_end = target;
		return moved;
	}

	public void MoveEndpointByRange(WinUIText.TextPatternRangeEndpoint endpoint, ITextRangeProvider textRangeProvider,
		WinUIText.TextPatternRangeEndpoint targetEndpoint) => throw new NotSupportedException();

	public void Select() => throw new NotSupportedException();

	public void AddToSelection() => throw new NotSupportedException();

	public void RemoveFromSelection() => throw new NotSupportedException();

	public void ScrollIntoView(bool alignToTop) => throw new NotSupportedException();

	public IRawElementProviderSimple[] GetChildren() => new IRawElementProviderSimple[0];
}

/// <summary>A grid and table of 2 x 2 cells, the cells being buttons whose peers are the grid items.</summary>
public sealed class CellTable : Control
{
	protected override AutomationPeer OnCreateAutomationPeer() => new CellTablePeer(this);
}

public sealed class CellButton : Button
{
	public CellButton(CellTable table, int row, int column)
	{
		Table = table;
		Row = row;
		Column = column;
		Name = $"cell{row}{column}";
		Content = $"c{row}{column}";
	}

	public CellTable Table { get; }

	public int Row { get; }

	public int Column { get; }

	protected override AutomationPeer OnCreateAutomationPeer() => new CellButtonPeer(this);
}

public sealed class CellTablePeer : FrameworkElementAutomationPeer, ITableProvider, IGridProvider
{
	public CellTablePeer(CellTable owner) : base(owner)
	{
	}

	internal Func<int, int, CellButton>? Cells { get; set; }

	public int RowCount => 2;

	public int ColumnCount => 2;

	public WinUIAutomation.RowOrColumnMajor RowOrColumnMajor => WinUIAutomation.RowOrColumnMajor.ColumnMajor;

	public IRawElementProviderSimple GetItem(int row, int column) =>
		ProviderFromPeer(CreatePeerForElement(Cells!(row, column)));

	public IRawElementProviderSimple[] GetColumnHeaders() => new[] { GetItem(0, 0) };

	public IRawElementProviderSimple[] GetRowHeaders() => new[] { GetItem(0, 0), GetItem(1, 0) };

	protected override object? GetPatternCore(WinUIPatternInterface patternInterface) =>
		patternInterface is WinUIPatternInterface.Grid or WinUIPatternInterface.Table
			? this : base.GetPatternCore(patternInterface);

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Table;
}

public sealed class CellButtonPeer : ButtonAutomationPeer, IGridItemProvider, ITableItemProvider
{
	readonly CellButton _cell;

	public CellButtonPeer(CellButton owner) : base(owner) => _cell = owner;

	public int Column => _cell.Column;

	public int ColumnSpan => 1;

	public IRawElementProviderSimple ContainingGrid => ProviderFromPeer(CreatePeerForElement(_cell.Table));

	public int Row => _cell.Row;

	public int RowSpan => 1;

	public IRawElementProviderSimple[] GetColumnHeaderItems() => new IRawElementProviderSimple[0];

	public IRawElementProviderSimple[] GetRowHeaderItems() => new IRawElementProviderSimple[0];

	protected override object? GetPatternCore(WinUIPatternInterface patternInterface) =>
		patternInterface is WinUIPatternInterface.GridItem or WinUIPatternInterface.TableItem
			? this : base.GetPatternCore(patternInterface);
}

public sealed class ProviderBridgeWindow : Window
{
	public ProviderBridgeWindow()
	{
		Title = "Providers";
		ProviderConsole = new ProviderConsole { Name = "TheConsole" };
		Table = new CellTable { Name = "TheTable" };
		Cells = new[,]
		{
			{ new CellButton(Table, 0, 0), new CellButton(Table, 0, 1) },
			{ new CellButton(Table, 1, 0), new CellButton(Table, 1, 1) },
		};
		((CellTablePeer)FrameworkElementAutomationPeer.CreatePeerForElement(Table)).Cells = (r, c) => Cells[r, c];
		var stack = new StackPanel();
		stack.Children.Add(ProviderConsole);
		stack.Children.Add(Table);
		foreach (var cell in Cells)
			stack.Children.Add(cell);
		Content = stack;
	}

	public ProviderConsole ProviderConsole { get; }

	public CellTable Table { get; }

	public CellButton[,] Cells { get; }
}

/// <summary>Providers of an app's custom peer, driven through the bridge by an in-process UI Automation client.</summary>
public class AutomationProviderBridgeTests : WinUIUiWindowTest<ProviderBridgeWindow>
{
	ProviderBridgeWindow Page => (ProviderBridgeWindow)App.Window;

	ProviderConsolePeer ConsoleOf() => (ProviderConsolePeer)FrameworkElementAutomationPeer.CreatePeerForElement(Page.ProviderConsole);

	AutomationElement TheConsole => App.Find(By.AutomationId("TheConsole"));

	[WinUIUiFact]
	public void A_custom_peer_with_several_providers_serves_each_of_them_to_the_client()
	{
		var console = TheConsole;
		Assert.Equal(ControlType.Pane, console.Current.ControlType);
		Assert.True(console.TryGetCurrentPattern(ValuePattern.Pattern, out _));
		Assert.True(console.TryGetCurrentPattern(WindowPattern.Pattern, out _));
		Assert.True(console.TryGetCurrentPattern(TransformPattern.Pattern, out _));
		Assert.True(console.TryGetCurrentPattern(TextPattern.Pattern, out _));
		// A pattern the peer does not provide stays unsupported.
		Assert.False(console.TryGetCurrentPattern(RangeValuePattern.Pattern, out _));
		Assert.False(console.TryGetCurrentPattern(GridPattern.Pattern, out _));
	}

	[WinUIUiFact]
	public void The_window_pattern_provider_is_read_and_driven_by_the_client()
	{
		var window = (WindowPattern)TheConsole.GetCurrentPattern(WindowPattern.Pattern);
		var current = window.Current;
		Assert.True(current.CanMaximize);
		Assert.False(current.CanMinimize);
		Assert.True(current.IsModal);
		Assert.False(current.IsTopmost);
		Assert.Equal(WindowVisualState.Normal, current.WindowVisualState);
		Assert.Equal(WindowInteractionState.ReadyForUserInteraction, current.WindowInteractionState);
		window.SetWindowVisualState(WindowVisualState.Maximized);
		Assert.Equal(WindowVisualState.Maximized, window.Current.WindowVisualState);
		window.Close();
		Assert.Contains("Close", App.Invoke(() => Page.ProviderConsole.Calls.ToArray()));
	}

	[WinUIUiFact]
	public void The_transform_pattern_provider_moves_and_the_unsupported_operations_fail()
	{
		var transform = (TransformPattern)TheConsole.GetCurrentPattern(TransformPattern.Pattern);
		Assert.True(transform.Current.CanMove);
		Assert.False(transform.Current.CanResize);
		transform.Move(5, 6);
		Assert.Contains("Move 5,6", App.Invoke(() => Page.ProviderConsole.Calls.ToArray()));
		Assert.ThrowsAny<Exception>(() => transform.Resize(10, 10));
	}

	[WinUIUiFact]
	public void The_text_pattern_provider_is_read_by_the_client()
	{
		var text = (TextPattern)TheConsole.GetCurrentPattern(TextPattern.Pattern);
		Assert.Equal("hello world", text.DocumentRange.GetText(-1));
		Assert.Equal("hello", text.GetSelection().Single().GetText(-1));
		Assert.Equal(System.Windows.Automation.SupportedTextSelection.Single, text.SupportedTextSelection);
		var range = text.DocumentRange;
		var world = range.FindText("world", false, false)!;
		Assert.Equal("world", world.GetText(-1));
		Assert.Equal(1, world.MoveEndpointByUnit(System.Windows.Automation.Text.TextPatternRangeEndpoint.Start,
			System.Windows.Automation.Text.TextUnit.Character, 1));
		Assert.Equal("orld", world.GetText(-1));
		Assert.True(range.Compare(range.Clone()));
		Assert.False(range.Compare(world));
		Assert.Equal(0, range.CompareEndpoints(System.Windows.Automation.Text.TextPatternRangeEndpoint.Start,
			text.DocumentRange, System.Windows.Automation.Text.TextPatternRangeEndpoint.Start));
		Assert.Equal(new double[] { 1, 2, 3, 4 }, range.GetBoundingRectangles());
	}

	[WinUIUiFact]
	public void A_WinUI_exception_of_the_provider_reaches_the_client_as_the_UI_Automation_one()
	{
		var value = (ValuePattern)TheConsole.GetCurrentPattern(ValuePattern.Pattern);
		value.SetValue("changed");
		Assert.Equal("changed", App.Invoke(() => Page.ProviderConsole.Text));
		App.Invoke(() => Page.ProviderConsole.IsEnabled = false);
		Assert.Throws<System.Windows.Automation.ElementNotEnabledException>(() => value.SetValue("again"));
		Assert.Equal("changed", App.Invoke(() => Page.ProviderConsole.Text));
	}

	[WinUIUiFact]
	public void Patterns_the_engine_has_no_provider_for_are_served_to_WinUI_callers_only()
	{
		App.Invoke(() =>
		{
			var peer = ConsoleOf();
			var dock = Assert.IsAssignableFrom<IDockProvider>(peer.GetPattern(WinUIPatternInterface.Dock));
			dock.SetDockPosition(WinUIAutomation.DockPosition.Left);
			Assert.Equal(WinUIAutomation.DockPosition.Left, dock.DockPosition);
			var views = Assert.IsAssignableFrom<IMultipleViewProvider>(peer.GetPattern(WinUIPatternInterface.MultipleView));
			Assert.Equal(new[] { 1, 2 }, views.GetSupportedViews());
			Assert.Equal("View2", views.GetViewName(views.CurrentView));
			Assert.IsAssignableFrom<IVirtualizedItemProvider>(peer.GetPattern(WinUIPatternInterface.VirtualizedItem));
			Assert.IsAssignableFrom<IItemContainerProvider>(peer.GetPattern(WinUIPatternInterface.ItemContainer));
			Assert.Null(peer.GetPattern(WinUIPatternInterface.Styles));
			Assert.Null(peer.GetPattern(WinUIPatternInterface.Grid));
		});
		Assert.DoesNotContain(TheConsole.GetSupportedPatterns(), p => p.Id == 10011);
	}

	[WinUIUiFact]
	public void The_grid_and_table_providers_of_a_custom_peer_are_read_by_the_client()
	{
		var table = App.Find(By.AutomationId("TheTable"));
		var grid = (GridPattern)table.GetCurrentPattern(GridPattern.Pattern);
		Assert.Equal(2, grid.Current.RowCount);
		Assert.Equal(2, grid.Current.ColumnCount);
		var cell = grid.GetItem(1, 0);
		Assert.Equal("cell10", cell.Current.AutomationId);
		var item = (GridItemPattern)cell.GetCurrentPattern(GridItemPattern.Pattern);
		Assert.Equal(1, item.Current.Row);
		Assert.Equal(0, item.Current.Column);
		Assert.Equal(1, item.Current.RowSpan);
		Assert.Equal("TheTable", item.Current.ContainingGrid.Current.AutomationId);
		var tablePattern = (TablePattern)table.GetCurrentPattern(TablePattern.Pattern);
		Assert.Equal(RowOrColumnMajor.ColumnMajor, tablePattern.Current.RowOrColumnMajor);
		Assert.Equal(new[] { "cell00", "cell10" },
			tablePattern.Current.GetRowHeaders().Select(e => e.Current.AutomationId).ToArray());
		Assert.Single(tablePattern.Current.GetColumnHeaders());
		Assert.True(cell.TryGetCurrentPattern(TableItemPattern.Pattern, out _));
		// The button still invokes through the engine.
		Assert.True(cell.TryGetCurrentPattern(InvokePattern.Pattern, out _));
	}

	[WinUIUiFact]
	public void Setting_an_attached_attribute_the_engine_has_no_property_for_raises_the_property_changed_event()
	{
		var changes = new List<AutomationPropertyChangedEventArgs>();
		var level = WinUIAutomation.AutomationElementIdentifiers.LevelProperty.Engine;
		Automation.AddAutomationPropertyChangedEventHandler(TheConsole, TreeScope.Element, (s, e) => changes.Add(e), level);
		App.Invoke(() => WinUIAutomation.AutomationProperties.SetLevel(Page.ProviderConsole, 4));
		App.WaitUntil(() => changes.Count > 0, description: "the Level change");
		Assert.Equal(4, changes[0].NewValue);
		Assert.Equal(4, App.Invoke(() => ConsoleOf().GetLevel()));
	}

	[WinUIUiFact]
	public void RaiseStructureChangedEvent_reaches_a_client_that_listens()
	{
		var changes = new List<StructureChangedEventArgs>();
		Automation.AddStructureChangedEventHandler(TheConsole, TreeScope.Element, (s, e) => changes.Add(e));
		App.Invoke(() => ConsoleOf().RaiseStructureChangedEvent(AutomationStructureChangeType.ChildrenInvalidated, null!));
		App.WaitUntil(() => changes.Count > 0, description: "the structure change");
		Assert.Equal(StructureChangeType.ChildrenInvalidated, changes[0].StructureChangeType);
	}

	[WinUIUiFact]
	public void A_WinUI_caller_gets_the_text_pattern_of_a_text_box_as_the_WinUI_provider()
	{
		TextBox box = null!;
		App.Invoke(() =>
		{
			box = new TextBox { Text = "alpha beta gamma" };
			((StackPanel)Page.Content).Children.Add(box);
		});
		App.Invoke(() =>
		{
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(box);
			var text = Assert.IsAssignableFrom<ITextProvider>(peer.GetPattern(WinUIPatternInterface.Text));
			Assert.Equal("alpha beta gamma", text.DocumentRange.GetText(-1));
			Assert.Equal(WinUIAutomation.SupportedTextSelection.Single, text.SupportedTextSelection);
			var found = text.DocumentRange.FindText("beta", false, false);
			Assert.Equal("beta", found.GetText(-1));
			Assert.Equal(0, found.CompareEndpoints(WinUIText.TextPatternRangeEndpoint.Start, found.Clone(),
				WinUIText.TextPatternRangeEndpoint.Start));
			Assert.False(text.DocumentRange.Compare(found));
			found.Select();
			Assert.Equal("beta", box.SelectedText);
			var selection = Assert.Single(text.GetSelection());
			Assert.Equal("beta", selection.GetText(-1));
			found.ExpandToEnclosingUnit(WinUIText.TextUnit.Paragraph);
			Assert.Equal("alpha beta gamma", found.GetText(-1));
		});
	}
}
