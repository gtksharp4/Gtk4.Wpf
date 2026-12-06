using System;
using System.Collections.Generic;
using System.Linq;

namespace Microsoft.UI.Text;

abstract class ParaTarget
{
	internal abstract IReadOnlyList<ParaAttr> Read();

	internal abstract void Edit(Func<ParaAttr, ParaAttr> edit);
}

sealed class RangeParaTarget : ParaTarget
{
	readonly TextFormatStore _store;
	readonly Func<(int Start, int End)> _range;

	internal RangeParaTarget(TextFormatStore store, Func<(int Start, int End)> range)
	{
		_store = store;
		_range = range;
	}

	internal override IReadOnlyList<ParaAttr> Read()
	{
		var (start, end) = _range();
		return _store.ResolvedParas(start, end).ToList();
	}

	internal override void Edit(Func<ParaAttr, ParaAttr> edit)
	{
		var (start, end) = _range();
		_store.EditParas(start, end, edit);
	}
}

sealed class DefaultParaTarget : ParaTarget
{
	readonly TextFormatStore _store;

	internal DefaultParaTarget(TextFormatStore store)
	{
		_store = store;
	}

	internal override IReadOnlyList<ParaAttr> Read() => new[] { _store.ResolvedDefaultPara() };

	internal override void Edit(Func<ParaAttr, ParaAttr> edit)
	{
		var edited = edit(_store.DefaultPara);
		if (edited == _store.DefaultPara)
			return;
		_store.DefaultPara = edited;
		_store.RaiseChanged();
	}
}

sealed class CloneParaTarget : ParaTarget
{
	ParaAttr _attr;

	internal CloneParaTarget(ParaAttr attr)
	{
		_attr = attr;
	}

	internal override IReadOnlyList<ParaAttr> Read() => new[] { _attr };

	internal override void Edit(Func<ParaAttr, ParaAttr> edit) => _attr = edit(_attr);
}

/// <summary>
/// <see cref="ITextParagraphFormat"/> over a <see cref="ParaTarget"/>. A range answers for every paragraph it touches and
/// writes to all of them. Alignment, the indents (FirstLineIndent is relative to LeftIndent, as in the real control),
/// SpaceBefore, SpaceAfter and the line spacing of rules Single, OneAndHalf, Double, Multiple and Percent are drawn; the
/// list properties (ListType and the rest), tab stops, Style and the page and keep flags are stored and read back only
/// (the box draws no list markers, tab stops, headings or pages). AtLeast and Exactly line spacing is stored, not drawn.
/// </summary>
sealed class ParagraphFormat : ITextParagraphFormat
{
	readonly ParaTarget _target;

	internal ParagraphFormat(ParaTarget target)
	{
		_target = target;
	}

	static T? Mix<T>(T? a, T? b) where T : struct => Equals(a, b) ? a : null;

	ParaAttr Aggregate()
	{
		var items = _target.Read();
		var agg = items[0];
		for (int i = 1; i < items.Count; i++)
		{
			var o = items[i];
			if (o == agg)
				continue;
			agg = new ParaAttr
			{
				Alignment = Mix(agg.Alignment, o.Alignment),
				FirstLineIndent = Mix(agg.FirstLineIndent, o.FirstLineIndent),
				LeftIndent = Mix(agg.LeftIndent, o.LeftIndent),
				RightIndent = Mix(agg.RightIndent, o.RightIndent),
				SpaceBefore = Mix(agg.SpaceBefore, o.SpaceBefore),
				SpaceAfter = Mix(agg.SpaceAfter, o.SpaceAfter),
				LineSpacingRule = Mix(agg.LineSpacingRule, o.LineSpacingRule),
				LineSpacing = Mix(agg.LineSpacing, o.LineSpacing),
				ListType = Mix(agg.ListType, o.ListType),
				ListAlignment = Mix(agg.ListAlignment, o.ListAlignment),
				ListStyle = Mix(agg.ListStyle, o.ListStyle),
				ListStart = Mix(agg.ListStart, o.ListStart),
				ListLevelIndex = Mix(agg.ListLevelIndex, o.ListLevelIndex),
				ListTab = Mix(agg.ListTab, o.ListTab),
				Style = Mix(agg.Style, o.Style),
				KeepTogether = Mix(agg.KeepTogether, o.KeepTogether),
				KeepWithNext = Mix(agg.KeepWithNext, o.KeepWithNext),
				PageBreakBefore = Mix(agg.PageBreakBefore, o.PageBreakBefore),
				NoLineNumber = Mix(agg.NoLineNumber, o.NoLineNumber),
				RightToLeft = Mix(agg.RightToLeft, o.RightToLeft),
				WidowControl = Mix(agg.WidowControl, o.WidowControl),
				Tabs = agg.TabsEqual(o) ? agg.Tabs : null,
			};
		}
		return agg;
	}

