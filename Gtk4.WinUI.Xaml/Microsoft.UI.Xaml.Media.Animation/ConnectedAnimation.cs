using System;
using System.Collections.Generic;
using global::Windows.Foundation;
using Microsoft.UI.Dispatching;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>
/// Base of the connected animation configurations. The layer plays no connected animation, so a configuration is
/// only stored.
/// </summary>
public class ConnectedAnimationConfiguration : DependencyObject
{
	internal ConnectedAnimationConfiguration()
	{
	}
}

public sealed class BasicConnectedAnimationConfiguration : ConnectedAnimationConfiguration
{
	public BasicConnectedAnimationConfiguration()
	{
	}
}

public sealed class DirectConnectedAnimationConfiguration : ConnectedAnimationConfiguration
{
	public DirectConnectedAnimationConfiguration()
	{
	}
}

public sealed class GravityConnectedAnimationConfiguration : ConnectedAnimationConfiguration
{
	public GravityConnectedAnimationConfiguration()
	{
	}

	public bool IsShadowEnabled { get; set; } = true;
}

/// <summary>
/// A connected animation between two elements. Documented no-op: nothing is drawn between the source and the
/// destination. <see cref="TryStart(UIElement)"/> reports that it started and raises <see cref="Completed"/> at
/// once (queued on the dispatcher), so code that waits for the end of the animation carries on.
/// </summary>
public sealed class ConnectedAnimation : DependencyObject
{
	TypedEventHandler<ConnectedAnimation, object>? _completed;
	bool _started;

	internal ConnectedAnimation(string key)
	{
		Key = key;
	}

	internal string Key { get; }

	public ConnectedAnimationConfiguration Configuration { get; set; } = null!;

	public bool IsScaleAnimationEnabled { get; set; } = true;

	public event TypedEventHandler<ConnectedAnimation, object> Completed
	{
		add => _completed += value;
		remove => _completed -= value;
	}

	public void Cancel() => _started = true;

	public bool TryStart(UIElement destination) => TryStart(destination, Array.Empty<UIElement>());

	public bool TryStart(UIElement destination, IEnumerable<UIElement> coordinatedElements)
	{
		if (destination == null) throw new ArgumentNullException(nameof(destination));
		if (_started)
			return false;
		_started = true;
		var queue = DispatcherQueue.GetForCurrentThread();
		if (queue == null || !queue.TryEnqueue(() => _completed?.Invoke(this, null!)))
			_completed?.Invoke(this, null!);
		return true;
	}
}

/// <summary>
/// Prepares connected animations by key. Documented no-op stub: <see cref="PrepareToAnimate"/> remembers the
/// animation so <see cref="GetAnimation"/> finds it once, as the real service does, but no animation is rendered.
/// </summary>
public sealed class ConnectedAnimationService : DependencyObject
{
	[ThreadStatic]
	static ConnectedAnimationService? _current;

	readonly Dictionary<string, ConnectedAnimation> _prepared = new Dictionary<string, ConnectedAnimation>();

	ConnectedAnimationService()
	{
	}

	public TimeSpan DefaultDuration { get; set; } = TimeSpan.FromMilliseconds(300);

	public static ConnectedAnimationService GetForCurrentView() => _current ??= new ConnectedAnimationService();

	public ConnectedAnimation PrepareToAnimate(string key, UIElement source)
	{
		if (key == null) throw new ArgumentNullException(nameof(key));
		if (source == null) throw new ArgumentNullException(nameof(source));
		var animation = new ConnectedAnimation(key);
		_prepared[key] = animation;
		return animation;
	}

	/// <summary>The prepared animation of the key, handed out once; null when none was prepared.</summary>
	public ConnectedAnimation GetAnimation(string key)
	{
		if (key == null) throw new ArgumentNullException(nameof(key));
		if (!_prepared.TryGetValue(key, out var animation))
			return null!;
		_prepared.Remove(key);
		return animation;
	}
}
