using System;
using System.Collections.Generic;
using System.Linq;
using global::Windows.UI.Text;

namespace Microsoft.UI.Text;

/// <summary>What a format object reads and writes: a range, the document default, or a detached copy.</summary>
abstract class CharTarget
{
	/// <summary>The resolved formats, at least one; a null field means undefined (a detached copy of a mixed range).</summary>
	internal abstract IReadOnlyList<CharAttr> Read();

	internal abstract void Edit(Func<CharAttr, CharAttr> edit);
}

sealed class RangeCharTarget : CharTarget
{
	readonly TextFormatStore _store;
	readonly Func<(int Start, int End)> _range;
	readonly Func<bool>? _following;

	internal RangeCharTarget(TextFormatStore store, Func<(int Start, int End)> range, Func<bool>? following = null)
	{
		_store = store;
		_range = range;
		_following = following;
	}

	internal override IReadOnlyList<CharAttr> Read()
	{
		var (start, end) = _range();
		return _store.ResolvedChars(start, end, _following?.Invoke() ?? false).ToList();
	}

	internal override void Edit(Func<CharAttr, CharAttr> edit)
	{
		var (start, end) = _range();
		_store.EditChars(start, end, edit);
	}
}

sealed class DefaultCharTarget : CharTarget
{
	readonly TextFormatStore _store;

	internal DefaultCharTarget(TextFormatStore store)
	{
		_store = store;
	}

	internal override IReadOnlyList<CharAttr> Read() => new[] { _store.ResolvedDefaultChar() };

	internal override void Edit(Func<CharAttr, CharAttr> edit)
	{
		var edited = edit(_store.DefaultChar);
		if (edited == _store.DefaultChar)
			return;
		_store.DefaultChar = edited;
		_store.RaiseChanged();
	}
}

sealed class CloneCharTarget : CharTarget
{
	CharAttr _attr;

	internal CloneCharTarget(CharAttr attr)
	{
		_attr = attr;
	}

	internal override IReadOnlyList<CharAttr> Read() => new[] { _attr };

	internal override void Edit(Func<CharAttr, CharAttr> edit) => _attr = edit(_attr);
}

/// <summary>The values a format reports for a mixed range (the Text Object Model's tomUndefined).</summary>
static class TextFormatUndefined
{
	internal const int Int32 = -9999999;

	internal const float Single = -9999999f;

	internal static readonly global::Windows.UI.Color Color = global::Windows.UI.Color.FromArgb(0xFF, 0x67, 0x69, 0x81);

	internal static readonly global::Windows.UI.Text.FontStyle FontStyle = (global::Windows.UI.Text.FontStyle)Int32;

	internal static bool IsUndefined(float value) => value == Single;

	internal static bool IsUndefined(global::Windows.UI.Color value) => value == Color;
}

/// <summary>
/// <see cref="ITextCharacterFormat"/> over a <see cref="CharTarget"/>. Bold is a weight of 700 or more and Weight sets the
/// bold state, Italic is a style other than Normal. Subscript and Superscript scale the text and move it down or up; the
/// remaining effects (Outline, ProtectedText, Kerning, LanguageTag, TextScript) are stored and read back but not drawn.
/// A range that is an insertion point reads the format of the character before it and ignores writes (the format of text
/// typed there is not modelled).
/// </summary>
sealed class CharacterFormat : ITextCharacterFormat
{
	readonly CharTarget _target;

	internal CharacterFormat(CharTarget target)
	{
		_target = target;
	}

	static T? Mix<T>(T? a, T? b) where T : struct => Equals(a, b) ? a : null;

	static string? Mix(string? a, string? b) => a == b ? a : null;

	/// <summary>The format shared by every character read; a field that differs is null.</summary>
	CharAttr Aggregate()
	{
		var items = _target.Read();
		var agg = items[0];
		for (int i = 1; i < items.Count; i++)
		{
			var o = items[i];
			if (o == agg)
				continue;
			agg = new CharAttr
			{
				Weight = Mix(agg.Weight, o.Weight),
				Style = Mix(agg.Style, o.Style),
				Stretch = Mix(agg.Stretch, o.Stretch),
				Underline = Mix(agg.Underline, o.Underline),
				Strikethrough = Mix(agg.Strikethrough, o.Strikethrough),
				Subscript = Mix(agg.Subscript, o.Subscript),
				Superscript = Mix(agg.Superscript, o.Superscript),
				AllCaps = Mix(agg.AllCaps, o.AllCaps),
				SmallCaps = Mix(agg.SmallCaps, o.SmallCaps),
				Hidden = Mix(agg.Hidden, o.Hidden),
				Outline = Mix(agg.Outline, o.Outline),
				ProtectedText = Mix(agg.ProtectedText, o.ProtectedText),
				Size = Mix(agg.Size, o.Size),
				Position = Mix(agg.Position, o.Position),
				Spacing = Mix(agg.Spacing, o.Spacing),
				Kerning = Mix(agg.Kerning, o.Kerning),
				Name = Mix(agg.Name, o.Name),
				LanguageTag = Mix(agg.LanguageTag, o.LanguageTag),
				Foreground = Mix(agg.Foreground, o.Foreground),
				Background = Mix(agg.Background, o.Background),
				Script = Mix(agg.Script, o.Script),
			};
		}
		return agg;
	}

