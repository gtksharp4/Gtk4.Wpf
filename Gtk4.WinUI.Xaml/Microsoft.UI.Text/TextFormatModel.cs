using System.Collections.Generic;
using System.Linq;
using global::Windows.UI.Text;

namespace Microsoft.UI.Text;

/// <summary>
/// The character format of one character, or of a format object: every field is an override, null meaning "not set"
/// (the document default decides) or, on a clone read from a mixed range, "undefined".
/// </summary>
sealed record CharAttr
{
	public int? Weight { get; init; }

	public global::Windows.UI.Text.FontStyle? Style { get; init; }

	public FontStretch? Stretch { get; init; }

	public UnderlineType? Underline { get; init; }

	public bool? Strikethrough { get; init; }

	public bool? Subscript { get; init; }

	public bool? Superscript { get; init; }

	public bool? AllCaps { get; init; }

	public bool? SmallCaps { get; init; }

	public bool? Hidden { get; init; }

	public bool? Outline { get; init; }

	public bool? ProtectedText { get; init; }

	public float? Size { get; init; }

	public float? Position { get; init; }

	public float? Spacing { get; init; }

	public float? Kerning { get; init; }

	public string? Name { get; init; }

	public string? LanguageTag { get; init; }

	public global::Windows.UI.Color? Foreground { get; init; }

	public global::Windows.UI.Color? Background { get; init; }

	public TextScript? Script { get; init; }

	/// <summary>The link a range carries (ITextRange.Link), as it was set; null or empty for no link.</summary>
	public string? Link { get; init; }

	/// <summary>This attribute where set, else <paramref name="below"/>.</summary>
	public CharAttr Over(CharAttr below) => new CharAttr
	{
		Weight = Weight ?? below.Weight,
		Style = Style ?? below.Style,
		Stretch = Stretch ?? below.Stretch,
		Underline = Underline ?? below.Underline,
		Strikethrough = Strikethrough ?? below.Strikethrough,
		Subscript = Subscript ?? below.Subscript,
		Superscript = Superscript ?? below.Superscript,
		AllCaps = AllCaps ?? below.AllCaps,
		SmallCaps = SmallCaps ?? below.SmallCaps,
		Hidden = Hidden ?? below.Hidden,
		Outline = Outline ?? below.Outline,
		ProtectedText = ProtectedText ?? below.ProtectedText,
		Size = Size ?? below.Size,
		Position = Position ?? below.Position,
		Spacing = Spacing ?? below.Spacing,
		Kerning = Kerning ?? below.Kerning,
		Name = Name ?? below.Name,
		LanguageTag = LanguageTag ?? below.LanguageTag,
		Foreground = Foreground ?? below.Foreground,
		Background = Background ?? below.Background,
		Script = Script ?? below.Script,
		Link = Link ?? below.Link,
	};

	public static readonly CharAttr None = new CharAttr();
}

/// <summary>One tab stop of a paragraph.</summary>
readonly record struct TabStop(float Position, TabAlignment Align, TabLeader Leader);

/// <summary>The paragraph format of one paragraph (every character of it holds the same value); see <see cref="CharAttr"/>.</summary>
sealed record ParaAttr
{
	public ParagraphAlignment? Alignment { get; init; }

	public float? FirstLineIndent { get; init; }

	public float? LeftIndent { get; init; }

	public float? RightIndent { get; init; }

	public float? SpaceBefore { get; init; }

	public float? SpaceAfter { get; init; }

	public LineSpacingRule? LineSpacingRule { get; init; }

	public float? LineSpacing { get; init; }

	public MarkerType? ListType { get; init; }

	public MarkerAlignment? ListAlignment { get; init; }

	public MarkerStyle? ListStyle { get; init; }

	public int? ListStart { get; init; }

	public int? ListLevelIndex { get; init; }

	public float? ListTab { get; init; }

	public ParagraphStyle? Style { get; init; }

	public bool? KeepTogether { get; init; }

	public bool? KeepWithNext { get; init; }

	public bool? PageBreakBefore { get; init; }

	public bool? NoLineNumber { get; init; }

	public bool? RightToLeft { get; init; }

	public bool? WidowControl { get; init; }

