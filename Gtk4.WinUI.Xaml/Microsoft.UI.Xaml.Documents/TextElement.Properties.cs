using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml.Documents;

public partial class TextElement
{
	public static DependencyProperty FontFamilyProperty { get; } = DependencyProperty.Register(
		nameof(FontFamily), typeof(FontFamily), typeof(TextElement), new PropertyMetadata(null!));

	public static DependencyProperty FontSizeProperty { get; } = DependencyProperty.Register(
		nameof(FontSize), typeof(double), typeof(TextElement), new PropertyMetadata(14.0));

	public static DependencyProperty FontStyleProperty { get; } = DependencyProperty.Register(
		nameof(FontStyle), typeof(FontStyle), typeof(TextElement), new PropertyMetadata(FontStyle.Normal));

	public static DependencyProperty FontWeightProperty { get; } = DependencyProperty.Register(
		nameof(FontWeight), typeof(FontWeight), typeof(TextElement), new PropertyMetadata(new FontWeight(400)));

	public static DependencyProperty ForegroundProperty { get; } = DependencyProperty.Register(
		nameof(Foreground), typeof(Brush), typeof(TextElement), new PropertyMetadata(null!));

	public static DependencyProperty TextDecorationsProperty { get; } = DependencyProperty.Register(
		nameof(TextDecorations), typeof(TextDecorations), typeof(TextElement), new PropertyMetadata(TextDecorations.None));

	public FontFamily FontFamily
	{
		get => (FontFamily)GetValue(FontFamilyProperty);
		set => SetValue(FontFamilyProperty, value);
	}

	public double FontSize
	{
		get => (double)GetValue(FontSizeProperty);
		set => SetValue(FontSizeProperty, value);
	}

	public FontStyle FontStyle
	{
		get => (FontStyle)GetValue(FontStyleProperty);
		set => SetValue(FontStyleProperty, value);
	}

	public FontWeight FontWeight
	{
		get => (FontWeight)GetValue(FontWeightProperty);
		set => SetValue(FontWeightProperty, value);
	}

	public Brush Foreground
	{
		get => (Brush)GetValue(ForegroundProperty);
		set => SetValue(ForegroundProperty, value);
	}

	public TextDecorations TextDecorations
	{
		get => (TextDecorations)GetValue(TextDecorationsProperty);
		set => SetValue(TextDecorationsProperty, value);
	}

	/// <summary>Puts the locally set text properties on <paramref name="peer"/>; the rest is inherited.</summary>
	internal void ApplyTextProperties(WpfD.TextElement peer)
	{
		if (HasLocalValue(FontFamilyProperty) && FontFamily != null) peer.FontFamily = FontFamily.ToWpf();
		if (HasLocalValue(FontSizeProperty)) peer.FontSize = FontSize;
		if (HasLocalValue(FontStyleProperty)) peer.FontStyle = FontStyle.ToWpf();
		if (HasLocalValue(FontWeightProperty)) peer.FontWeight = FontWeight.ToWpf();
		if (HasLocalValue(ForegroundProperty) && Foreground != null) peer.Foreground = Foreground.ToWpf();
		if (peer is WpfD.Inline inline && HasLocalValue(TextDecorationsProperty))
			inline.TextDecorations = TextDecorations.ToWpf();
		TypographyBridge.Apply(this, peer);
		ApplyMembersTo(peer);
	}
}
