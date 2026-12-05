using System;
using Microsoft.UI.Input;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Input;

[Flags]
public enum ManipulationModes : uint
{
	None = 0,
	TranslateX = 1,
	TranslateY = 2,
	TranslateRailsX = 4,
	TranslateRailsY = 8,
	Rotate = 16,
	Scale = 32,
	TranslateInertia = 64,
	RotateInertia = 128,
	ScaleInertia = 256,
	All = 65535,
	System = 65536,
}

public delegate void ManipulationStartedEventHandler(object sender, ManipulationStartedRoutedEventArgs e);

public delegate void ManipulationDeltaEventHandler(object sender, ManipulationDeltaRoutedEventArgs e);

public delegate void ManipulationCompletedEventHandler(object sender, ManipulationCompletedRoutedEventArgs e);

public delegate void ManipulationInertiaStartingEventHandler(object sender, ManipulationInertiaStartingRoutedEventArgs e);

public class ManipulationStartedRoutedEventArgs : RoutedEventArgs
{
	public ManipulationStartedRoutedEventArgs()
	{
	}

	public UIElement Container { get; internal set; } = null!;

	public ManipulationDelta Cumulative { get; internal set; }

	public bool Handled { get; set; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public Point Position { get; internal set; }

	internal bool Completing { get; private set; }

	/// <summary>Ends the manipulation: no further delta is raised, and ManipulationCompleted follows.</summary>
	public void Complete() => Completing = true;
}

public sealed class ManipulationDeltaRoutedEventArgs : RoutedEventArgs
{
	public ManipulationDeltaRoutedEventArgs()
	{
	}

	public UIElement Container { get; internal set; } = null!;

	public ManipulationDelta Cumulative { get; internal set; }

	public ManipulationDelta Delta { get; internal set; }

	public bool Handled { get; set; }

	/// <summary>Always false: no inertia is produced.</summary>
	public bool IsInertial => false;

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public Point Position { get; internal set; }

	public ManipulationVelocities Velocities { get; internal set; }

	internal bool Completing { get; private set; }

	/// <summary>Ends the manipulation: no further delta is raised, and ManipulationCompleted follows.</summary>
	public void Complete() => Completing = true;
}

public sealed class ManipulationCompletedRoutedEventArgs : RoutedEventArgs
{
	public ManipulationCompletedRoutedEventArgs()
	{
	}

	public UIElement Container { get; internal set; } = null!;

	public ManipulationDelta Cumulative { get; internal set; }

	public bool Handled { get; set; }

	public bool IsInertial => false;

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public Point Position { get; internal set; }

	public ManipulationVelocities Velocities { get; internal set; }
}

public sealed class InertiaTranslationBehavior
{
	internal InertiaTranslationBehavior()
	{
	}

	public double DesiredDeceleration { get; set; }

	public double DesiredDisplacement { get; set; }
}

public sealed class InertiaRotationBehavior
{
	internal InertiaRotationBehavior()
	{
	}

	public double DesiredDeceleration { get; set; }

	public double DesiredRotation { get; set; }
}

public sealed class InertiaExpansionBehavior
{
	internal InertiaExpansionBehavior()
	{
	}

	public double DesiredDeceleration { get; set; }

	public double DesiredExpansion { get; set; }
}

/// <summary>Never raised: the layer produces no inertia, but the type lets handlers compile.</summary>
public sealed class ManipulationInertiaStartingRoutedEventArgs : RoutedEventArgs
{
	public ManipulationInertiaStartingRoutedEventArgs()
	{
	}

	public UIElement Container { get; internal set; } = null!;

	public ManipulationDelta Cumulative { get; internal set; }

	public ManipulationDelta Delta { get; internal set; }

	public InertiaExpansionBehavior ExpansionBehavior { get; set; } = new InertiaExpansionBehavior();

	public bool Handled { get; set; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public InertiaRotationBehavior RotationBehavior { get; set; } = new InertiaRotationBehavior();

	public InertiaTranslationBehavior TranslationBehavior { get; set; } = new InertiaTranslationBehavior();

	public ManipulationVelocities Velocities { get; internal set; }
}
