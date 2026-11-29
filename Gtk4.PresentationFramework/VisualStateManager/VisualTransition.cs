using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>
/// Describes how a <see cref="VisualStateGroup"/> moves from one state to another. A transition with neither
/// <see cref="From"/> nor <see cref="To"/> is the group's default. GTK gap: <see cref="GeneratedDuration"/> and
/// <see cref="GeneratedEasingFunction"/> are stored only (no cross-fade animations are generated); only an
/// explicit <see cref="Storyboard"/> is played.
/// </summary>
public class VisualTransition
{
	/// <summary>Creates a default transition.</summary>
	public VisualTransition() { }

	/// <summary>The name of the state this transition leaves, or null for any.</summary>
	public string? From { get; set; }

	/// <summary>The name of the state this transition enters, or null for any.</summary>
	public string? To { get; set; }

	/// <summary>The duration of the generated transition animations (stored).</summary>
	public Duration GeneratedDuration { get; set; } = new Duration(TimeSpan.Zero);

	/// <summary>The easing of the generated transition animations (stored).</summary>
	public IEasingFunction? GeneratedEasingFunction { get; set; }

	/// <summary>The storyboard played while moving between the states.</summary>
	public Storyboard? Storyboard { get; set; }

	internal bool IsDefault => From == null && To == null;
}
