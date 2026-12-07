using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public partial class AnimatedVisualPlayer
{
	IDynamicAnimatedVisualSource? _dynamicSource;

	/// <summary>Follows <see cref="IDynamicAnimatedVisualSource.AnimatedVisualInvalidated"/> of the current source.</summary>
	void HookDynamicSource()
	{
		if (ReferenceEquals(_dynamicSource, Source))
			return;
		if (_dynamicSource != null)
			_dynamicSource.AnimatedVisualInvalidated -= OnDynamicSourceInvalidated;
		_dynamicSource = Source as IDynamicAnimatedVisualSource;
		if (_dynamicSource != null)
			_dynamicSource.AnimatedVisualInvalidated += OnDynamicSourceInvalidated;
	}

	// The source says its visual changed: create it again, as the real player does (a visual in the middle of a play
	// restarts, because it is a new visual).
	void OnDynamicSourceInvalidated(IDynamicAnimatedVisualSource sender, object args)
	{
		// Out of the tree the visual stays unloaded; entering the tree again loads the new one.
		if (!_unloaded && ReferenceEquals(sender, Source))
			LoadSource();
	}
}
