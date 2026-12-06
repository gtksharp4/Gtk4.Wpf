namespace Microsoft.UI.Xaml.Automation;

public enum AnnotationType
{
	Unknown = 60000,
	SpellingError = 60001,
	GrammarError = 60002,
	Comment = 60003,
	FormulaError = 60004,
	TrackChanges = 60005,
	Header = 60006,
	Footer = 60007,
	Highlighted = 60008,
	Endnote = 60009,
	Footnote = 60010,
	InsertionChange = 60011,
	DeletionChange = 60012,
	MoveChange = 60013,
	FormatChange = 60014,
	UnsyncedChange = 60015,
	EditingLockedChange = 60016,
	ExternalChange = 60017,
	ConflictingChange = 60018,
	Author = 60019,
	AdvancedProofingIssue = 60020,
	DataValidationError = 60021,
	CircularReferenceError = 60022,
}

public enum AutomationActiveEnd
{
	None = 0,
	Start = 1,
	End = 2,
}

public enum AutomationAnimationStyle
{
	None = 0,
	LasVegasLights = 1,
	BlinkingBackground = 2,
	SparkleText = 3,
	MarchingBlackAnts = 4,
	MarchingRedAnts = 5,
	Shimmer = 6,
	Other = 7,
}

public enum AutomationBulletStyle
{
	None = 0,
	HollowRoundBullet = 1,
	FilledRoundBullet = 2,
	HollowSquareBullet = 3,
	FilledSquareBullet = 4,
	DashBullet = 5,
	Other = 6,
}

public enum AutomationCaretBidiMode
{
	LTR = 0,
	RTL = 1,
}

public enum AutomationCaretPosition
{
	Unknown = 0,
	EndOfLine = 1,
	BeginningOfLine = 2,
}

public enum AutomationFlowDirections
{
	Default = 0,
	RightToLeft = 1,
	BottomToTop = 2,
	Vertical = 3,
}

public enum AutomationOutlineStyles
{
	None = 0,
	Outline = 1,
	Shadow = 2,
	Engraved = 3,
	Embossed = 4,
}

public enum AutomationStyleId
{
	Heading1 = 70001,
	Heading2 = 70002,
	Heading3 = 70003,
	Heading4 = 70004,
	Heading5 = 70005,
	Heading6 = 70006,
	Heading7 = 70007,
	Heading8 = 70008,
	Heading9 = 70009,
	Title = 70010,
	Subtitle = 70011,
	Normal = 70012,
	Emphasis = 70013,
	Quote = 70014,
	BulletedList = 70015,
}

public enum AutomationTextDecorationLineStyle
{
	None = 0,
	Single = 1,
	WordsOnly = 2,
	Double = 3,
	Dot = 4,
	Dash = 5,
	DashDot = 6,
	DashDotDot = 7,
	Wavy = 8,
	ThickSingle = 9,
	DoubleWavy = 10,
	ThickWavy = 11,
	LongDash = 12,
	ThickDash = 13,
	ThickDashDot = 14,
	ThickDashDotDot = 15,
	ThickDot = 16,
	ThickLongDash = 17,
	Other = 18,
}

public enum AutomationTextEditChangeType
{
	None = 0,
	AutoCorrect = 1,
	Composition = 2,
	CompositionFinalized = 3,
}

public enum DockPosition
{
	Top = 0,
	Left = 1,
	Bottom = 2,
	Right = 3,
	Fill = 4,
	None = 5,
}

public enum RowOrColumnMajor
{
	RowMajor = 0,
	ColumnMajor = 1,
	Indeterminate = 2,
}

public enum SupportedTextSelection
{
	None = 0,
	Single = 1,
	Multiple = 2,
}

[global::System.Flags]
public enum SynchronizedInputType
{
	KeyUp = 1,
	KeyDown = 2,
	LeftMouseUp = 4,
	LeftMouseDown = 8,
	RightMouseUp = 16,
	RightMouseDown = 32,
}

public enum WindowInteractionState
{
	Running = 0,
	Closing = 1,
	ReadyForUserInteraction = 2,
	BlockedByModalWindow = 3,
	NotResponding = 4,
}

public enum WindowVisualState
{
	Normal = 0,
	Maximized = 1,
	Minimized = 2,
}

public enum ZoomUnit
{
	NoAmount = 0,
	LargeDecrement = 1,
	SmallDecrement = 2,
	LargeIncrement = 3,
	SmallIncrement = 4,
}
