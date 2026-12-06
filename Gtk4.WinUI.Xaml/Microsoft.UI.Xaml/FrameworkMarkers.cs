using Windows.ApplicationModel;

namespace Microsoft.UI.Xaml;

/// <summary>The API contract marker of the WinUI types (no members: only its name is used in metadata).</summary>
public enum WinUIContract
{
}

/// <summary>The API contract marker of the XAML types (no members: only its name is used in metadata).</summary>
public enum XamlContract
{
}

/// <summary>Whether the app asks for the pointer (mouse emulation) mode of an Xbox-style device.</summary>
public enum ApplicationRequiresPointerMode
{
	Auto = 0,
	WhenRequested = 1,
}

/// <summary>The text attributes of UI Automation (their attribute ids).</summary>
public enum AutomationTextAttributesEnum
{
	AnimationStyleAttribute = 40000,
	BackgroundColorAttribute = 40001,
	BulletStyleAttribute = 40002,
	CapStyleAttribute = 40003,
	CultureAttribute = 40004,
	FontNameAttribute = 40005,
	FontSizeAttribute = 40006,
	FontWeightAttribute = 40007,
	ForegroundColorAttribute = 40008,
	HorizontalTextAlignmentAttribute = 40009,
	IndentationFirstLineAttribute = 40010,
	IndentationLeadingAttribute = 40011,
	IndentationTrailingAttribute = 40012,
	IsHiddenAttribute = 40013,
	IsItalicAttribute = 40014,
	IsReadOnlyAttribute = 40015,
	IsSubscriptAttribute = 40016,
	IsSuperscriptAttribute = 40017,
	MarginBottomAttribute = 40018,
	MarginLeadingAttribute = 40019,
	MarginTopAttribute = 40020,
	MarginTrailingAttribute = 40021,
	OutlineStylesAttribute = 40022,
	OverlineColorAttribute = 40023,
	OverlineStyleAttribute = 40024,
	StrikethroughColorAttribute = 40025,
	StrikethroughStyleAttribute = 40026,
	TabsAttribute = 40027,
	TextFlowDirectionsAttribute = 40028,
	UnderlineColorAttribute = 40029,
	UnderlineStyleAttribute = 40030,
	AnnotationTypesAttribute = 40031,
	AnnotationObjectsAttribute = 40032,
	StyleNameAttribute = 40033,
	StyleIdAttribute = 40034,
	LinkAttribute = 40035,
	IsActiveAttribute = 40036,
	SelectionActiveEndAttribute = 40037,
	CaretPositionAttribute = 40038,
	CaretBidiModeAttribute = 40039,
}

public delegate void SuspendingEventHandler(object sender, SuspendingEventArgs e);

public delegate void EnteredBackgroundEventHandler(object sender, EnteredBackgroundEventArgs e);

public delegate void LeavingBackgroundEventHandler(object sender, LeavingBackgroundEventArgs e);

/// <summary>
/// The arguments of a failed media load, with the trace of the failure. The layer raises
/// <c>ExceptionRoutedEventArgs</c> for its images and media; this type is for code that creates or inspects the
/// richer arguments.
/// </summary>
public sealed class MediaFailedRoutedEventArgs : ExceptionRoutedEventArgs
{
	internal MediaFailedRoutedEventArgs(string errorMessage, string errorTrace) : base(errorMessage)
	{
		ErrorTrace = errorTrace;
	}

	public string ErrorTrace { get; }
}