	static ParaAttr Describe(ITextParagraphFormat f)
	{
		static bool? Flag(FormatEffect e) => e == FormatEffect.On ? true : e == FormatEffect.Off ? false : (bool?)null;
		static float? Num(float v) => TextFormatUndefined.IsUndefined(v) ? (float?)null : v;
		static int? Int(int v) => v == TextFormatUndefined.Int32 ? (int?)null : v;
		var tabs = new List<TabStop>();
		for (int i = 0; i < f.TabCount; i++)
		{
			f.GetTab(i, out float position, out var align, out var leader);
			tabs.Add(new TabStop(position, align, leader));
		}
		return new ParaAttr
		{
			Alignment = f.Alignment == ParagraphAlignment.Undefined ? (ParagraphAlignment?)null : f.Alignment,
			FirstLineIndent = Num(f.FirstLineIndent),
			LeftIndent = Num(f.LeftIndent),
			RightIndent = Num(f.RightIndent),
			SpaceBefore = Num(f.SpaceBefore),
			SpaceAfter = Num(f.SpaceAfter),
			LineSpacingRule = f.LineSpacingRule == LineSpacingRule.Undefined ? (LineSpacingRule?)null : f.LineSpacingRule,
			LineSpacing = Num(f.LineSpacing),
			ListType = f.ListType == MarkerType.Undefined ? (MarkerType?)null : f.ListType,
			ListAlignment = f.ListAlignment == MarkerAlignment.Undefined ? (MarkerAlignment?)null : f.ListAlignment,
			ListStyle = f.ListStyle == MarkerStyle.Undefined ? (MarkerStyle?)null : f.ListStyle,
			ListStart = Int(f.ListStart),
			ListLevelIndex = Int(f.ListLevelIndex),
			ListTab = Num(f.ListTab),
			Style = f.Style == ParagraphStyle.Undefined ? (ParagraphStyle?)null : f.Style,
			KeepTogether = Flag(f.KeepTogether),
			KeepWithNext = Flag(f.KeepWithNext),
			PageBreakBefore = Flag(f.PageBreakBefore),
			NoLineNumber = Flag(f.NoLineNumber),
			RightToLeft = Flag(f.RightToLeft),
			WidowControl = Flag(f.WidowControl),
			Tabs = tabs.Count == 0 ? null : tabs,
		};
	}

	static FormatEffect Effect(bool? value) =>
		value is bool b ? (b ? FormatEffect.On : FormatEffect.Off) : FormatEffect.Undefined;

	void SetEffect(FormatEffect value, Func<ParaAttr, bool?> flag, Func<ParaAttr, bool, ParaAttr> apply)
	{
		bool on;
		switch (value)
		{
			case FormatEffect.On:
				on = true;
				break;
			case FormatEffect.Off:
				on = false;
				break;
			case FormatEffect.Toggle:
				on = flag(_target.Read()[0]) != true;
				break;
			default:
				return;
		}
		_target.Edit(a => apply(a, on));
	}

	void SetNumber(float value, Func<ParaAttr, float, ParaAttr> apply)
	{
		if (!TextFormatUndefined.IsUndefined(value))
			_target.Edit(a => apply(a, value));
	}

