using System.Runtime.CompilerServices;

namespace Microsoft.UI.Xaml.Media.Animation;

public sealed partial class Storyboard
{
	static readonly ConditionalWeakTable<Timeline, PropertyPathResolver> _direct =
		new ConditionalWeakTable<Timeline, PropertyPathResolver>();

	/// <summary>Aims a layer-generated animation at a known property instead of a name and a path.</summary>
	internal static void SetDirectTarget(Timeline timeline, PropertyPathResolver slot)
	{
		_direct.Remove(timeline);
		_direct.Add(timeline, slot);
	}

	internal static PropertyPathResolver? DirectTargetOf(Timeline timeline) =>
		_direct.TryGetValue(timeline, out var slot) ? slot : null;
}
