using global::Windows.Foundation;

namespace Microsoft.UI.Input;

public sealed partial class GestureRecognizer
{
	MouseWheelParameters? _wheel;

	/// <summary>Kept and read back: wheel gestures are not recognized (see the class remarks).</summary>
	public CrossSlideThresholds CrossSlideThresholds { get; set; }

	/// <summary>
	/// Runs the inertia of a finished manipulation by hand (<see cref="AutoProcessInertia"/> false). The layer
	/// produces no inertia (<see cref="IsInertial"/> is always false), so there is nothing to run and the call does nothing.
	/// </summary>
	public void ProcessInertia()
	{
	}

	public MouseWheelParameters MouseWheelParameters => _wheel ??= new MouseWheelParameters();

	/// <summary>Never raised: a mouse produces no cross-slide, see the class remarks.</summary>
	public event TypedEventHandler<GestureRecognizer, CrossSlidingEventArgs> CrossSliding
	{
		add => _crossSliding += value;
		remove => _crossSliding -= value;
	}

	TypedEventHandler<GestureRecognizer, CrossSlidingEventArgs>? _crossSliding;

	/// <summary>Never raised: the layer has no inertia, see the class remarks.</summary>
	public event TypedEventHandler<GestureRecognizer, ManipulationInertiaStartingEventArgs> ManipulationInertiaStarting
	{
		add => _inertiaStarting += value;
		remove => _inertiaStarting -= value;
	}

	TypedEventHandler<GestureRecognizer, ManipulationInertiaStartingEventArgs>? _inertiaStarting;

}
