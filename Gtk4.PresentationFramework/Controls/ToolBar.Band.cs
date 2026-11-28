namespace System.Windows.Controls;

public partial class ToolBar
{
	/// <summary>Identifies <see cref="Band"/>.</summary>
	public static readonly DependencyProperty BandProperty = DependencyProperty.Register(
		nameof(Band), typeof(int), typeof(ToolBar), new PropertyMetadata(0));

	/// <summary>Identifies <see cref="BandIndex"/>.</summary>
	public static readonly DependencyProperty BandIndexProperty = DependencyProperty.Register(
		nameof(BandIndex), typeof(int), typeof(ToolBar), new PropertyMetadata(0));

	/// <summary>The band (row) of the <see cref="ToolBarTray"/> the toolbar is in.</summary>
	public int Band
	{
		get => (int)GetValue(BandProperty)!;
		set => SetValue(BandProperty, value);
	}

	/// <summary>The position of the toolbar in its band.</summary>
	public int BandIndex
	{
		get => (int)GetValue(BandIndexProperty)!;
		set => SetValue(BandIndexProperty, value);
	}
}
