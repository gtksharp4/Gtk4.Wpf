namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// The OpenType typography attached properties. On a <c>TextBlock</c>, a <c>RichTextBlock</c> or a text element
/// (<c>Run</c>, <c>Span</c>, <c>Paragraph</c>) each locally set value is handed to the WPF peer, which turns the
/// values into Pango <c>font_features</c> (OpenType tags such as <c>smcp</c>, <c>onum</c>, <c>frac</c>, <c>ss01</c>)
/// of the text. A font without the feature draws the text unchanged, as in WinUI. The values are not inherited: a
/// property set on a text block does not reach the content of a <c>ContentPresenter</c> or another element.
/// </summary>
public sealed class Typography
{
	internal Typography()
	{
	}

	public static DependencyProperty AnnotationAlternatesProperty { get; } = DependencyProperty.RegisterAttached(
		"AnnotationAlternates", typeof(int), typeof(Typography), new PropertyMetadata(0));

	public static int GetAnnotationAlternates(DependencyObject element) =>
		(int)element.GetValue(AnnotationAlternatesProperty);

	public static void SetAnnotationAlternates(DependencyObject element, int value) =>
		element.SetValue(AnnotationAlternatesProperty, value);

	public static DependencyProperty StandardSwashesProperty { get; } = DependencyProperty.RegisterAttached(
		"StandardSwashes", typeof(int), typeof(Typography), new PropertyMetadata(0));

	public static int GetStandardSwashes(DependencyObject element) =>
		(int)element.GetValue(StandardSwashesProperty);

	public static void SetStandardSwashes(DependencyObject element, int value) =>
		element.SetValue(StandardSwashesProperty, value);

	public static DependencyProperty ContextualSwashesProperty { get; } = DependencyProperty.RegisterAttached(
		"ContextualSwashes", typeof(int), typeof(Typography), new PropertyMetadata(0));

	public static int GetContextualSwashes(DependencyObject element) =>
		(int)element.GetValue(ContextualSwashesProperty);

	public static void SetContextualSwashes(DependencyObject element, int value) =>
		element.SetValue(ContextualSwashesProperty, value);

	public static DependencyProperty StylisticAlternatesProperty { get; } = DependencyProperty.RegisterAttached(
		"StylisticAlternates", typeof(int), typeof(Typography), new PropertyMetadata(0));

	public static int GetStylisticAlternates(DependencyObject element) =>
		(int)element.GetValue(StylisticAlternatesProperty);

	public static void SetStylisticAlternates(DependencyObject element, int value) =>
		element.SetValue(StylisticAlternatesProperty, value);

	public static DependencyProperty CapitalsProperty { get; } = DependencyProperty.RegisterAttached(
		"Capitals", typeof(FontCapitals), typeof(Typography),
		new PropertyMetadata(FontCapitals.Normal));

	public static FontCapitals GetCapitals(DependencyObject element) =>
		(FontCapitals)element.GetValue(CapitalsProperty);

	public static void SetCapitals(DependencyObject element, FontCapitals value) =>
		element.SetValue(CapitalsProperty, value);

	public static DependencyProperty EastAsianLanguageProperty { get; } = DependencyProperty.RegisterAttached(
		"EastAsianLanguage", typeof(FontEastAsianLanguage), typeof(Typography),
		new PropertyMetadata(FontEastAsianLanguage.Normal));

	public static FontEastAsianLanguage GetEastAsianLanguage(DependencyObject element) =>
		(FontEastAsianLanguage)element.GetValue(EastAsianLanguageProperty);

	public static void SetEastAsianLanguage(DependencyObject element, FontEastAsianLanguage value) =>
		element.SetValue(EastAsianLanguageProperty, value);

	public static DependencyProperty EastAsianWidthsProperty { get; } = DependencyProperty.RegisterAttached(
		"EastAsianWidths", typeof(FontEastAsianWidths), typeof(Typography),
		new PropertyMetadata(FontEastAsianWidths.Normal));

	public static FontEastAsianWidths GetEastAsianWidths(DependencyObject element) =>
		(FontEastAsianWidths)element.GetValue(EastAsianWidthsProperty);

	public static void SetEastAsianWidths(DependencyObject element, FontEastAsianWidths value) =>
		element.SetValue(EastAsianWidthsProperty, value);

	public static DependencyProperty FractionProperty { get; } = DependencyProperty.RegisterAttached(
		"Fraction", typeof(FontFraction), typeof(Typography),
		new PropertyMetadata(FontFraction.Normal));

	public static FontFraction GetFraction(DependencyObject element) =>
		(FontFraction)element.GetValue(FractionProperty);

	public static void SetFraction(DependencyObject element, FontFraction value) =>
		element.SetValue(FractionProperty, value);

