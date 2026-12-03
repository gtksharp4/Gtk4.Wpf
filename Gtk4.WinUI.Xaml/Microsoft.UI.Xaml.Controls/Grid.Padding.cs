using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Grid.Padding (WinUI 3 has it, the WPF grid does not). The peer gets a fixed-size track before and after the
/// definitions in each direction that has padding, and the children are placed one track further in, the same way
/// the spacing tracks are interleaved. The background still fills the whole grid, as in WinUI.
/// </summary>
public partial class Grid
{
	public static DependencyProperty PaddingProperty { get; } = DependencyProperty.Register(
		nameof(Padding), typeof(Thickness), typeof(Grid), new PropertyMetadata(default(Thickness)));

	public Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty);
		set => SetValue(PaddingProperty, value);
	}

	bool RowsPadded => Inset.Top > 0 || Inset.Bottom > 0;

	bool ColumnsPadded => Inset.Left > 0 || Inset.Right > 0;

	void OnPaddingChanged()
	{
		RebuildRows();
		RebuildColumns();
		PlaceChildren();
	}
}
