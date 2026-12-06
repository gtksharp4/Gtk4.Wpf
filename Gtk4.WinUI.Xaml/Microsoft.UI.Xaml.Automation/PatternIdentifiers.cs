using WpfAutomation = System.Windows.Automation;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class SelectionPatternIdentifiers
{
	SelectionPatternIdentifiers()
	{
	}

	public static AutomationProperty SelectionProperty { get; } =
		UiaProperty.Of(WpfAutomation.SelectionPatternIdentifiers.SelectionProperty);

	public static AutomationProperty CanSelectMultipleProperty { get; } =
		UiaProperty.Of(WpfAutomation.SelectionPatternIdentifiers.CanSelectMultipleProperty);

	public static AutomationProperty IsSelectionRequiredProperty { get; } =
		UiaProperty.Of(WpfAutomation.SelectionPatternIdentifiers.IsSelectionRequiredProperty);
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class ValuePatternIdentifiers
{
	ValuePatternIdentifiers()
	{
	}

	public static AutomationProperty IsReadOnlyProperty { get; } =
		UiaProperty.Of(WpfAutomation.ValuePatternIdentifiers.IsReadOnlyProperty);

	public static AutomationProperty ValueProperty { get; } =
		UiaProperty.Of(WpfAutomation.ValuePatternIdentifiers.ValueProperty);
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class RangeValuePatternIdentifiers
{
	RangeValuePatternIdentifiers()
	{
	}

	public static AutomationProperty IsReadOnlyProperty { get; } =
		UiaProperty.Of(WpfAutomation.RangeValuePatternIdentifiers.IsReadOnlyProperty);

	public static AutomationProperty LargeChangeProperty { get; } =
		UiaProperty.Of(WpfAutomation.RangeValuePatternIdentifiers.LargeChangeProperty);

	public static AutomationProperty MaximumProperty { get; } =
		UiaProperty.Of(WpfAutomation.RangeValuePatternIdentifiers.MaximumProperty);

	public static AutomationProperty MinimumProperty { get; } =
		UiaProperty.Of(WpfAutomation.RangeValuePatternIdentifiers.MinimumProperty);

	public static AutomationProperty SmallChangeProperty { get; } =
		UiaProperty.Of(WpfAutomation.RangeValuePatternIdentifiers.SmallChangeProperty);

	public static AutomationProperty ValueProperty { get; } =
		UiaProperty.Of(WpfAutomation.RangeValuePatternIdentifiers.ValueProperty);
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class ScrollPatternIdentifiers
{
	ScrollPatternIdentifiers()
	{
	}

	public static AutomationProperty HorizontalScrollPercentProperty { get; } =
		UiaProperty.Of(WpfAutomation.ScrollPatternIdentifiers.HorizontalScrollPercentProperty);

	public static AutomationProperty HorizontalViewSizeProperty { get; } =
		UiaProperty.Of(WpfAutomation.ScrollPatternIdentifiers.HorizontalViewSizeProperty);

	public static AutomationProperty HorizontallyScrollableProperty { get; } =
		UiaProperty.Of(WpfAutomation.ScrollPatternIdentifiers.HorizontallyScrollableProperty);

	public static AutomationProperty VerticalScrollPercentProperty { get; } =
		UiaProperty.Of(WpfAutomation.ScrollPatternIdentifiers.VerticalScrollPercentProperty);

	public static AutomationProperty VerticalViewSizeProperty { get; } =
		UiaProperty.Of(WpfAutomation.ScrollPatternIdentifiers.VerticalViewSizeProperty);

	public static AutomationProperty VerticallyScrollableProperty { get; } =
		UiaProperty.Of(WpfAutomation.ScrollPatternIdentifiers.VerticallyScrollableProperty);

	public static double NoScroll => -1;
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class ExpandCollapsePatternIdentifiers
{
	ExpandCollapsePatternIdentifiers()
	{
	}

	public static AutomationProperty ExpandCollapseStateProperty { get; } =
		UiaProperty.Of(WpfAutomation.ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty);
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class GridPatternIdentifiers
{
	GridPatternIdentifiers()
	{
	}

	public static AutomationProperty ColumnCountProperty { get; } =
		UiaProperty.Of(WpfAutomation.GridPatternIdentifiers.ColumnCountProperty);

	public static AutomationProperty RowCountProperty { get; } =
		UiaProperty.Of(WpfAutomation.GridPatternIdentifiers.RowCountProperty);
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class GridItemPatternIdentifiers
{
	GridItemPatternIdentifiers()
	{
	}

	public static AutomationProperty ColumnProperty { get; } =
		UiaProperty.Of(WpfAutomation.GridItemPatternIdentifiers.ColumnProperty);

	public static AutomationProperty ColumnSpanProperty { get; } =
		UiaProperty.Of(WpfAutomation.GridItemPatternIdentifiers.ColumnSpanProperty);

	public static AutomationProperty ContainingGridProperty { get; } =
		UiaProperty.Of(WpfAutomation.GridItemPatternIdentifiers.ContainingGridProperty);

	public static AutomationProperty RowProperty { get; } =
		UiaProperty.Of(WpfAutomation.GridItemPatternIdentifiers.RowProperty);

	public static AutomationProperty RowSpanProperty { get; } =
		UiaProperty.Of(WpfAutomation.GridItemPatternIdentifiers.RowSpanProperty);
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class TablePatternIdentifiers
{
	TablePatternIdentifiers()
	{
	}

	public static AutomationProperty ColumnHeadersProperty { get; } =
		UiaProperty.Of(WpfAutomation.TablePatternIdentifiers.ColumnHeadersProperty);

	public static AutomationProperty RowHeadersProperty { get; } =
		UiaProperty.Of(WpfAutomation.TablePatternIdentifiers.RowHeadersProperty);

	public static AutomationProperty RowOrColumnMajorProperty { get; } =
		UiaProperty.Of(WpfAutomation.TablePatternIdentifiers.RowOrColumnMajorProperty);
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class TableItemPatternIdentifiers
{
	TableItemPatternIdentifiers()
	{
	}

	public static AutomationProperty ColumnHeaderItemsProperty { get; } =
		UiaProperty.Of(WpfAutomation.TableItemPatternIdentifiers.ColumnHeaderItemsProperty);

	public static AutomationProperty RowHeaderItemsProperty { get; } =
		UiaProperty.Of(WpfAutomation.TableItemPatternIdentifiers.RowHeaderItemsProperty);
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class SelectionItemPatternIdentifiers
{
	SelectionItemPatternIdentifiers()
	{
	}

	public static AutomationProperty IsSelectedProperty { get; } =
		UiaProperty.Of(WpfAutomation.SelectionItemPatternIdentifiers.IsSelectedProperty);

	public static AutomationProperty SelectionContainerProperty { get; } =
		UiaProperty.Of(WpfAutomation.SelectionItemPatternIdentifiers.SelectionContainerProperty);
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class TogglePatternIdentifiers
{
	TogglePatternIdentifiers()
	{
	}

	public static AutomationProperty ToggleStateProperty { get; } =
		UiaProperty.Of(WpfAutomation.TogglePatternIdentifiers.ToggleStateProperty);
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class TransformPatternIdentifiers
{
	TransformPatternIdentifiers()
	{
	}

	public static AutomationProperty CanMoveProperty { get; } =
		UiaProperty.Of(WpfAutomation.TransformPatternIdentifiers.CanMoveProperty);

	public static AutomationProperty CanResizeProperty { get; } =
		UiaProperty.Of(WpfAutomation.TransformPatternIdentifiers.CanResizeProperty);

	public static AutomationProperty CanRotateProperty { get; } =
		UiaProperty.Of(WpfAutomation.TransformPatternIdentifiers.CanRotateProperty);
}

/// <summary>The UI Automation property identifiers of the pattern of the same name.</summary>
public sealed class WindowPatternIdentifiers
{
	WindowPatternIdentifiers()
	{
	}

	public static AutomationProperty CanMaximizeProperty { get; } =
		UiaProperty.Of(WpfAutomation.WindowPatternIdentifiers.CanMaximizeProperty);

	public static AutomationProperty CanMinimizeProperty { get; } =
		UiaProperty.Of(WpfAutomation.WindowPatternIdentifiers.CanMinimizeProperty);

	public static AutomationProperty IsModalProperty { get; } =
		UiaProperty.Of(WpfAutomation.WindowPatternIdentifiers.IsModalProperty);

	public static AutomationProperty IsTopmostProperty { get; } =
		UiaProperty.Of(WpfAutomation.WindowPatternIdentifiers.IsTopmostProperty);

	public static AutomationProperty WindowInteractionStateProperty { get; } =
		UiaProperty.Of(WpfAutomation.WindowPatternIdentifiers.WindowInteractionStateProperty);

	public static AutomationProperty WindowVisualStateProperty { get; } =
		UiaProperty.Of(WpfAutomation.WindowPatternIdentifiers.WindowVisualStateProperty);
}

/// <summary>The UI Automation property identifiers of the Annotation pattern.</summary>
public sealed class AnnotationPatternIdentifiers
{
	AnnotationPatternIdentifiers()
	{
	}

	public static AutomationProperty AnnotationTypeIdProperty { get; } =
		UiaProperty.Of(30113, "AnnotationPattern", "AnnotationTypeId");

	public static AutomationProperty AnnotationTypeNameProperty { get; } =
		UiaProperty.Of(30114, "AnnotationPattern", "AnnotationTypeName");

	public static AutomationProperty AuthorProperty { get; } = UiaProperty.Of(30115, "AnnotationPattern", "Author");

	public static AutomationProperty DateTimeProperty { get; } =
		UiaProperty.Of(30116, "AnnotationPattern", "DateTime");

	public static AutomationProperty TargetProperty { get; } = UiaProperty.Of(30117, "AnnotationPattern", "Target");
}

/// <summary>The UI Automation property identifiers of the Dock pattern.</summary>
public sealed class DockPatternIdentifiers
{
	DockPatternIdentifiers()
	{
	}

	public static AutomationProperty DockPositionProperty { get; } =
		UiaProperty.Of(30069, "DockPattern", "DockPosition");
}

/// <summary>The UI Automation property identifiers of the Drag pattern.</summary>
public sealed class DragPatternIdentifiers
{
	DragPatternIdentifiers()
	{
	}

	public static AutomationProperty DropEffectProperty { get; } = UiaProperty.Of(30139, "DragPattern", "DropEffect");

	public static AutomationProperty DropEffectsProperty { get; } =
		UiaProperty.Of(30140, "DragPattern", "DropEffects");

	public static AutomationProperty GrabbedItemsProperty { get; } =
		UiaProperty.Of(30144, "DragPattern", "GrabbedItems");

	public static AutomationProperty IsGrabbedProperty { get; } = UiaProperty.Of(30138, "DragPattern", "IsGrabbed");
}

/// <summary>The UI Automation property identifiers of the DropTarget pattern.</summary>
public sealed class DropTargetPatternIdentifiers
{
	DropTargetPatternIdentifiers()
	{
	}

	public static AutomationProperty DropTargetEffectProperty { get; } =
		UiaProperty.Of(30142, "DropTargetPattern", "DropTargetEffect");

	public static AutomationProperty DropTargetEffectsProperty { get; } =
		UiaProperty.Of(30143, "DropTargetPattern", "DropTargetEffects");
}

/// <summary>The UI Automation property identifiers of the MultipleView pattern.</summary>
public sealed class MultipleViewPatternIdentifiers
{
	MultipleViewPatternIdentifiers()
	{
	}

	public static AutomationProperty CurrentViewProperty { get; } =
		UiaProperty.Of(30071, "MultipleViewPattern", "CurrentView");

	public static AutomationProperty SupportedViewsProperty { get; } =
		UiaProperty.Of(30072, "MultipleViewPattern", "SupportedViews");
}

/// <summary>The UI Automation property identifiers of the SpreadsheetItem pattern.</summary>
public sealed class SpreadsheetItemPatternIdentifiers
{
	SpreadsheetItemPatternIdentifiers()
	{
	}

	public static AutomationProperty FormulaProperty { get; } =
		UiaProperty.Of(30129, "SpreadsheetItemPattern", "Formula");
}

/// <summary>The UI Automation property identifiers of the Styles pattern.</summary>
public sealed class StylesPatternIdentifiers
{
	StylesPatternIdentifiers()
	{
	}

	public static AutomationProperty ExtendedPropertiesProperty { get; } =
		UiaProperty.Of(30126, "StylesPattern", "ExtendedProperties");

	public static AutomationProperty FillColorProperty { get; } = UiaProperty.Of(30122, "StylesPattern", "FillColor");

	public static AutomationProperty FillPatternColorProperty { get; } =
		UiaProperty.Of(30125, "StylesPattern", "FillPatternColor");

	public static AutomationProperty FillPatternStyleProperty { get; } =
		UiaProperty.Of(30123, "StylesPattern", "FillPatternStyle");

	public static AutomationProperty ShapeProperty { get; } = UiaProperty.Of(30124, "StylesPattern", "Shape");

	public static AutomationProperty StyleIdProperty { get; } = UiaProperty.Of(30120, "StylesPattern", "StyleId");

	public static AutomationProperty StyleNameProperty { get; } =
		UiaProperty.Of(30121, "StylesPattern", "StyleName");
}

/// <summary>The UI Automation property identifiers of the Transform2 pattern (zoom).</summary>
public sealed class TransformPattern2Identifiers
{
	TransformPattern2Identifiers()
	{
	}

	public static AutomationProperty CanZoomProperty { get; } =
		UiaProperty.Of(30133, "TransformPattern2", "CanZoom");

	public static AutomationProperty MaxZoomProperty { get; } =
		UiaProperty.Of(30147, "TransformPattern2", "ZoomMaximum");

	public static AutomationProperty MinZoomProperty { get; } =
		UiaProperty.Of(30146, "TransformPattern2", "ZoomMinimum");

	public static AutomationProperty ZoomLevelProperty { get; } =
		UiaProperty.Of(30145, "TransformPattern2", "ZoomLevel");
}
