using System;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfD = System.Windows.Documents;
using WpfM = System.Windows.Media;

namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// A run of glyphs drawn from <see cref="UnicodeString"/> at (<see cref="OriginX"/>, <see cref="OriginY"/>) on the
/// baseline, in <see cref="Fill"/>, by the WPF layer's <c>Glyphs</c> engine (Pango). Gaps: <see cref="Indices"/> (glyph
/// advances and offsets), <see cref="IsColorFontEnabled"/> and <see cref="ColorFontPaletteIndex"/> are stored and not
/// applied, and the font named by <see cref="FontUri"/> is not loaded: the font family is read from the file name
/// when the engine can, otherwise the default sans family is drawn.
/// </summary>
public sealed class Glyphs : FrameworkElement
{
	public Glyphs()
	{
	}

	public static DependencyProperty ColorFontPaletteIndexProperty { get; } = DependencyProperty.Register(
		nameof(ColorFontPaletteIndex), typeof(int), typeof(Glyphs), new PropertyMetadata(0));

	public static DependencyProperty FillProperty { get; } = DependencyProperty.Register(
		nameof(Fill), typeof(Brush), typeof(Glyphs), new PropertyMetadata(null!));

	public static DependencyProperty FontRenderingEmSizeProperty { get; } = DependencyProperty.Register(
		nameof(FontRenderingEmSize), typeof(double), typeof(Glyphs), new PropertyMetadata(1.0));

	public static DependencyProperty FontUriProperty { get; } = DependencyProperty.Register(
		nameof(FontUri), typeof(Uri), typeof(Glyphs), new PropertyMetadata(null!));

	public static DependencyProperty IndicesProperty { get; } = DependencyProperty.Register(
		nameof(Indices), typeof(string), typeof(Glyphs), new PropertyMetadata(string.Empty));

	public static DependencyProperty IsColorFontEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsColorFontEnabled), typeof(bool), typeof(Glyphs), new PropertyMetadata(true));

	public static DependencyProperty OriginXProperty { get; } = DependencyProperty.Register(
		nameof(OriginX), typeof(double), typeof(Glyphs), new PropertyMetadata(0.0));

	public static DependencyProperty OriginYProperty { get; } = DependencyProperty.Register(
		nameof(OriginY), typeof(double), typeof(Glyphs), new PropertyMetadata(0.0));

	public static DependencyProperty StyleSimulationsProperty { get; } = DependencyProperty.Register(
		nameof(StyleSimulations), typeof(StyleSimulations), typeof(Glyphs),
		new PropertyMetadata(StyleSimulations.None));

	public static DependencyProperty UnicodeStringProperty { get; } = DependencyProperty.Register(
		nameof(UnicodeString), typeof(string), typeof(Glyphs), new PropertyMetadata(string.Empty));

	public int ColorFontPaletteIndex
	{
		get => (int)GetValue(ColorFontPaletteIndexProperty);
		set => SetValue(ColorFontPaletteIndexProperty, value);
	}

	public Brush Fill
	{
		get => (Brush)GetValue(FillProperty);
		set => SetValue(FillProperty, value);
	}

	public double FontRenderingEmSize
	{
		get => (double)GetValue(FontRenderingEmSizeProperty);
		set => SetValue(FontRenderingEmSizeProperty, value);
	}

	public Uri FontUri
	{
		get => (Uri)GetValue(FontUriProperty);
		set => SetValue(FontUriProperty, value);
	}

	public string Indices
	{
		get => (string)GetValue(IndicesProperty);
		set => SetValue(IndicesProperty, value);
	}

	public bool IsColorFontEnabled
	{
		get => (bool)GetValue(IsColorFontEnabledProperty);
		set => SetValue(IsColorFontEnabledProperty, value);
	}

	public double OriginX
	{
		get => (double)GetValue(OriginXProperty);
		set => SetValue(OriginXProperty, value);
	}

	public double OriginY
	{
		get => (double)GetValue(OriginYProperty);
		set => SetValue(OriginYProperty, value);
	}

	public StyleSimulations StyleSimulations
	{
		get => (StyleSimulations)GetValue(StyleSimulationsProperty);
		set => SetValue(StyleSimulationsProperty, value);
	}

	public string UnicodeString
	{
		get => (string)GetValue(UnicodeStringProperty);
		set => SetValue(UnicodeStringProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfD.Glyphs();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (WpfD.Glyphs)Peer;
		if (dp == UnicodeStringProperty) peer.UnicodeString = (string?)value ?? string.Empty;
		else if (dp == IndicesProperty) peer.Indices = (string?)value ?? string.Empty;
		else if (dp == FontUriProperty) peer.FontUri = (Uri?)value;
		else if (dp == FontRenderingEmSizeProperty) peer.FontRenderingEmSize = (double)value!;
		else if (dp == OriginXProperty) peer.OriginX = (double)value!;
		else if (dp == OriginYProperty) peer.OriginY = (double)value!;
		else if (dp == FillProperty) peer.Fill = ((Brush?)value)?.ToWpf();
		else if (dp == StyleSimulationsProperty) peer.StyleSimulations = ToWpf((StyleSimulations)value!);
	}

	// The members have the same names with other numeric values (bold is 1 here and 2 in WPF).
	static WpfM.StyleSimulations ToWpf(StyleSimulations value) => value switch
	{
		StyleSimulations.BoldSimulation => WpfM.StyleSimulations.BoldSimulation,
		StyleSimulations.ItalicSimulation => WpfM.StyleSimulations.ItalicSimulation,
		StyleSimulations.BoldItalicSimulation => WpfM.StyleSimulations.BoldItalicSimulation,
		_ => WpfM.StyleSimulations.None,
	};
}
