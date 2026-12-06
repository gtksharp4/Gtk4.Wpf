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
		float x = distanceX * DecayConstant(decay?.X ?? DefaultDecayRate);
		float y = distanceY * DecayConstant(decay?.Y ?? DefaultDecayRate);
		StartInertia(0, new Vector3(x, y, 0), 0f, true, null);
	}

	/// <summary>The velocity per pixel the inertia carries: the speed that carries the position one pixel.</summary>
	static float DecayConstant(float decayRate) => (float)(-60.0 * Math.Log(Math.Min(0.999, Math.Max(0.001, decayRate))));
}
