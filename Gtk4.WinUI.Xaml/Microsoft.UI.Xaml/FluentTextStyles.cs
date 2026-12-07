using System;
using System.Collections.Generic;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The keyed TextBlock styles of the Windows App SDK 2.7.0 generic.xaml (BaseTextBlockStyle, TitleTextBlockStyle, ...):
/// the sizes and weights of the type ramp. They sit in <see cref="XamlControlsResources"/> like the real ones. Setters
/// the layer has no property for (TextLineBounds, OpticalMarginAlignment, LineStackingStrategy) are left out.
/// </summary>
static class FluentTextStyles
{
	[ThreadStatic]
	static Dictionary<string, Style>? _styles;

	/// <summary>The style named <paramref name="key"/>, built once per thread (a dependency object belongs to its thread).</summary>
	public static bool TryGet(string key, out Style style)
	{
		if (_styles == null)
		{
			var styles = new Dictionary<string, Style>(StringComparer.Ordinal);
			Fill(styles);
			_styles = styles;
		}
		return _styles.TryGetValue(key, out style!);
	}

	public static void Populate(ResourceDictionary target)
	{
		foreach (var key in Keys)
			if (TryGet(key, out var style))
				target[key] = style;
	}

	static readonly string[] Keys =
	{
		"BaseTextBlockStyle", "HeaderTextBlockStyle", "SubheaderTextBlockStyle", "TitleTextBlockStyle",
		"SubtitleTextBlockStyle", "BodyTextBlockStyle", "CaptionTextBlockStyle", "BodyStrongTextBlockStyle",
		"BodyLargeTextBlockStyle", "BodyLargeStrongTextBlockStyle", "TitleLargeTextBlockStyle", "DisplayTextBlockStyle",
		"BaseRichTextBlockStyle", "BodyRichTextBlockStyle",
	};

	static void Fill(Dictionary<string, Style> target)
	{
		var baseStyle = Make(null, 14, FontWeights.SemiBold);
		target["BaseTextBlockStyle"] = baseStyle;
		target["HeaderTextBlockStyle"] = Make(baseStyle, 46, FontWeights.Light);
		target["SubheaderTextBlockStyle"] = Make(baseStyle, 34, FontWeights.Light);
		target["TitleTextBlockStyle"] = Make(baseStyle, 28, null);
		target["SubtitleTextBlockStyle"] = Make(baseStyle, 20, null);
		target["BodyTextBlockStyle"] = Make(baseStyle, null, FontWeights.Normal);
		target["CaptionTextBlockStyle"] = Make(baseStyle, 12, FontWeights.Normal);
		target["BodyStrongTextBlockStyle"] = Make(baseStyle, 14, null);
		target["BodyLargeTextBlockStyle"] = Make(baseStyle, 18, FontWeights.Normal);
		target["BodyLargeStrongTextBlockStyle"] = Make(baseStyle, 18, null);
		target["TitleLargeTextBlockStyle"] = Make(baseStyle, 40, null);
		target["DisplayTextBlockStyle"] = Make(baseStyle, 68, null);
		// The RichTextBlock counterparts of the UWP generic.xaml: the base and the body style (normal weight).
		var baseRich = MakeRich(null, 15, FontWeights.SemiBold);
		target["BaseRichTextBlockStyle"] = baseRich;
		target["BodyRichTextBlockStyle"] = MakeRich(baseRich, 14, FontWeights.Normal);
	}

	static Style Make(Style? basedOn, double? size, global::Windows.UI.Text.FontWeight? weight)
	{
		var style = new Style(typeof(TextBlock));
		if (basedOn != null)
			style.BasedOn = basedOn;
		else
		{
			style.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
			style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis));
		}
		if (size != null)
			style.Setters.Add(new Setter(TextBlock.FontSizeProperty, size.Value));
		if (weight != null)
			style.Setters.Add(new Setter(TextBlock.FontWeightProperty, weight.Value));
		return style;
	}

	static Style MakeRich(Style? basedOn, double size, global::Windows.UI.Text.FontWeight weight)
	{
		var style = new Style(typeof(RichTextBlock));
		if (basedOn != null)
			style.BasedOn = basedOn;
		else
		{
			style.Setters.Add(new Setter(RichTextBlock.TextWrappingProperty, TextWrapping.Wrap));
			style.Setters.Add(new Setter(RichTextBlock.TextTrimmingProperty, TextTrimming.None));
		}
		style.Setters.Add(new Setter(RichTextBlock.FontSizeProperty, size));
		style.Setters.Add(new Setter(RichTextBlock.FontWeightProperty, weight));
		return style;
	}
}
