using System;
using System.Numerics;
using System.Threading.Tasks;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Microsoft.UI.Xaml;

/// <summary>
/// What AnimatedVisualPlayer and AnimatedIcon share: it creates the IAnimatedVisual of a source, draws its root visual
/// over the owner element (scaled for a Stretch) and plays the "Progress" scalar of <c>RootVisual.Properties</c>
/// between two progress values on the layer's animation clock.
/// </summary>
sealed class AnimatedVisualHost
{
	const string Progress = "Progress";

	readonly UIElement _owner;
	readonly Action _changed;
	ContainerVisual? _wrapper;
	TaskCompletionSource<object?>? _playing;
	CompositionScopedBatch? _batch;
	bool _paused;
	bool _running;
	double _playFrom;

	public AnimatedVisualHost(UIElement owner, Action changed)
	{
		_owner = owner;
		_changed = changed;
	}

	public IAnimatedVisual? Visual { get; private set; }

	public object? Diagnostics { get; private set; }

	/// <summary>A play is underway: true while paused too, as in the real player; false once it finished.</summary>
	public bool IsPlaying => _running;

	public bool HasVisual => Visual != null;

	public Vector2 NaturalSize => Visual?.Size ?? Vector2.Zero;

	public CompositionPropertySet? ProgressObject => Visual?.RootVisual.Properties;

	/// <summary>Creates the visual of a source (or none); true when one was created.</summary>
	public bool Load(IAnimatedVisualSource? source)
	{
		Unload();
		if (source == null)
			return false;
		IAnimatedVisual? created = null;
		object? diagnostics = null;
		try
		{
			created = source is IAnimatedVisualSource3 animated
				? animated.TryCreateAnimatedVisual(Hosting.CompositorSource.Shared, out diagnostics!, true)
				: source.TryCreateAnimatedVisual(Hosting.CompositorSource.Shared, out diagnostics!);
		}
		catch (Exception)
		{
			created = null;
		}
		Diagnostics = diagnostics;
		if (created?.RootVisual == null)
		{
			created?.Dispose();
			return false;
		}
		Visual = created;
		var props = created.RootVisual.Properties;
		if (props.TryGetScalar(Progress, out _) != CompositionGetValueStatus.Succeeded)
			props.InsertScalar(Progress, 0f);
		_wrapper = Hosting.CompositorSource.Shared.CreateContainerVisual();
		_wrapper.Children.InsertAtTop(created.RootVisual);
		ElementCompositionPreview.SetElementChildVisual(_owner, _wrapper);
		return true;
	}

	public void Unload()
	{
		Stop(false);
		if (Visual == null)
			return;
		ElementCompositionPreview.SetElementChildVisual(_owner, null!);
		_wrapper?.Children.RemoveAll();
		_wrapper = null;
		Visual.Dispose();
		Visual = null;
		Diagnostics = null;
	}

	/// <summary>Scales and centres the visual for a final size under a stretch mode.</summary>
	public void Arrange(Size finalSize, Stretch stretch)
	{
		if (_wrapper == null)
			return;
		var natural = NaturalSize;
		var (sx, sy) = ScaleFor(stretch, finalSize.Width, finalSize.Height, natural);
		_wrapper.Scale = new Vector3((float)sx, (float)sy, 1f);
		_wrapper.Offset = new Vector3((float)((finalSize.Width - natural.X * sx) / 2),
			(float)((finalSize.Height - natural.Y * sy) / 2), 0f);
	}

	/// <summary>The scale on each axis; an infinite size does not constrain its axis.</summary>
	public static (double X, double Y) ScaleFor(Stretch stretch, double width, double height, Vector2 natural)
	{
		if (stretch == Stretch.None || natural.X <= 0 || natural.Y <= 0)
			return (1, 1);
		bool boundedW = !double.IsInfinity(width), boundedH = !double.IsInfinity(height);
		double sx = boundedW ? width / natural.X : 1, sy = boundedH ? height / natural.Y : 1;
		if (!boundedW && !boundedH)
			return (1, 1);
		if (!boundedW)
			sx = sy;
		if (!boundedH)
			sy = sx;
		switch (stretch)
		{
			case Stretch.Uniform: return (Math.Min(sx, sy), Math.Min(sx, sy));
			case Stretch.UniformToFill: return (Math.Max(sx, sy), Math.Max(sx, sy));
			default: return (sx, sy);
		}
	}

	public IAsyncAction Play(double fromProgress, double toProgress, bool looped, double playbackRate)
	{
		if (Visual == null)
			return Async.FromTask(Task.CompletedTask);
		fromProgress = Math.Max(0, Math.Min(1, fromProgress));
		toProgress = Math.Max(0, Math.Min(1, toProgress));
		Stop(false);
		var props = ProgressObject!;
		double seconds = Visual.Duration.TotalSeconds * Math.Abs(toProgress - fromProgress);
		if (seconds <= 0)
		{
			props.InsertScalar(Progress, (float)toProgress);
			return Async.FromTask(Task.CompletedTask);
		}
		var compositor = props.Compositor;
		var animation = compositor.CreateScalarKeyFrameAnimation();
		animation.InsertKeyFrame(0f, (float)fromProgress);
		animation.InsertKeyFrame(1f, (float)toProgress, compositor.CreateLinearEasingFunction());
		animation.Duration = TimeSpan.FromSeconds(seconds);
		if (looped)
			animation.IterationBehavior = AnimationIterationBehavior.Forever;
		var playing = new TaskCompletionSource<object?>();
		_playing = playing;
		var batch = compositor.CreateScopedBatch(looped ? CompositionBatchTypes.InfiniteAnimation
			: CompositionBatchTypes.Animation);
		_batch = batch;
		props.StartAnimation(Progress, animation);
		batch.End();
		_running = true;
		_playFrom = fromProgress;
		_paused = false;
		SetRate(playbackRate);
		if (!looped)
		{
			batch.Completed += (s, e) =>
			{
				if (!ReferenceEquals(_batch, batch))
					return;
				_batch = null;
				_playing = null;
				_running = false;
				playing.TrySetResult(null);
				_changed();
			};
		}
		_changed();
		return Async.FromTask((Task)playing.Task);
	}

	public void SetRate(double playbackRate)
	{
		var controller = ProgressObject?.TryGetAnimationController(Progress);
		if (controller != null)
			controller.PlaybackRate = (float)playbackRate;
	}

	public void Pause()
	{
		var controller = ProgressObject?.TryGetAnimationController(Progress);
		if (controller == null || !_running || _paused)
			return;
		controller.Pause();
		_paused = true;
		_changed();
	}

	public void Resume()
	{
		var controller = ProgressObject?.TryGetAnimationController(Progress);
		if (controller == null || !_running || !_paused)
			return;
		controller.Resume();
		_paused = false;
		_changed();
	}

	/// <summary>Stops the animation where it is (the progress stays) and completes the pending PlayAsync.</summary>
	public void Stop(bool notify)
	{
		var playing = _playing;
		bool was = _running;
		_batch = null;
		_playing = null;
		_running = false;
		_paused = false;
		ProgressObject?.StopAnimation(Progress);
		playing?.TrySetResult(null);
		if (notify && was)
			_changed();
	}

	/// <summary>The real player's Stop: only while a play is underway, back to where that play started.</summary>
	public void StopPlay()
	{
		if (_running)
			SetProgress(_playFrom);
	}

	public void SetProgress(double progress)
	{
		if (Visual == null)
			return;
		Stop(true);
		ProgressObject!.InsertScalar(Progress, (float)Math.Max(0, Math.Min(1, progress)));
	}
}
