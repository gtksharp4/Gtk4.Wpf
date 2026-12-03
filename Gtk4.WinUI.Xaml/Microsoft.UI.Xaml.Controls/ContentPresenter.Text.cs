using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The text properties of a presenter: they style the content when it is shown as text.</summary>
public partial class ContentPresenter
{
	public static DependencyProperty ForegroundProperty { get; } = DependencyProperty.Register(
		nameof(Foreground), typeof(Brush), typeof(ContentPresenter), new PropertyMetadata(null!));

	public static DependencyProperty FontSizeProperty { get; } = DependencyProperty.Register(
		nameof(FontSize), typeof(double), typeof(ContentPresenter), new PropertyMetadata(14.0));

	public static DependencyProperty FontWeightProperty { get; } = DependencyProperty.Register(
		nameof(FontWeight), typeof(FontWeight), typeof(ContentPresenter), new PropertyMetadata(new FontWeight(400)));

	public Brush Foreground
	{
		get => (Brush)GetValue(ForegroundProperty);
		set => SetValue(ForegroundProperty, value);
	}

	public double FontSize
	{
		get => (double)GetValue(FontSizeProperty);
		set => SetValue(FontSizeProperty, value);
	}

	public FontWeight FontWeight
	{
		get => (FontWeight)GetValue(FontWeightProperty);
		set => SetValue(FontWeightProperty, value);
	}

	void ApplyTextToPeer(DependencyProperty dp, object? value)
	{
		var peer = (WpfC.ContentControl)Peer;
		if (dp == ForegroundProperty)
		{
			if (value is Brush brush) peer.Foreground = brush.ToWpf();
			else peer.ClearValue(WpfC.Control.ForegroundProperty);
		}
		else if (dp == FontSizeProperty) peer.FontSize = (double)value!;
		else if (dp == FontWeightProperty) peer.FontWeight = ((FontWeight)value!).ToWpf();
	}
}