	/// <summary>The formats of a format object of any implementation, read through its properties.</summary>
	static CharAttr Describe(ITextCharacterFormat f)
	{
		static bool? Flag(FormatEffect e) => e == FormatEffect.On ? true : e == FormatEffect.Off ? false : (bool?)null;
		static float? Num(float v) => TextFormatUndefined.IsUndefined(v) ? (float?)null : v;
		static global::Windows.UI.Color? Col(global::Windows.UI.Color c) =>
			TextFormatUndefined.IsUndefined(c) ? (global::Windows.UI.Color?)null : c;
		return new CharAttr
		{
			Weight = f.Weight == TextFormatUndefined.Int32 ? (int?)null : f.Weight,
			Style = f.FontStyle == TextFormatUndefined.FontStyle ? (global::Windows.UI.Text.FontStyle?)null : f.FontStyle,
			Stretch = f.FontStretch == FontStretch.Undefined ? (FontStretch?)null : f.FontStretch,
			Underline = f.Underline == UnderlineType.Undefined ? (UnderlineType?)null : f.Underline,
			Strikethrough = Flag(f.Strikethrough),
			Subscript = Flag(f.Subscript),
			Superscript = Flag(f.Superscript),
			AllCaps = Flag(f.AllCaps),
			SmallCaps = Flag(f.SmallCaps),
			Hidden = Flag(f.Hidden),
			Outline = Flag(f.Outline),
			ProtectedText = Flag(f.ProtectedText),
			Size = Num(f.Size),
			Position = Num(f.Position),
			Spacing = Num(f.Spacing),
			Kerning = Num(f.Kerning),
			Name = string.IsNullOrEmpty(f.Name) ? null : f.Name,
			LanguageTag = string.IsNullOrEmpty(f.LanguageTag) ? null : f.LanguageTag,
			Foreground = Col(f.ForegroundColor),
			Background = Col(f.BackgroundColor),
			Script = f.TextScript == TextScript.Undefined ? (TextScript?)null : f.TextScript,
		};
	}

	static FormatEffect Effect(bool? value) =>
		value is bool b ? (b ? FormatEffect.On : FormatEffect.Off) : FormatEffect.Undefined;

	/// <summary>The effect every character agrees on, from a flag derived from the character's format.</summary>
	FormatEffect Uniform(Func<CharAttr, bool?> flag)
	{
		var items = _target.Read();
		bool? first = flag(items[0]);
		foreach (var item in items)
			if (flag(item) != first)
				return FormatEffect.Undefined;
		return Effect(first);
	}

	void SetEffect(FormatEffect value, Func<CharAttr, bool?> flag, Func<CharAttr, bool, CharAttr> apply)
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

	public FormatEffect AllCaps
	{
		get => Uniform(a => a.AllCaps);
		set => SetEffect(value, a => a.AllCaps, (a, on) => a with { AllCaps = on });
	}

	public global::Windows.UI.Color BackgroundColor
	{
		get => Aggregate().Background ?? TextFormatUndefined.Color;
		set
		{
			if (!TextFormatUndefined.IsUndefined(value))
				_target.Edit(a => a with { Background = value });
		}
	}

	public FormatEffect Bold
	{
		get => Uniform(a => a.Weight is int w ? w >= 700 : (bool?)null);
		set => SetEffect(value, a => a.Weight is int w ? w >= 700 : (bool?)null, (a, on) => a with { Weight = on ? 700 : 400 });
	}

	public FontStretch FontStretch
	{
		get => Aggregate().Stretch ?? FontStretch.Undefined;
		set
		{
			if (value != FontStretch.Undefined && Enum.IsDefined(typeof(FontStretch), value))
				_target.Edit(a => a with { Stretch = value });
		}
	}

	public global::Windows.UI.Text.FontStyle FontStyle
	{
		get => Aggregate().Style ?? TextFormatUndefined.FontStyle;
		set
		{
			if (Enum.IsDefined(typeof(global::Windows.UI.Text.FontStyle), value))
				_target.Edit(a => a with { Style = value });
		}
	}

	public global::Windows.UI.Color ForegroundColor
	{
		get => Aggregate().Foreground ?? TextFormatUndefined.Color;
		set
		{
			if (!TextFormatUndefined.IsUndefined(value))
				_target.Edit(a => a with { Foreground = value });
		}
	}

	public FormatEffect Hidden
	{
		get => Uniform(a => a.Hidden);
		set => SetEffect(value, a => a.Hidden, (a, on) => a with { Hidden = on });
	}

