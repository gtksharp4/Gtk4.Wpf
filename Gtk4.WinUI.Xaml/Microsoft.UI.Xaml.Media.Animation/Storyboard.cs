using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>
/// A container of animations that starts, stops and completes together. Each animation names its target by
/// <see cref="TargetNameProperty"/> (an element of the name scope the storyboard runs in) or by
/// <see cref="SetTarget"/>, and its property by <see cref="TargetPropertyProperty"/>. While it runs, an animation
/// holds its property in the animation overlay of the property store, above local values.
/// </summary>
[Markup.ContentProperty(Name = "Children")]
public sealed partial class Storyboard : Timeline
{
	static readonly ConditionalWeakTable<Timeline, DependencyObject> _targets =
		new ConditionalWeakTable<Timeline, DependencyObject>();

	StoryboardRun? _run;

	public Storyboard()
	{
	}

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.RegisterAttached(
		"TargetName", typeof(string), typeof(Storyboard), new PropertyMetadata(null!));

	public static DependencyProperty TargetPropertyProperty { get; } = DependencyProperty.RegisterAttached(
		"TargetProperty", typeof(string), typeof(Storyboard), new PropertyMetadata(null!));

	public TimelineCollection Children { get; } = new TimelineCollection();

	/// <summary>The element whose name scope resolves <c>TargetName</c> (the template root of a visual state).</summary>
	internal FrameworkElement? NameScopeRoot { get; set; }

	/// <summary>The element a trigger started from: names are looked up in it, then in each ancestor.</summary>
	internal FrameworkElement? NameScopeStart { get; set; }

	public static string GetTargetName(Timeline element) => (string)Check(element).GetValue(TargetNameProperty);

	public static void SetTargetName(Timeline element, string name) => Check(element).SetValue(TargetNameProperty, name);

	public static string GetTargetProperty(Timeline element) => (string)Check(element).GetValue(TargetPropertyProperty);

	public static void SetTargetProperty(Timeline element, string path) =>
		Check(element).SetValue(TargetPropertyProperty, path);

	public static void SetTarget(Timeline timeline, DependencyObject target)
	{
		Check(timeline);
		_targets.Remove(timeline);
		if (target != null)
			_targets.Add(timeline, target);
	}

	static Timeline Check(Timeline element) => element ?? throw new ArgumentNullException(nameof(element));

	internal static DependencyObject? TargetObjectOf(Timeline timeline) =>
		_targets.TryGetValue(timeline, out var target) ? target : null;

	internal override TimeSpan AutomaticDuration
	{
		get
		{
			var end = TimeSpan.Zero;
			foreach (var child in Children)
			{
				var e = child.EndTime();
				if (e == null)
					return TimeSpan.MaxValue;
				if (e.Value > end)
					end = e.Value;
			}
			return end;
		}
	}

	public void Begin()
	{
		Stop();
		_run = new StoryboardRun(this);
		_run.Start();
	}

	public void Stop()
	{
		var run = _run;
		_run = null;
		run?.Stop();
	}

	public void Pause() => _run?.Pause();

	public void Resume() => _run?.Resume();

	public void Seek(TimeSpan offset) => _run?.Seek(offset);

	public void SeekAlignedToLastTick(TimeSpan offset) => Seek(offset);

	public void SkipToFill() => _run?.SkipToFill();

	public ClockState GetCurrentState() => _run?.State ?? ClockState.Stopped;

	public TimeSpan GetCurrentTime() => _run?.Elapsed ?? TimeSpan.Zero;

	internal void RunFinished(StoryboardRun run)
	{
		if (ReferenceEquals(_run, run) && run.State == ClockState.Stopped)
			_run = null;
	}

	internal IEnumerable<Timeline> Leaves()
	{
		foreach (var child in Children)
		{
			if (child is Storyboard nested)
			{
				foreach (var leaf in nested.Leaves())
					yield return leaf;
			}
			else if (child.IsLeaf || child.IsThemeAnimation)
				yield return child;
		}
	}
}
