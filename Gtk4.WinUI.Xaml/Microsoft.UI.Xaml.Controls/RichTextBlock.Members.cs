using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// OverflowContentTarget, SelectedText and SelectionChanged of the RichTextBlock. The layer cannot select text inside
/// the text block, so SelectedText is always empty and SelectionChanged is never raised. The target of the overflow
/// chain is stored and gets no text: the block shows all of its content.
/// </summary>
public sealed partial class RichTextBlock
{
	public static DependencyProperty HasOverflowContentProperty { get; } = DependencyProperty.Register(
		nameof(HasOverflowContent), typeof(bool), typeof(RichTextBlock), new PropertyMetadata(false));

	public static DependencyProperty OverflowContentTargetProperty { get; } = DependencyProperty.Register(
		nameof(OverflowContentTarget), typeof(RichTextBlockOverflow), typeof(RichTextBlock), new PropertyMetadata(null!));

	public static DependencyProperty SelectedTextProperty { get; } = DependencyProperty.Register(
		nameof(SelectedText), typeof(string), typeof(RichTextBlock), new PropertyMetadata(string.Empty));

	/// <summary>Whether text overflows into the target: false, as the layer never flows text out of the block.</summary>
	public bool HasOverflowContent => (bool)GetValue(HasOverflowContentProperty);

	public RichTextBlockOverflow OverflowContentTarget
	{
		get => (RichTextBlockOverflow)GetValue(OverflowContentTargetProperty);
		set => SetValue(OverflowContentTargetProperty, value);
	}

	public string SelectedText => (string)GetValue(SelectedTextProperty);

	public event RoutedEventHandler SelectionChanged
	{
		add { }
		remove { }
	}

	void ApplyMemberToPeer(DependencyProperty dp, object? value)
	{
		if (dp == OverflowContentTargetProperty)
			RichTextBlockOverflow.Link((RichTextBlockOverflow?)value, this);
	}
}

/// <summary>
/// The overflow target of a RichTextBlock. It never receives text (HasOverflowContent and IsTextTrimmed stay false), so
/// it occupies only its own Padding.
/// </summary>
public sealed class RichTextBlockOverflow : FrameworkElement
{
	public RichTextBlockOverflow()
	{
	}

	public static DependencyProperty HasOverflowContentProperty { get; } = DependencyProperty.Register(
		nameof(HasOverflowContent), typeof(bool), typeof(RichTextBlockOverflow), new PropertyMetadata(false));

	public static DependencyProperty IsTextTrimmedProperty { get; } = DependencyProperty.Register(
		nameof(IsTextTrimmed), typeof(bool), typeof(RichTextBlockOverflow), new PropertyMetadata(false));

	public static DependencyProperty MaxLinesProperty { get; } = DependencyProperty.Register(
		nameof(MaxLines), typeof(int), typeof(RichTextBlockOverflow), new PropertyMetadata(0));

	public static DependencyProperty OverflowContentTargetProperty { get; } = DependencyProperty.Register(
		nameof(OverflowContentTarget), typeof(RichTextBlockOverflow), typeof(RichTextBlockOverflow),
		new PropertyMetadata(null!));

	public static DependencyProperty PaddingProperty { get; } = DependencyProperty.Register(
		nameof(Padding), typeof(Thickness), typeof(RichTextBlockOverflow), new PropertyMetadata(default(Thickness)));

	/// <summary>The block whose OverflowContentTarget chain this element ends.</summary>
	public RichTextBlock ContentSource { get; internal set; } = null!;

	public bool HasOverflowContent => (bool)GetValue(HasOverflowContentProperty);

	public bool IsTextTrimmed => (bool)GetValue(IsTextTrimmedProperty);

	public int MaxLines
	{
		get => (int)GetValue(MaxLinesProperty);
		set => SetValue(MaxLinesProperty, value);
	}

	public RichTextBlockOverflow OverflowContentTarget
	{
		get => (RichTextBlockOverflow)GetValue(OverflowContentTargetProperty);
		set => SetValue(OverflowContentTargetProperty, value);
	}

	public Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty);
		set => SetValue(PaddingProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Border();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == PaddingProperty)
			((WpfC.Border)Peer).Padding = ((Thickness)value!).ToWpf();
		else if (dp == OverflowContentTargetProperty)
			Link((RichTextBlockOverflow?)value, ContentSource);
	}

	internal static void Link(RichTextBlockOverflow? target, RichTextBlock? source)
	{
		if (target != null)
			target.ContentSource = source!;
	}
}
