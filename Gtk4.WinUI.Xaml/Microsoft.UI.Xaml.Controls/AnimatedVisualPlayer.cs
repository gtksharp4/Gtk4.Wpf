using System;
using System.Collections.Generic;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Plays an <see cref="IAnimatedVisual"/>: it creates the visual from <see cref="Source"/>, draws its root visual
/// scaled by <see cref="Stretch"/> and drives the scalar "Progress" property of <c>RootVisual.Properties</c>
/// (<see cref="ProgressObject"/>) with a linear animation over the visual's <see cref="Duration"/>. With
/// <see cref="AutoPlay"/> (the default) the visual loops from 0 to 1 once it loaded. When the source gives no visual
/// the <see cref="FallbackContent"/> template is shown. <see cref="IsPlaying"/> stays true while paused, as in the real player;
/// <see cref="Stop"/> returns to where the current play started and does nothing when none is underway.
/// Leaving the tree unloads the visual and entering it again recreates it. The "Progress" of a visual's own
/// <c>AnimationController</c> can be bound to <c>_.Progress</c> with an expression animation. <see cref="AnimationOptimization"/> is stored only.
/// </summary>
public partial class AnimatedVisualPlayer : FrameworkElement
{
	readonly AnimatedVisualHost _host;
	UIElement? _fallback;
	bool _unloaded;

	public AnimatedVisualPlayer()
	{
		_host = new AnimatedVisualHost(this, UpdateState);
		Loaded += (s, e) => OnPlayerLoaded();
		Unloaded += (s, e) => OnPlayerUnloaded();
	}

	public static DependencyProperty AnimationOptimizationProperty { get; } = DependencyProperty.Register(
		nameof(AnimationOptimization), typeof(PlayerAnimationOptimization), typeof(AnimatedVisualPlayer),
		new PropertyMetadata(PlayerAnimationOptimization.Latency));

	public static DependencyProperty AutoPlayProperty { get; } = DependencyProperty.Register(
		nameof(AutoPlay), typeof(bool), typeof(AnimatedVisualPlayer), new PropertyMetadata(true));

	public static DependencyProperty DiagnosticsProperty { get; } = DependencyProperty.Register(
		nameof(Diagnostics), typeof(object), typeof(AnimatedVisualPlayer), new PropertyMetadata(null!));

	public static DependencyProperty DurationProperty { get; } = DependencyProperty.Register(
		nameof(Duration), typeof(TimeSpan), typeof(AnimatedVisualPlayer), new PropertyMetadata(TimeSpan.Zero));

	public static DependencyProperty FallbackContentProperty { get; } = DependencyProperty.Register(
		nameof(FallbackContent), typeof(DataTemplate), typeof(AnimatedVisualPlayer), new PropertyMetadata(null!));

	public static DependencyProperty IsAnimatedVisualLoadedProperty { get; } = DependencyProperty.Register(
		nameof(IsAnimatedVisualLoaded), typeof(bool), typeof(AnimatedVisualPlayer), new PropertyMetadata(false));

	public static DependencyProperty IsPlayingProperty { get; } = DependencyProperty.Register(
		nameof(IsPlaying), typeof(bool), typeof(AnimatedVisualPlayer), new PropertyMetadata(false));

	public static DependencyProperty PlaybackRateProperty { get; } = DependencyProperty.Register(
		nameof(PlaybackRate), typeof(double), typeof(AnimatedVisualPlayer), new PropertyMetadata(1.0));

	public static DependencyProperty SourceProperty { get; } = DependencyProperty.Register(
		nameof(Source), typeof(IAnimatedVisualSource), typeof(AnimatedVisualPlayer), new PropertyMetadata(null!));

	public static DependencyProperty StretchProperty { get; } = DependencyProperty.Register(
		nameof(Stretch), typeof(Stretch), typeof(AnimatedVisualPlayer), new PropertyMetadata(Stretch.Uniform));

	public PlayerAnimationOptimization AnimationOptimization
	{
		get => (PlayerAnimationOptimization)GetValue(AnimationOptimizationProperty);
		set => SetValue(AnimationOptimizationProperty, value);
	}

	public bool AutoPlay
	{
		get => (bool)GetValue(AutoPlayProperty);
		set => SetValue(AutoPlayProperty, value);
	}

	/// <summary>What the source reported when it created the visual (null when it reported nothing).</summary>
	public object Diagnostics => GetValue(DiagnosticsProperty);

	/// <summary>The duration of the loaded visual; zero when none is loaded.</summary>
	public TimeSpan Duration => (TimeSpan)GetValue(DurationProperty);

	public DataTemplate FallbackContent
	{
		get => (DataTemplate)GetValue(FallbackContentProperty);
		set => SetValue(FallbackContentProperty, value);
	}

	public bool IsAnimatedVisualLoaded => (bool)GetValue(IsAnimatedVisualLoadedProperty);

