using Windows.Foundation;

namespace Microsoft.UI.Xaml.Input;

public delegate void ManipulationStartingEventHandler(object sender, ManipulationStartingRoutedEventArgs e);

/// <summary>The centre and radius of a rotation. The layer produces no rotation, so a pivot has no effect.</summary>
public sealed class ManipulationPivot
{
	public ManipulationPivot()
	{
	}

	public ManipulationPivot(Point center, double radius)
	{
		Center = center;
		Radius = radius;
	}

	public Point Center { get; set; }

	public double Radius { get; set; }
}

/// <summary>
/// Raised when a pointer goes down on an element that has a ManipulationStarting handler, before the manipulation
/// starts. A handler can change <see cref="Mode"/> to decide what the manipulation does. <see cref="Container"/> and
/// <see cref="Pivot"/> are kept for the handler but the layer measures positions against the element itself and
/// produces no rotation.
/// </summary>
public sealed class ManipulationStartingRoutedEventArgs : RoutedEventArgs
{
	public ManipulationStartingRoutedEventArgs()
	{
	}

	public UIElement Container { get; set; } = null!;

	public bool Handled { get; set; }

	public ManipulationModes Mode { get; set; }

	public ManipulationPivot Pivot { get; set; } = null!;
}
