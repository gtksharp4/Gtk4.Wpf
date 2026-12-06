namespace Microsoft.UI.Xaml.Documents;

public sealed partial class Hyperlink
{
	/// <summary>
	/// Stored and not applied: a GTK label draws the underline of a link itself, so <see cref="UnderlineStyle.None"/>
	/// does not remove it.
	/// </summary>
	public static DependencyProperty UnderlineStyleProperty { get; } = DependencyProperty.Register(
		nameof(UnderlineStyle), typeof(UnderlineStyle), typeof(Hyperlink),
		new PropertyMetadata(UnderlineStyle.Single));

	public UnderlineStyle UnderlineStyle
	{
		get => (UnderlineStyle)GetValue(UnderlineStyleProperty);
		set => SetValue(UnderlineStyleProperty, value);
	}
}

public partial class Block
{
	/// <summary>Stored and not applied (see <c>TextBlock.LineStackingStrategy</c>).</summary>
	public static DependencyProperty LineStackingStrategyProperty { get; } = DependencyProperty.Register(
		nameof(LineStackingStrategy), typeof(LineStackingStrategy), typeof(Block),
		new PropertyMetadata(LineStackingStrategy.MaxHeight));

	public LineStackingStrategy LineStackingStrategy
	{
		get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
		set => SetValue(LineStackingStrategyProperty, value);
	}
}
