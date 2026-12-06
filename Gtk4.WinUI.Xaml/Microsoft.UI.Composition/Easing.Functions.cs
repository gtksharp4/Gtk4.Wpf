using System;
using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Composition;

/// <summary>
/// The easing functions below evaluate the formula of the XAML easing function of the same name
/// (<c>Microsoft.UI.Xaml.Media.Animation</c>), so a Composition and a XAML animation ease alike.
/// </summary>
static class ModeEasing
{
	public static T Make<T>(T ease, CompositionEasingFunctionMode mode) where T : EasingFunctionBase
	{
		ease.EasingMode = mode switch
		{
			CompositionEasingFunctionMode.In => EasingMode.EaseIn,
			CompositionEasingFunctionMode.Out => EasingMode.EaseOut,
			_ => EasingMode.EaseInOut,
		};
		return ease;
	}
}

/// <summary>Pulls back before moving to the end; <see cref="Amplitude"/> is how far.</summary>
public sealed class BackEasingFunction : CompositionEasingFunction
{
	readonly EasingFunctionBase _ease;

	public CompositionEasingFunctionMode Mode { get; }

	internal override float Ease(float progress) => (float)_ease.Ease(progress);

	internal BackEasingFunction(Compositor compositor, CompositionEasingFunctionMode mode, float amplitude)
		: base(compositor)
	{
		Mode = mode;
		_ease = ModeEasing.Make(new BackEase { Amplitude = amplitude }, mode);
		Amplitude = amplitude;
	}

	public float Amplitude { get; }
}

/// <summary>Bounces <see cref="Bounces"/> times, each bounce lower by <see cref="Bounciness"/>.</summary>
public sealed class BounceEasingFunction : CompositionEasingFunction
{
	readonly EasingFunctionBase _ease;

	public CompositionEasingFunctionMode Mode { get; }

	internal override float Ease(float progress) => (float)_ease.Ease(progress);

	internal BounceEasingFunction(Compositor compositor, CompositionEasingFunctionMode mode, int bounces,
		float bounciness)
		: base(compositor)
	{
		Mode = mode;
		_ease = ModeEasing.Make(new BounceEase { Bounces = bounces, Bounciness = bounciness }, mode);
		Bounces = bounces;
		Bounciness = bounciness;
	}

	public int Bounces { get; }

	public float Bounciness { get; }
}

public sealed class CircleEasingFunction : CompositionEasingFunction
{
	readonly EasingFunctionBase _ease;

	public CompositionEasingFunctionMode Mode { get; }

	internal override float Ease(float progress) => (float)_ease.Ease(progress);

	internal CircleEasingFunction(Compositor compositor, CompositionEasingFunctionMode mode)
		: base(compositor)
	{
		Mode = mode;
		_ease = ModeEasing.Make(new CircleEase(), mode);
	}
}

/// <summary>Oscillates <see cref="Oscillations"/> times around the end value, with <see cref="Springiness"/>.</summary>
public sealed class ElasticEasingFunction : CompositionEasingFunction
{
	readonly EasingFunctionBase _ease;

	public CompositionEasingFunctionMode Mode { get; }

	internal override float Ease(float progress) => (float)_ease.Ease(progress);

	internal ElasticEasingFunction(Compositor compositor, CompositionEasingFunctionMode mode, int oscillations,
		float springiness)
		: base(compositor)
	{
		Mode = mode;
		_ease = ModeEasing.Make(new ElasticEase { Oscillations = oscillations, Springiness = springiness }, mode);
		Oscillations = oscillations;
		Springiness = springiness;
	}

	public int Oscillations { get; }

	public float Springiness { get; }
}

public sealed class ExponentialEasingFunction : CompositionEasingFunction
{
	readonly EasingFunctionBase _ease;

	public CompositionEasingFunctionMode Mode { get; }

	internal override float Ease(float progress) => (float)_ease.Ease(progress);

	internal ExponentialEasingFunction(Compositor compositor, CompositionEasingFunctionMode mode, float exponent)
		: base(compositor)
	{
		Mode = mode;
		_ease = ModeEasing.Make(new ExponentialEase { Exponent = exponent }, mode);
		Exponent = exponent;
	}