	/// <summary>The tab stops, sorted by position; null when none were set (the default).</summary>
	public IReadOnlyList<TabStop>? Tabs { get; init; }

	/// <summary>Value equality with the tab stops compared by content (the generated one compares the list by reference).</summary>
	public bool Equals(ParaAttr? other) => other is not null &&
		(ReferenceEquals(this, other) ||
		(Alignment == other.Alignment &&
		FirstLineIndent == other.FirstLineIndent &&
		LeftIndent == other.LeftIndent &&
		RightIndent == other.RightIndent &&
		SpaceBefore == other.SpaceBefore &&
		SpaceAfter == other.SpaceAfter &&
		LineSpacingRule == other.LineSpacingRule &&
		LineSpacing == other.LineSpacing &&
		ListType == other.ListType &&
		ListAlignment == other.ListAlignment &&
		ListStyle == other.ListStyle &&
		ListStart == other.ListStart &&
		ListLevelIndex == other.ListLevelIndex &&
		ListTab == other.ListTab &&
		Style == other.Style &&
		KeepTogether == other.KeepTogether &&
		KeepWithNext == other.KeepWithNext &&
		PageBreakBefore == other.PageBreakBefore &&
		NoLineNumber == other.NoLineNumber &&
		RightToLeft == other.RightToLeft &&
		WidowControl == other.WidowControl &&
		TabsEqual(other)));

	public override int GetHashCode()
	{
		var h = new global::System.HashCode();
		h.Add(Alignment);
		h.Add(FirstLineIndent);
		h.Add(LeftIndent);
		h.Add(RightIndent);
		h.Add(SpaceBefore);
		h.Add(SpaceAfter);
		h.Add(LineSpacingRule);
		h.Add(LineSpacing);
		h.Add(ListType);
		h.Add(ListAlignment);
		h.Add(ListStyle);
		h.Add(ListStart);
		h.Add(ListLevelIndex);
		h.Add(ListTab);
		h.Add(Style);
		h.Add(KeepTogether);
		h.Add(KeepWithNext);
		h.Add(PageBreakBefore);
		h.Add(NoLineNumber);
		h.Add(RightToLeft);
		h.Add(WidowControl);
		foreach (var t in Tabs ?? global::System.Array.Empty<TabStop>())
			h.Add(t);
		return h.ToHashCode();
	}

	public ParaAttr Over(ParaAttr below) => new ParaAttr
	{
		Alignment = Alignment ?? below.Alignment,
		FirstLineIndent = FirstLineIndent ?? below.FirstLineIndent,
		LeftIndent = LeftIndent ?? below.LeftIndent,
		RightIndent = RightIndent ?? below.RightIndent,
		SpaceBefore = SpaceBefore ?? below.SpaceBefore,
		SpaceAfter = SpaceAfter ?? below.SpaceAfter,
		LineSpacingRule = LineSpacingRule ?? below.LineSpacingRule,
		LineSpacing = LineSpacing ?? below.LineSpacing,
		ListType = ListType ?? below.ListType,
		ListAlignment = ListAlignment ?? below.ListAlignment,
		ListStyle = ListStyle ?? below.ListStyle,
		ListStart = ListStart ?? below.ListStart,
		ListLevelIndex = ListLevelIndex ?? below.ListLevelIndex,
		ListTab = ListTab ?? below.ListTab,
		Style = Style ?? below.Style,
		KeepTogether = KeepTogether ?? below.KeepTogether,
		KeepWithNext = KeepWithNext ?? below.KeepWithNext,
		PageBreakBefore = PageBreakBefore ?? below.PageBreakBefore,
		NoLineNumber = NoLineNumber ?? below.NoLineNumber,
		RightToLeft = RightToLeft ?? below.RightToLeft,
		WidowControl = WidowControl ?? below.WidowControl,
		Tabs = Tabs ?? below.Tabs,
	};

	public bool TabsEqual(ParaAttr other) => (Tabs ?? global::System.Array.Empty<TabStop>()).SequenceEqual(
		other.Tabs ?? global::System.Array.Empty<TabStop>());

	public static readonly ParaAttr None = new ParaAttr();
}