	public bool IsPlaying => (bool)GetValue(IsPlayingProperty);

	public double PlaybackRate
	{
		get => (double)GetValue(PlaybackRateProperty);
		set => SetValue(PlaybackRateProperty, value);
	}

	/// <summary>The object whose "Progress" scalar the player animates; null when no visual is loaded.</summary>
	public CompositionObject ProgressObject => _host.ProgressObject!;

	public IAnimatedVisualSource Source
	{
		get => (IAnimatedVisualSource)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	public Stretch Stretch
	{
		get => (Stretch)GetValue(StretchProperty);
		set => SetValue(StretchProperty, value);
	}

	/// <summary>
	/// Plays between two progress values (0 to 1); the action completes when a non-looped play ends, or when the play is
	/// replaced or stopped. With no visual loaded it completes at once.
	/// </summary>
	public IAsyncAction PlayAsync(double fromProgress, double toProgress, bool looped) =>
		_host.Play(fromProgress, toProgress, looped, PlaybackRate);

	public void Pause() => _host.Pause();

	public void Resume() => _host.Resume();

	/// <summary>Stops a play that is underway and returns to the progress it started from; does nothing otherwise.</summary>
	public void Stop() => _host.StopPlay();

	/// <summary>Stops the animation and shows a progress.</summary>
	public void SetProgress(double progress) => _host.SetProgress(progress);

	internal override Wpf.FrameworkElement CreatePeer() => new HostedPanel
	{
		Measurer = MeasureHost,
		Arranger = ArrangeHost,
	};

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		_fallback != null ? new DependencyObject[] { _fallback } : Array.Empty<DependencyObject>();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == SourceProperty || dp == FallbackContentProperty && !IsAnimatedVisualLoaded)
			LoadSource();
		else if (dp == StretchProperty)
			((HostedPanel)Peer).InvalidateHost();
		else if (dp == AutoPlayProperty)
		{
			if ((bool)value! && IsAnimatedVisualLoaded && !_host.IsPlaying)
				_ = _host.Play(0, 1, true, PlaybackRate);
		}
		else if (dp == PlaybackRateProperty)
			_host.SetRate((double)value!);
	}

	// As the real player: leaving the tree unloads the visual (its animations stop and it can be collected), entering
	// it again recreates the visual.
	void OnPlayerUnloaded()
	{
		if (IsLoaded || !_host.HasVisual)
			return;
		_unloaded = true;
		_host.Unload();
		SetValue(IsAnimatedVisualLoadedProperty, false);
		SetValue(DiagnosticsProperty, null!);
		SetValue(DurationProperty, TimeSpan.Zero);
		ShowFallback(false);
		UpdateState();
		((HostedPanel)Peer).InvalidateHost();
	}

	void OnPlayerLoaded()
	{
		if (_unloaded)
			LoadSource();
	}

	void LoadSource()
	{
		_unloaded = false;
		HookDynamicSource();
		bool loaded = _host.Load(Source);
		SetValue(IsAnimatedVisualLoadedProperty, loaded);
		SetValue(DiagnosticsProperty, _host.Diagnostics!);
		SetValue(DurationProperty, _host.Visual?.Duration ?? TimeSpan.Zero);
		ShowFallback(!loaded && Source != null && FallbackContent != null);
		UpdateState();
		((HostedPanel)Peer).InvalidateHost();
		if (loaded && AutoPlay)
			_ = _host.Play(0, 1, true, PlaybackRate);
	}

	void ShowFallback(bool show)
	{
		var host = (HostedPanel)Peer;
		if (_fallback != null)
		{
			host.Children.Remove(_fallback.Peer);
			ChildHost.Detach(_fallback);
			_fallback = null;
		}
		if (show && FallbackContent.LoadContent() is UIElement element)
		{
			_fallback = element;
			host.Children.Add(element.Peer);
			ChildHost.Attach(this, element);
		}
	}

	void UpdateState() => SetValue(IsPlayingProperty, _host.IsPlaying);

	Wpf.Size MeasureHost(Wpf.Size available)
	{
		if (_fallback != null)
		{
			_fallback.Measure(new Size(available.Width, available.Height));
			return new Wpf.Size(_fallback.DesiredSize.Width, _fallback.DesiredSize.Height);
		}
		var natural = _host.NaturalSize;
		if (_host.Visual == null)
			return default;
		var (sx, sy) = AnimatedVisualHost.ScaleFor(Stretch, available.Width, available.Height, natural);
		double w = natural.X * sx, h = natural.Y * sy;
		return new Wpf.Size(Math.Min(w, available.Width), Math.Min(h, available.Height));
	}

	Wpf.Size ArrangeHost(Wpf.Size finalSize)
	{
		if (_fallback != null)
			_fallback.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
		else
			_host.Arrange(new Size(finalSize.Width, finalSize.Height), Stretch);
		return finalSize;
	}
}