	public float Exponent { get; }
}

public sealed class PowerEasingFunction : CompositionEasingFunction
{
	readonly EasingFunctionBase _ease;

	public CompositionEasingFunctionMode Mode { get; }

	internal override float Ease(float progress) => (float)_ease.Ease(progress);

	internal PowerEasingFunction(Compositor compositor, CompositionEasingFunctionMode mode, float power)
		: base(compositor)
	{
		Mode = mode;
		_ease = ModeEasing.Make(new PowerEase { Power = power }, mode);
		Power = power;
	}

	public float Power { get; }
}

public sealed class SineEasingFunction : CompositionEasingFunction
{
	readonly EasingFunctionBase _ease;

	public CompositionEasingFunctionMode Mode { get; }

	internal override float Ease(float progress) => (float)_ease.Ease(progress);

	internal SineEasingFunction(Compositor compositor, CompositionEasingFunctionMode mode)
		: base(compositor)
	{
		Mode = mode;
		_ease = ModeEasing.Make(new SineEase(), mode);
	}
}

public sealed partial class Compositor
{
	// The real Compositor has no public factory for these; CompositionEasingFunction has the static ones.
	internal BackEasingFunction CreateBackEasingFunction(CompositionEasingFunctionMode mode, float amplitude) =>
		new BackEasingFunction(this, mode, amplitude);

	internal BounceEasingFunction CreateBounceEasingFunction(CompositionEasingFunctionMode mode, int bounces,
		float bounciness) => new BounceEasingFunction(this, mode, bounces, bounciness);

	internal CircleEasingFunction CreateCircleEasingFunction(CompositionEasingFunctionMode mode) =>
		new CircleEasingFunction(this, mode);

	internal ElasticEasingFunction CreateElasticEasingFunction(CompositionEasingFunctionMode mode, int oscillations,
		float springiness) => new ElasticEasingFunction(this, mode, oscillations, springiness);

	internal ExponentialEasingFunction CreateExponentialEasingFunction(CompositionEasingFunctionMode mode,
		float exponent) => new ExponentialEasingFunction(this, mode, exponent);

	internal PowerEasingFunction CreatePowerEasingFunction(CompositionEasingFunctionMode mode, float power) =>
		new PowerEasingFunction(this, mode, power);

	internal SineEasingFunction CreateSineEasingFunction(CompositionEasingFunctionMode mode) =>
		new SineEasingFunction(this, mode);
}

public partial class CompositionEasingFunction
{
	public static BackEasingFunction CreateBackEasingFunction(Compositor owner, CompositionEasingFunctionMode mode,
		float amplitude) => owner.CreateBackEasingFunction(mode, amplitude);

	public static BounceEasingFunction CreateBounceEasingFunction(Compositor owner, CompositionEasingFunctionMode mode,
		int bounces, float bounciness) => owner.CreateBounceEasingFunction(mode, bounces, bounciness);

	public static CircleEasingFunction CreateCircleEasingFunction(Compositor owner,
		CompositionEasingFunctionMode mode) => owner.CreateCircleEasingFunction(mode);

	public static ElasticEasingFunction CreateElasticEasingFunction(Compositor owner,
		CompositionEasingFunctionMode mode, int oscillations, float springiness) =>
		owner.CreateElasticEasingFunction(mode, oscillations, springiness);

	public static ExponentialEasingFunction CreateExponentialEasingFunction(Compositor owner,
		CompositionEasingFunctionMode mode, float exponent) => owner.CreateExponentialEasingFunction(mode, exponent);

	public static PowerEasingFunction CreatePowerEasingFunction(Compositor owner, CompositionEasingFunctionMode mode,
		float power) => owner.CreatePowerEasingFunction(mode, power);

	public static SineEasingFunction CreateSineEasingFunction(Compositor owner, CompositionEasingFunctionMode mode) =>
		owner.CreateSineEasingFunction(mode);
}
