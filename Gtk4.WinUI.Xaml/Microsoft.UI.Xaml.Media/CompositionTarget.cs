using System;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

/// <summary>The arguments of <see cref="CompositionTarget.Rendering"/> (the event types them as object).</summary>
public sealed class RenderingEventArgs
{
	internal RenderingEventArgs(TimeSpan renderingTime)
	{
		RenderingTime = renderingTime;
	}

	/// <summary>The time of the frame since the first frame callback of the process.</summary>
	public TimeSpan RenderingTime { get; }
}

/// <summary>The arguments of <see cref="CompositionTarget.Rendered"/>.</summary>
public sealed class RenderedEventArgs
{
	internal RenderedEventArgs(TimeSpan frameDuration)
	{
		FrameDuration = frameDuration;
	}

	/// <summary>The time since the previous frame.</summary>
	public TimeSpan FrameDuration { get; }
}

/// <summary>
/// Per-frame callbacks. <see cref="Rendering"/> and <see cref="Rendered"/> are raised about every 16 ms on the UI
/// thread while a handler is attached, from the engine's frame callback (the WPF layer's <c>CompositionTarget</c>,
/// a GLib timer), with <see cref="Rendering"/> first. Fallback: <see cref="SurfaceContentsLost"/> is stored and never
/// raised, as no surface of the layer is lost with a graphics device.
/// </summary>
public sealed class CompositionTarget
{
	static EventHandler<object>? _rendering;
	static EventHandler<RenderedEventArgs>? _rendered;
	static bool _hooked;
	static TimeSpan _last;

	CompositionTarget()
	{
	}

	public static event EventHandler<object> Rendering
	{
		add
		{
			_rendering += value;
			Hook();
		}
		remove
		{
			_rendering -= value;
			Unhook();
		}
	}

	public static event EventHandler<RenderedEventArgs> Rendered
	{
		add
		{
			_rendered += value;
			Hook();
		}
		remove
		{
			_rendered -= value;
			Unhook();
		}
	}

	static EventHandler<object>? _surfaceContentsLost;

	public static event EventHandler<object> SurfaceContentsLost
	{
		add => _surfaceContentsLost += value;
		remove => _surfaceContentsLost -= value;
	}

	/// <summary>The compositor of the UI thread: the one every window and element visual uses.</summary>
	public static Compositor GetCompositorForCurrentThread() => CompositorSource.Shared;

	static void Hook()
	{
		if (_hooked)
			return;
		_hooked = true;
		_last = TimeSpan.Zero;
		WpfMedia.CompositionTarget.Rendering += OnFrame;
	}

	static void Unhook()
	{
		if (!_hooked || _rendering != null || _rendered != null)
			return;
		_hooked = false;
		WpfMedia.CompositionTarget.Rendering -= OnFrame;
	}

	static void OnFrame(object? sender, EventArgs e)
	{
		var time = (e as WpfMedia.RenderingEventArgs)?.RenderingTime ?? TimeSpan.Zero;
		var duration = _last == TimeSpan.Zero ? TimeSpan.Zero : time - _last;
		_last = time;
		_rendering?.Invoke(null, new RenderingEventArgs(time));
		_rendered?.Invoke(null, new RenderedEventArgs(duration));
	}
}
