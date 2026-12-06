using System;
using System.Numerics;

namespace Microsoft.UI.Composition.Interactions;

public sealed partial class InteractionTracker
{
	/// <summary>An input (the wheel) that carries the position by the distances by inertia, as an impulse.</summary>
	internal void Impulse(float distanceX, float distanceY)
	{
		if (_mode == Mode.Interacting)
			return;
		var decay = PositionInertiaDecayRate;
		float x = distanceX * (float)DecayConstant(decay?.X ?? DefaultDecayRate);
		float y = distanceY * (float)DecayConstant(decay?.Y ?? DefaultDecayRate);
		StartInertia(0, new Vector3(x, y, 0), 0f, true, null);
	}

	/// <summary>
	/// The exponential rate of the inertia per second, and the velocity per pixel the inertia carries. The decay rate is
	/// the part of the velocity lost per second (as WinUI documents it: the nearer to 1, the sooner it stops).
	/// </summary>
	static double DecayConstant(double decayRate) =>
		-Math.Log(1.0 - Math.Min(0.999, Math.Max(0.001, decayRate)));
}
