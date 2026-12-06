using Microsoft.UI.Xaml.Automation.Peers;

namespace Microsoft.UI.Xaml.Automation.Provider;

/// <summary>Exposes the annotation an element carries (a comment, a spelling error) to UI Automation clients.</summary>
public interface IAnnotationProvider
{
	int AnnotationTypeId { get; }

	string AnnotationTypeName { get; }

	string Author { get; }

	string DateTime { get; }

	IRawElementProviderSimple Target { get; }
}

/// <summary>Lets a peer answer UI Automation navigation requests itself (<see cref="AutomationPeer.Navigate"/>).</summary>
public interface ICustomNavigationProvider
{
	object NavigateCustom(AutomationNavigationDirection direction);
}

/// <summary>Exposes a control that docks inside a container.</summary>
public interface IDockProvider
{
	DockPosition DockPosition { get; }

	void SetDockPosition(DockPosition dockPosition);
}

/// <summary>Exposes an element that can be dragged.</summary>
public interface IDragProvider
{
	string DropEffect { get; }

	string[] DropEffects { get; }

	bool IsGrabbed { get; }

	IRawElementProviderSimple[] GetGrabbedItems();
}

/// <summary>Exposes an element that accepts a drop.</summary>
public interface IDropTargetProvider
{
	string DropEffect { get; }

	string[] DropEffects { get; }
}

/// <summary>Exposes a cell of a <see cref="IGridProvider"/>.</summary>
public interface IGridItemProvider
{
	int Column { get; }

	int ColumnSpan { get; }

	IRawElementProviderSimple ContainingGrid { get; }

	int Row { get; }

	int RowSpan { get; }
}

/// <summary>Exposes a control that lays out its items in rows and columns.</summary>
public interface IGridProvider
{
	int ColumnCount { get; }

	int RowCount { get; }

	IRawElementProviderSimple GetItem(int row, int column);
}

/// <summary>Exposes a container whose items are found by property value, even when virtualized.</summary>
public interface IItemContainerProvider
{
	IRawElementProviderSimple FindItemByProperty(IRawElementProviderSimple startAfter,
		AutomationProperty automationProperty, object value);
}

/// <summary>Exposes a control that presents its content in several views.</summary>
public interface IMultipleViewProvider
{
	int CurrentView { get; }

	int[] GetSupportedViews();

	string GetViewName(int viewId);

	void SetCurrentView(int viewId);
}

/// <summary>Gives a client access to the object model that backs an element.</summary>
public interface IObjectModelProvider
{
	object GetUnderlyingObjectModel();
}

/// <summary>Exposes a cell of a spreadsheet.</summary>
public interface ISpreadsheetItemProvider
{
	string Formula { get; }

	IRawElementProviderSimple[] GetAnnotationObjects();

	AnnotationType[] GetAnnotationTypes();
}

/// <summary>Exposes a spreadsheet whose cells are found by name.</summary>
public interface ISpreadsheetProvider
{
	IRawElementProviderSimple GetItemByName(string name);
}

/// <summary>Exposes the style, fill and shape of an element.</summary>
public interface IStylesProvider
{
	string ExtendedProperties { get; }

	global::Windows.UI.Color FillColor { get; }

	global::Windows.UI.Color FillPatternColor { get; }

	string FillPatternStyle { get; }

	string Shape { get; }

	int StyleId { get; }

	string StyleName { get; }
}

/// <summary>Lets a client test whether an element receives the next input of a given kind.</summary>
public interface ISynchronizedInputProvider
{
	void Cancel();

	void StartListening(SynchronizedInputType inputType);
}

/// <summary>Exposes a cell of a <see cref="ITableProvider"/>.</summary>
public interface ITableItemProvider
{
	IRawElementProviderSimple[] GetColumnHeaderItems();

	IRawElementProviderSimple[] GetRowHeaderItems();
}

/// <summary>Exposes a grid that has row and column headers.</summary>
public interface ITableProvider
{
	RowOrColumnMajor RowOrColumnMajor { get; }

	IRawElementProviderSimple[] GetColumnHeaders();

	IRawElementProviderSimple[] GetRowHeaders();
}

/// <summary>Exposes an element that can be moved, resized and rotated.</summary>
public interface ITransformProvider
{
	bool CanMove { get; }

	bool CanResize { get; }

	bool CanRotate { get; }

	void Move(double x, double y);

	void Resize(double width, double height);

	void Rotate(double degrees);
}

/// <summary>Exposes an element that can be zoomed.</summary>
public interface ITransformProvider2 : ITransformProvider
{
	bool CanZoom { get; }

	double MaxZoom { get; }

	double MinZoom { get; }

	double ZoomLevel { get; }

	void Zoom(double zoom);

	void ZoomByUnit(ZoomUnit zoomUnit);
}

/// <summary>Exposes an element that is realized on demand (an item of a virtualized list).</summary>
public interface IVirtualizedItemProvider
{
	void Realize();
}

/// <summary>Exposes a window.</summary>
public interface IWindowProvider
{
	WindowInteractionState InteractionState { get; }

	bool IsModal { get; }

	bool IsTopmost { get; }

	bool Maximizable { get; }

	bool Minimizable { get; }

	WindowVisualState VisualState { get; }

	void Close();

	void SetVisualState(WindowVisualState state);

	bool WaitForInputIdle(int milliseconds);
}