	public FormatEffect Italic
	{
		get => Uniform(a => a.Style is global::Windows.UI.Text.FontStyle s ? s != global::Windows.UI.Text.FontStyle.Normal : (bool?)null);
		set => SetEffect(
			value,
			a => a.Style is global::Windows.UI.Text.FontStyle s ? s != global::Windows.UI.Text.FontStyle.Normal : (bool?)null,
			(a, on) => a with { Style = on ? global::Windows.UI.Text.FontStyle.Italic : global::Windows.UI.Text.FontStyle.Normal });
	}

	public float Kerning
	{
		get => Aggregate().Kerning ?? TextFormatUndefined.Single;
		set
		{
			if (!TextFormatUndefined.IsUndefined(value))
				_target.Edit(a => a with { Kerning = value });
		}
	}

	public string LanguageTag
	{
		get => Aggregate().LanguageTag ?? string.Empty;
		set
		{
			if (!string.IsNullOrEmpty(value))
				_target.Edit(a => a with { LanguageTag = value });
		}
	}

	/// <summary>Always NotALink: the box has no links.</summary>
	public LinkType LinkType => LinkType.NotALink;

	public string Name
	{
		get => Aggregate().Name ?? string.Empty;
		set
		{
			if (!string.IsNullOrEmpty(value))
				_target.Edit(a => a with { Name = value });
		}
	}

	public FormatEffect Outline
	{
		get => Uniform(a => a.Outline);
		set => SetEffect(value, a => a.Outline, (a, on) => a with { Outline = on });
	}

	/// <summary>The offset of the text above (positive) or below its baseline, in points.</summary>
	public float Position
	{
		get => Aggregate().Position ?? TextFormatUndefined.Single;
		set
		{
			if (!TextFormatUndefined.IsUndefined(value))
				_target.Edit(a => a with { Position = value });
		}
	}

	public FormatEffect ProtectedText
	{
		get => Uniform(a => a.ProtectedText);
		set => SetEffect(value, a => a.ProtectedText, (a, on) => a with { ProtectedText = on });
	}

	/// <summary>The size in points, drawn as device-independent pixels (as the control's FontSize); zero and below are ignored.</summary>
	public float Size
	{
		get => Aggregate().Size ?? TextFormatUndefined.Single;
		set
		{
			if (value > 0f)
				_target.Edit(a => a with { Size = value });
		}
	}

	public FormatEffect SmallCaps
	{
		get => Uniform(a => a.SmallCaps);
		set => SetEffect(value, a => a.SmallCaps, (a, on) => a with { SmallCaps = on });
	}

	/// <summary>The extra space after each character, in points.</summary>
	public float Spacing
	{
		get => Aggregate().Spacing ?? TextFormatUndefined.Single;
		set
		{
			if (!TextFormatUndefined.IsUndefined(value))
				_target.Edit(a => a with { Spacing = value });
		}
	}

	public FormatEffect Strikethrough
	{
		get => Uniform(a => a.Strikethrough);
		set => SetEffect(value, a => a.Strikethrough, (a, on) => a with { Strikethrough = on });
	}

	public FormatEffect Subscript
	{
		get => Uniform(a => a.Subscript);
		set => SetEffect(
			value, a => a.Subscript, (a, on) => on ? a with { Subscript = true, Superscript = false } : a with { Subscript = false });
	}

	public FormatEffect Superscript
	{
		get => Uniform(a => a.Superscript);
		set => SetEffect(
			value, a => a.Superscript, (a, on) => on ? a with { Superscript = true, Subscript = false } : a with { Superscript = false });
	}

	public TextScript TextScript
	{
		get => Aggregate().Script ?? TextScript.Undefined;
		set
		{
			if (value != TextScript.Undefined && Enum.IsDefined(typeof(TextScript), value))
				_target.Edit(a => a with { Script = value });
		}
	}

	public UnderlineType Underline
	{
		get => Aggregate().Underline ?? UnderlineType.Undefined;
		set
		{
			if (value != UnderlineType.Undefined && Enum.IsDefined(typeof(UnderlineType), value))
				_target.Edit(a => a with { Underline = value });
		}
	}

	public int Weight
	{
		get => Aggregate().Weight ?? TextFormatUndefined.Int32;
		set
		{
			if (value >= 1 && value <= 1000)
				_target.Edit(a => a with { Weight = value });
		}
	}

	/// <summary>A detached copy of what this format reads now; the properties that are mixed stay undefined in it.</summary>
	public ITextCharacterFormat GetClone() => new CharacterFormat(new CloneCharTarget(Aggregate()));

	public bool IsEqual(ITextCharacterFormat format)
	{
		if (format == null)
			throw new ArgumentNullException(nameof(format));
		var mine = Aggregate();
		return (mine with
		{
			Name = string.IsNullOrEmpty(mine.Name) ? null : mine.Name,
			LanguageTag = string.IsNullOrEmpty(mine.LanguageTag) ? null : mine.LanguageTag,
		}) == Describe(format);
	}

	/// <summary>Copies the properties of <paramref name="value"/> that are defined onto this format.</summary>
	public void SetClone(ITextCharacterFormat value)
	{
		if (value == null)
			throw new ArgumentNullException(nameof(value));
		var source = Describe(value);
		_target.Edit(a => source.Over(a));
	}
}