	public static DependencyProperty NumeralAlignmentProperty { get; } = DependencyProperty.RegisterAttached(
		"NumeralAlignment", typeof(FontNumeralAlignment), typeof(Typography),
		new PropertyMetadata(FontNumeralAlignment.Normal));

	public static FontNumeralAlignment GetNumeralAlignment(DependencyObject element) =>
		(FontNumeralAlignment)element.GetValue(NumeralAlignmentProperty);

	public static void SetNumeralAlignment(DependencyObject element, FontNumeralAlignment value) =>
		element.SetValue(NumeralAlignmentProperty, value);

	public static DependencyProperty NumeralStyleProperty { get; } = DependencyProperty.RegisterAttached(
		"NumeralStyle", typeof(FontNumeralStyle), typeof(Typography),
		new PropertyMetadata(FontNumeralStyle.Normal));

	public static FontNumeralStyle GetNumeralStyle(DependencyObject element) =>
		(FontNumeralStyle)element.GetValue(NumeralStyleProperty);

	public static void SetNumeralStyle(DependencyObject element, FontNumeralStyle value) =>
		element.SetValue(NumeralStyleProperty, value);

	public static DependencyProperty VariantsProperty { get; } = DependencyProperty.RegisterAttached(
		"Variants", typeof(FontVariants), typeof(Typography),
		new PropertyMetadata(FontVariants.Normal));

	public static FontVariants GetVariants(DependencyObject element) =>
		(FontVariants)element.GetValue(VariantsProperty);

	public static void SetVariants(DependencyObject element, FontVariants value) =>
		element.SetValue(VariantsProperty, value);

	public static DependencyProperty StandardLigaturesProperty { get; } = DependencyProperty.RegisterAttached(
		"StandardLigatures", typeof(bool), typeof(Typography), new PropertyMetadata(true));

	public static bool GetStandardLigatures(DependencyObject element) =>
		(bool)element.GetValue(StandardLigaturesProperty);

	public static void SetStandardLigatures(DependencyObject element, bool value) =>
		element.SetValue(StandardLigaturesProperty, value);

	public static DependencyProperty ContextualLigaturesProperty { get; } = DependencyProperty.RegisterAttached(
		"ContextualLigatures", typeof(bool), typeof(Typography), new PropertyMetadata(true));

	public static bool GetContextualLigatures(DependencyObject element) =>
		(bool)element.GetValue(ContextualLigaturesProperty);

	public static void SetContextualLigatures(DependencyObject element, bool value) =>
		element.SetValue(ContextualLigaturesProperty, value);

	public static DependencyProperty ContextualAlternatesProperty { get; } = DependencyProperty.RegisterAttached(
		"ContextualAlternates", typeof(bool), typeof(Typography), new PropertyMetadata(true));

	public static bool GetContextualAlternates(DependencyObject element) =>
		(bool)element.GetValue(ContextualAlternatesProperty);

	public static void SetContextualAlternates(DependencyObject element, bool value) =>
		element.SetValue(ContextualAlternatesProperty, value);

	public static DependencyProperty KerningProperty { get; } = DependencyProperty.RegisterAttached(
		"Kerning", typeof(bool), typeof(Typography), new PropertyMetadata(true));

	public static bool GetKerning(DependencyObject element) =>
		(bool)element.GetValue(KerningProperty);

	public static void SetKerning(DependencyObject element, bool value) =>
		element.SetValue(KerningProperty, value);

