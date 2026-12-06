namespace Windows.Graphics.Effects;

/// <summary>
/// An input of a graphics effect: another effect or a source parameter. The compositor reads the effect graph a
/// <c>CompositionEffectFactory</c> is created from through these interfaces.
/// </summary>
public interface IGraphicsEffectSource
{
}

/// <summary>An effect of a graph; <see cref="Name"/> prefixes the animatable property names ("Blur.BlurAmount").</summary>
public interface IGraphicsEffect : IGraphicsEffectSource
{
	string Name { get; set; }
}
