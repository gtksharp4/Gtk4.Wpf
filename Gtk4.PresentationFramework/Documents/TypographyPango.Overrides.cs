using System.Text;

namespace System.Windows.Documents;

internal static partial class TypographyPango
{
	/// <summary>
	/// Explicit "off" tokens for the properties an element sets locally to their default. Pango accumulates nested
	/// <c>font_features</c> spans, so without them an inner Capitals=Normal would not cancel an outer SmallCaps.
	/// </summary>
	internal static string BuildOverrideFeatures(DependencyObject e)
	{
		var sb = new StringBuilder();
		if (IsLocalDefault(e, Typography.CapitalsProperty))
			Append(sb, "smcp=0,c2sc=0,pcap=0,c2pc=0,unic=0,titl=0");
		if (IsLocalDefault(e, Typography.NumeralStyleProperty)) Append(sb, "lnum=0,onum=0");
		if (IsLocalDefault(e, Typography.FractionProperty)) Append(sb, "frac=0,afrc=0");
		if (IsLocalDefault(e, Typography.StandardLigaturesProperty)) Append(sb, "liga=1");
		if (IsLocalDefault(e, Typography.KerningProperty)) Append(sb, "kern=1");
		if (IsLocalDefault(e, Typography.VariantsProperty)) Append(sb, "sups=0,subs=0,ordn=0,sinf=0,ruby=0");
		if (IsLocalDefault(e, Typography.ContextualLigaturesProperty)) Append(sb, "clig=1");
		if (IsLocalDefault(e, Typography.ContextualAlternatesProperty)) Append(sb, "calt=1");
		if (IsLocalDefault(e, Typography.DiscretionaryLigaturesProperty)) Append(sb, "dlig=0");
		if (IsLocalDefault(e, Typography.HistoricalLigaturesProperty)) Append(sb, "hlig=0");
		return sb.ToString();
	}

	static bool IsLocalDefault(DependencyObject e, DependencyProperty dp) =>
		e.HasNonInheritedValue(dp) && Equals(e.GetValue(dp), dp.DefaultMetadata.DefaultValue);
}