	public static DependencyProperty CapitalSpacingProperty { get; } = DependencyProperty.RegisterAttached(
		"CapitalSpacing", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetCapitalSpacing(DependencyObject element) =>
		(bool)element.GetValue(CapitalSpacingProperty);

	public static void SetCapitalSpacing(DependencyObject element, bool value) =>
		element.SetValue(CapitalSpacingProperty, value);

	public static DependencyProperty CaseSensitiveFormsProperty { get; } = DependencyProperty.RegisterAttached(
		"CaseSensitiveForms", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetCaseSensitiveForms(DependencyObject element) =>
		(bool)element.GetValue(CaseSensitiveFormsProperty);

	public static void SetCaseSensitiveForms(DependencyObject element, bool value) =>
		element.SetValue(CaseSensitiveFormsProperty, value);

	public static DependencyProperty DiscretionaryLigaturesProperty { get; } = DependencyProperty.RegisterAttached(
		"DiscretionaryLigatures", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetDiscretionaryLigatures(DependencyObject element) =>
		(bool)element.GetValue(DiscretionaryLigaturesProperty);

	public static void SetDiscretionaryLigatures(DependencyObject element, bool value) =>
		element.SetValue(DiscretionaryLigaturesProperty, value);

	public static DependencyProperty EastAsianExpertFormsProperty { get; } = DependencyProperty.RegisterAttached(
		"EastAsianExpertForms", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetEastAsianExpertForms(DependencyObject element) =>
		(bool)element.GetValue(EastAsianExpertFormsProperty);

	public static void SetEastAsianExpertForms(DependencyObject element, bool value) =>
		element.SetValue(EastAsianExpertFormsProperty, value);

	public static DependencyProperty HistoricalFormsProperty { get; } = DependencyProperty.RegisterAttached(
		"HistoricalForms", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetHistoricalForms(DependencyObject element) =>
		(bool)element.GetValue(HistoricalFormsProperty);

	public static void SetHistoricalForms(DependencyObject element, bool value) =>
		element.SetValue(HistoricalFormsProperty, value);

	public static DependencyProperty HistoricalLigaturesProperty { get; } = DependencyProperty.RegisterAttached(
		"HistoricalLigatures", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetHistoricalLigatures(DependencyObject element) =>
		(bool)element.GetValue(HistoricalLigaturesProperty);

	public static void SetHistoricalLigatures(DependencyObject element, bool value) =>
		element.SetValue(HistoricalLigaturesProperty, value);

	public static DependencyProperty MathematicalGreekProperty { get; } = DependencyProperty.RegisterAttached(
		"MathematicalGreek", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetMathematicalGreek(DependencyObject element) =>
		(bool)element.GetValue(MathematicalGreekProperty);

	public static void SetMathematicalGreek(DependencyObject element, bool value) =>
		element.SetValue(MathematicalGreekProperty, value);

	public static DependencyProperty SlashedZeroProperty { get; } = DependencyProperty.RegisterAttached(
		"SlashedZero", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetSlashedZero(DependencyObject element) =>
		(bool)element.GetValue(SlashedZeroProperty);

	public static void SetSlashedZero(DependencyObject element, bool value) =>
		element.SetValue(SlashedZeroProperty, value);

	public static DependencyProperty StylisticSet1Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet1", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet1(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet1Property);

	public static void SetStylisticSet1(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet1Property, value);

	public static DependencyProperty StylisticSet2Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet2", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet2(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet2Property);

	public static void SetStylisticSet2(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet2Property, value);

	public static DependencyProperty StylisticSet3Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet3", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet3(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet3Property);

	public static void SetStylisticSet3(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet3Property, value);

	public static DependencyProperty StylisticSet4Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet4", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet4(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet4Property);

	public static void SetStylisticSet4(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet4Property, value);

	public static DependencyProperty StylisticSet5Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet5", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet5(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet5Property);

	public static void SetStylisticSet5(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet5Property, value);

	public static DependencyProperty StylisticSet6Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet6", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet6(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet6Property);

	public static void SetStylisticSet6(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet6Property, value);

	public static DependencyProperty StylisticSet7Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet7", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet7(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet7Property);

	public static void SetStylisticSet7(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet7Property, value);

	public static DependencyProperty StylisticSet8Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet8", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet8(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet8Property);

	public static void SetStylisticSet8(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet8Property, value);

	public static DependencyProperty StylisticSet9Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet9", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet9(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet9Property);

	public static void SetStylisticSet9(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet9Property, value);

	public static DependencyProperty StylisticSet10Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet10", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet10(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet10Property);

	public static void SetStylisticSet10(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet10Property, value);

	public static DependencyProperty StylisticSet11Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet11", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet11(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet11Property);

	public static void SetStylisticSet11(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet11Property, value);

	public static DependencyProperty StylisticSet12Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet12", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet12(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet12Property);

	public static void SetStylisticSet12(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet12Property, value);

	public static DependencyProperty StylisticSet13Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet13", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet13(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet13Property);

	public static void SetStylisticSet13(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet13Property, value);

	public static DependencyProperty StylisticSet14Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet14", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet14(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet14Property);

	public static void SetStylisticSet14(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet14Property, value);

	public static DependencyProperty StylisticSet15Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet15", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet15(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet15Property);

	public static void SetStylisticSet15(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet15Property, value);

	public static DependencyProperty StylisticSet16Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet16", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet16(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet16Property);

	public static void SetStylisticSet16(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet16Property, value);

	public static DependencyProperty StylisticSet17Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet17", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet17(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet17Property);

	public static void SetStylisticSet17(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet17Property, value);

	public static DependencyProperty StylisticSet18Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet18", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet18(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet18Property);

	public static void SetStylisticSet18(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet18Property, value);

	public static DependencyProperty StylisticSet19Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet19", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet19(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet19Property);

	public static void SetStylisticSet19(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet19Property, value);

	public static DependencyProperty StylisticSet20Property { get; } = DependencyProperty.RegisterAttached(
		"StylisticSet20", typeof(bool), typeof(Typography), new PropertyMetadata(false));

	public static bool GetStylisticSet20(DependencyObject element) =>
		(bool)element.GetValue(StylisticSet20Property);

	public static void SetStylisticSet20(DependencyObject element, bool value) =>
		element.SetValue(StylisticSet20Property, value);
}
