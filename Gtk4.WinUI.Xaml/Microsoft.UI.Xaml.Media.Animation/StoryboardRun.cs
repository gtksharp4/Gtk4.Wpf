using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Threading;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>One <c>Begin()</c> of a storyboard: its clock, its resolved targets and what it holds in the overlay.</summary>
sealed class StoryboardRun
{
	readonly Storyboard _storyboard;
	readonly List<Slot> _slots = new List<Slot>();
	readonly List<ThemeEffect> _effects = new List<ThemeEffect>();
	bool _paused;
	bool _completed;

	public StoryboardRun(Storyboard storyboard)
	{
		_storyboard = storyboard;
	}

	public ClockState State { get; private set; } = ClockState.Stopped;

	public TimeSpan Elapsed { get; private set; }

	sealed class Slot
	{
		public Timeline Leaf = null!;
		public PropertyPathResolver Path = null!;
	}

	public void Start()
	{
		foreach (var leaf in _storyboard.Leaves())
		{
			if (leaf.IsThemeAnimation)
			{
				_effects.AddRange(leaf.CreateEffects(FindNamed));
				continue;
			}
			var slot = Resolve(leaf);
			if (slot != null)
				_slots.Add(slot);
		}
		State = ClockState.Active;
		AnimationClock.Add(this);
		Apply();
	}

	/// <summary>The leaves of the storyboard with the property each one writes, without starting anything.</summary>
	public IEnumerable<(Timeline Leaf, PropertyPathResolver Path)> ResolveLeaves()
	{
		foreach (var leaf in _storyboard.Leaves())
			if (Resolve(leaf) is { } slot)
				yield return (leaf, slot.Path);
	}

	Slot? Resolve(Timeline leaf)
	{
		if (Storyboard.DirectTargetOf(leaf) is { } direct)
			return new Slot { Leaf = leaf, Path = direct };
		string path = Storyboard.GetTargetProperty(leaf);
		if (string.IsNullOrEmpty(path))
			return null;
		var target = Storyboard.TargetObjectOf(leaf);
		if (target == null)
		{
			string name = Storyboard.GetTargetName(leaf);
			if (string.IsNullOrEmpty(name))
				return null;
			target = FindNamed(name);
		}
		if (target == null)
			return null;
		var resolved = PropertyPathResolver.Resolve(target, path);
		return resolved == null ? null : new Slot { Leaf = leaf, Path = resolved };
	}

	DependencyObject? FindNamed(string name)
	{
		if (_storyboard.NameScopeRoot != null)
			return FrameworkElement.FindNameRealizing(_storyboard.NameScopeRoot, name) as DependencyObject;
		for (var scope = _storyboard.NameScopeStart; scope != null; scope = scope.ParentCore as FrameworkElement)
			if (FrameworkElement.FindNameRealizing(scope, name) is DependencyObject nearest)
				return nearest;
		foreach (var window in WindowRegistry.Live())
			if (window.Content is { } content && FrameworkElement.FindNameRealizing(content, name) is DependencyObject found)
				return found;
		return null;
	}

	public void Tick(TimeSpan delta)
	{
		if (_paused || State == ClockState.Stopped || State == ClockState.Filling)
			return;
		Elapsed += delta;
		Apply();
	}

	public void Pause() => _paused = true;

	public void Resume() => _paused = false;

	public void Seek(TimeSpan offset)
	{
		Elapsed = offset < TimeSpan.Zero ? TimeSpan.Zero : offset;
		// Seeking a filling storyboard back inside its active period resumes it.
		if (State == ClockState.Filling && _completed && !_storyboard.Map(Elapsed).IsDone)
		{
			_completed = false;
			State = ClockState.Active;
			AnimationClock.Add(this);
		}
		Apply();
	}

	public void SkipToFill()
	{
		var end = _storyboard.EndTime();
		if (end != null)
			Seek(end.Value);
	}

	void Apply()
	{
		var position = _storyboard.Map(Elapsed);
		if (position.IsBefore)
			return;
		foreach (var slot in _slots)
			ApplySlot(slot, position.Local);
		foreach (var effect in _effects)
			effect.Apply(position.Local);
		if (position.IsDone && !_completed)
			Complete();
	}

	void ApplySlot(Slot slot, TimeSpan storyboardTime)
	{
		// The animation's own time is relative to the storyboards it sits in.
		var time = storyboardTime;
		var leaf = slot.Leaf;
		var position = leaf.Map(time);
		if (position.IsBefore)
		{
			slot.Path.Owner.ClearOverlayValue(slot.Path.Property, leaf);
			return;
		}
		if (position.IsDone && leaf.FillBehavior == FillBehavior.Stop)
		{
			slot.Path.Owner.ClearOverlayValue(slot.Path.Property, leaf);
			return;
		}
		object? baseValue = slot.Path.Owner.GetBaseValue(slot.Path.Property);
		if (slot.Path.Wrap != null)
			baseValue = (baseValue as SolidColorBrush)?.Color;
		object? value = leaf.Evaluate(position.Local, leaf.IterationDuration, baseValue);
		if (slot.Path.Wrap != null)
			value = slot.Path.Wrap(value);
		try
		{
			value = BindingPath.Coerce(slot.Path.Property.PropertyType, value);
			slot.Path.Owner.SetOverlayValue(slot.Path.Property, leaf, value);
		}
		catch (Exception e) when (e is ArgumentException or InvalidCastException or FormatException)
		{
			Debug.WriteLine("Storyboard: cannot animate " + slot.Path.Property + ": " + e.Message);
		}
	}

	void Complete()
	{
		_completed = true;
		AnimationClock.Remove(this);
		if (_storyboard.FillBehavior == FillBehavior.Stop)
		{
			ClearOverlays();
			State = ClockState.Stopped;
			_storyboard.RunFinished(this);
		}
		else
			State = ClockState.Filling;
		_storyboard.RaiseCompleted();
	}

	void ClearOverlays()
	{
		foreach (var slot in _slots)
			slot.Path.Owner.ClearOverlayValue(slot.Path.Property, slot.Leaf);
		foreach (var effect in _effects)
			effect.Clear();
	}

	public void Stop()
	{
		AnimationClock.Remove(this);
		ClearOverlays();
		State = ClockState.Stopped;
	}
}

/// <summary>Drives the running storyboards from a dispatcher timer, or by hand in tests.</summary>
static class AnimationClock
{
	static readonly List<StoryboardRun> _active = new List<StoryboardRun>();
	static readonly Stopwatch _watch = new Stopwatch();
	static DispatcherTimer? _timer;
	static TimeSpan _last;

	/// <summary>Tests turn the timer off and advance time with <see cref="Advance"/>.</summary>
	public static bool Manual { get; set; }

	public static void Add(StoryboardRun run)
	{
		if (!_active.Contains(run))
			_active.Add(run);
		if (Manual || _timer != null)
			return;
		_watch.Restart();
		_last = TimeSpan.Zero;
		_timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
		_timer.Tick += (s, e) =>
		{
			var now = _watch.Elapsed;
			var delta = now - _last;
			_last = now;
			Advance(delta);
		};
		_timer.Start();
	}

	public static void Remove(StoryboardRun run)
	{
		_active.Remove(run);
		if (_active.Count == 0 && _timer != null)
		{
			_timer.Stop();
			_timer = null;
		}
	}

	public static void Advance(TimeSpan delta)
	{
		foreach (var run in _active.ToArray())
			run.Tick(delta);
		if (Manual)
			global::Microsoft.UI.Composition.CompositionClock.Advance(delta);
	}
}