	public ParagraphAlignment Alignment
	{
		get => Aggregate().Alignment ?? ParagraphAlignment.Undefined;
		set
		{
			if (value != ParagraphAlignment.Undefined && Enum.IsDefined(typeof(ParagraphAlignment), value))
				_target.Edit(a => a with { Alignment = value });
		}
	}

	public float FirstLineIndent => Aggregate().FirstLineIndent ?? TextFormatUndefined.Single;

	public FormatEffect KeepTogether
	{
		get => Effect(Aggregate().KeepTogether);
		set => SetEffect(value, a => a.KeepTogether, (a, on) => a with { KeepTogether = on });
	}

	public FormatEffect KeepWithNext
	{
		get => Effect(Aggregate().KeepWithNext);
		set => SetEffect(value, a => a.KeepWithNext, (a, on) => a with { KeepWithNext = on });
	}

	public float LeftIndent => Aggregate().LeftIndent ?? TextFormatUndefined.Single;

	public float LineSpacing => Aggregate().LineSpacing ?? TextFormatUndefined.Single;

	public LineSpacingRule LineSpacingRule => Aggregate().LineSpacingRule ?? LineSpacingRule.Undefined;

	public MarkerAlignment ListAlignment
	{
		get => Aggregate().ListAlignment ?? MarkerAlignment.Undefined;
		set
		{
			if (value != MarkerAlignment.Undefined && Enum.IsDefined(typeof(MarkerAlignment), value))
				_target.Edit(a => a with { ListAlignment = value });
		}
	}

	public int ListLevelIndex
	{
		get => Aggregate().ListLevelIndex ?? TextFormatUndefined.Int32;
		set
		{
			if (value != TextFormatUndefined.Int32)
				_target.Edit(a => a with { ListLevelIndex = value });
		}
	}

	public int ListStart
	{
		get => Aggregate().ListStart ?? TextFormatUndefined.Int32;
		set
		{
			if (value != TextFormatUndefined.Int32)
				_target.Edit(a => a with { ListStart = value });
		}
	}

	public MarkerStyle ListStyle
	{
		get => Aggregate().ListStyle ?? MarkerStyle.Undefined;
		set
		{
			if (value != MarkerStyle.Undefined && Enum.IsDefined(typeof(MarkerStyle), value))
				_target.Edit(a => a with { ListStyle = value });
		}
	}

	public float ListTab
	{
		get => Aggregate().ListTab ?? TextFormatUndefined.Single;
		set => SetNumber(value, (a, v) => a with { ListTab = v });
	}

	public MarkerType ListType
	{
		get => Aggregate().ListType ?? MarkerType.Undefined;
		set
		{
			if (value != MarkerType.Undefined && Enum.IsDefined(typeof(MarkerType), value))
				_target.Edit(a => a with { ListType = value });
		}
	}

	public FormatEffect NoLineNumber
	{
		get => Effect(Aggregate().NoLineNumber);
		set => SetEffect(value, a => a.NoLineNumber, (a, on) => a with { NoLineNumber = on });
	}

	public FormatEffect PageBreakBefore
	{
		get => Effect(Aggregate().PageBreakBefore);
		set => SetEffect(value, a => a.PageBreakBefore, (a, on) => a with { PageBreakBefore = on });
	}

	public float RightIndent
	{
		get => Aggregate().RightIndent ?? TextFormatUndefined.Single;
		set => SetNumber(value, (a, v) => a with { RightIndent = v });
	}

	public FormatEffect RightToLeft
	{
		get => Effect(Aggregate().RightToLeft);
		set => SetEffect(value, a => a.RightToLeft, (a, on) => a with { RightToLeft = on });
	}

	public float SpaceAfter
	{
		get => Aggregate().SpaceAfter ?? TextFormatUndefined.Single;
		set => SetNumber(value, (a, v) => a with { SpaceAfter = v });
	}

	public float SpaceBefore
	{
		get => Aggregate().SpaceBefore ?? TextFormatUndefined.Single;
		set => SetNumber(value, (a, v) => a with { SpaceBefore = v });
	}

