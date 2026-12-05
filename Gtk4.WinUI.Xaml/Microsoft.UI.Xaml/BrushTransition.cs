using System;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Describes how a brush property animates when it changes. The engine applies a new brush at once: the transition
/// is kept (Duration included) so code that configures it runs unchanged, but the change does not animate.
/// </summary>
public class BrushTransition
{
	public BrushTransition()
	{
	}

	/// <summary>The length of the transition; the real default is 83 ms.</summary>
	public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(83);
}