	public ParagraphStyle Style
	{
		get => Aggregate().Style ?? ParagraphStyle.Undefined;
		set
		{
			if (value != ParagraphStyle.Undefined && Enum.IsDefined(typeof(ParagraphStyle), value))
				_target.Edit(a => a with { Style = value });
		}
	}

	public int TabCount => Aggregate().Tabs?.Count ?? 0;

	public FormatEffect WidowControl
	{
		get => Effect(Aggregate().WidowControl);
		set => SetEffect(value, a => a.WidowControl, (a, on) => a with { WidowControl = on });
	}

	/// <summary>Adds a tab stop (a stop at the same position is replaced); stored only, the box does not draw tab stops.</summary>
	public void AddTab(float position, TabAlignment align, TabLeader leader)
	{
		if (position < 0f || TextFormatUndefined.IsUndefined(position))
			throw new ArgumentOutOfRangeException(nameof(position));
		_target.Edit(a =>
		{
			var tabs = (a.Tabs ?? Array.Empty<TabStop>()).Where(t => t.Position != position).ToList();
			tabs.Add(new TabStop(position, align, leader));
			return a with { Tabs = tabs.OrderBy(t => t.Position).ToList() };
		});
	}

	public void ClearAllTabs() => _target.Edit(a => a with { Tabs = Array.Empty<TabStop>() });

	public void DeleteTab(float position) => _target.Edit(a =>
		a.Tabs == null ? a : a with { Tabs = a.Tabs.Where(t => t.Position != position).ToList() });

	public void GetTab(int index, out float position, out TabAlignment align, out TabLeader leader)
	{
		var tabs = Aggregate().Tabs;
		if (tabs == null || index < 0 || index >= tabs.Count)
			throw new ArgumentOutOfRangeException(nameof(index));
		(position, align, leader) = (tabs[index].Position, tabs[index].Align, tabs[index].Leader);
	}

	/// <summary>
	/// Sets the indents in points; a value that is not defined (-9999999) is left as it is. FirstLineIndent is
	/// relative to LeftIndent.
	/// </summary>
	public void SetIndents(float start, float left, float right) => _target.Edit(a => a with
	{
		FirstLineIndent = TextFormatUndefined.IsUndefined(start) ? a.FirstLineIndent : start,
		LeftIndent = TextFormatUndefined.IsUndefined(left) ? a.LeftIndent : left,
		RightIndent = TextFormatUndefined.IsUndefined(right) ? a.RightIndent : right,
	});

	/// <summary>
	/// Sets the line spacing. Single, OneAndHalf and Double ignore <paramref name="spacing"/>; AtLeast and Exactly take
	/// points; Multiple takes lines (1.5 is one and a half lines); Percent takes a percentage of a single line.
	/// </summary>
	public void SetLineSpacing(LineSpacingRule rule, float spacing)
	{
		if (rule == LineSpacingRule.Undefined || !Enum.IsDefined(typeof(LineSpacingRule), rule))
			return;
		if (rule is LineSpacingRule.AtLeast or LineSpacingRule.Exactly or LineSpacingRule.Multiple or LineSpacingRule.Percent
			&& (spacing < 0f || TextFormatUndefined.IsUndefined(spacing)))
			throw new ArgumentOutOfRangeException(nameof(spacing));
		float value = rule switch
		{
			LineSpacingRule.Single => 0f,
			LineSpacingRule.OneAndHalf => 0f,
			LineSpacingRule.Double => 0f,
			_ => spacing,
		};
		_target.Edit(a => a with { LineSpacingRule = rule, LineSpacing = value });
	}

	public ITextParagraphFormat GetClone() => new ParagraphFormat(new CloneParaTarget(Aggregate()));

	public bool IsEqual(ITextParagraphFormat format)
	{
		if (format == null)
			throw new ArgumentNullException(nameof(format));
		var mine = Aggregate();
		var other = Describe(format);
		return (mine with { Tabs = null }) == (other with { Tabs = null }) && mine.TabsEqual(other);
	}

	public void SetClone(ITextParagraphFormat format)
	{
		if (format == null)
			throw new ArgumentNullException(nameof(format));
		var source = Describe(format);
		_target.Edit(a => source.Over(a));
	}
}
