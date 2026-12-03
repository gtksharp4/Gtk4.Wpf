using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml;

public delegate void VisualStateChangedEventHandler(object sender, VisualStateChangedEventArgs e);

public sealed class VisualStateChangedEventArgs
{
	public VisualStateChangedEventArgs()
	{
	}

	public Control Control { get; set; } = null!;

	public VisualState NewState { get; set; } = null!;

	public VisualState OldState { get; set; } = null!;
}

public class StateTriggerBase : DependencyObject
{
	bool _active;

	protected StateTriggerBase()
	{
	}

	/// <summary>Raised with the new activity; the group that owns the trigger listens.</summary>
	internal event Action? ActiveChanged;

	internal bool Active => _active;

	protected void SetActive(bool IsActive)
	{
		if (_active == IsActive)
			return;
		_active = IsActive;
		ActiveChanged?.Invoke();
	}
}

/// <summary>Active while <see cref="IsActive"/> is true (usually through a binding).</summary>
public sealed class StateTrigger : StateTriggerBase
{
	public StateTrigger()
	{
	}

	public static DependencyProperty IsActiveProperty { get; } = DependencyProperty.Register(
		nameof(IsActive), typeof(bool), typeof(StateTrigger), new PropertyMetadata(false, OnIsActiveChanged));

	public bool IsActive
	{
		get => (bool)GetValue(IsActiveProperty);
		set => SetValue(IsActiveProperty, value);
	}

	static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((StateTrigger)d).SetActive((bool)e.NewValue);
}

/// <summary>Active while the window is at least <see cref="MinWindowWidth"/> by <see cref="MinWindowHeight"/>.</summary>
public class AdaptiveTrigger : StateTriggerBase
{
	public AdaptiveTrigger()
	{
	}

	public static DependencyProperty MinWindowHeightProperty { get; } = DependencyProperty.Register(
		nameof(MinWindowHeight), typeof(double), typeof(AdaptiveTrigger), new PropertyMetadata(0.0, OnChanged));

	public static DependencyProperty MinWindowWidthProperty { get; } = DependencyProperty.Register(
		nameof(MinWindowWidth), typeof(double), typeof(AdaptiveTrigger), new PropertyMetadata(0.0, OnChanged));

	double _width = double.NaN;
	double _height = double.NaN;

	public double MinWindowHeight
	{
		get => (double)GetValue(MinWindowHeightProperty);
		set => SetValue(MinWindowHeightProperty, value);
	}

	public double MinWindowWidth
	{
		get => (double)GetValue(MinWindowWidthProperty);
		set => SetValue(MinWindowWidthProperty, value);
	}

	static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((AdaptiveTrigger)d).Evaluate();

	/// <summary>Takes the size of the window the trigger's state group belongs to.</summary>
	internal void SetWindowSize(double width, double height)
	{
		_width = width;
		_height = height;
		Evaluate();
	}

	void Evaluate()
	{
		if (double.IsNaN(_width))
			return;
		SetActive(_width >= MinWindowWidth && _height >= MinWindowHeight);
	}
}

[Markup.ContentProperty(Name = "Storyboard")]
public sealed class VisualState : DependencyObject
{
	readonly List<(DependencyObject Owner, DependencyProperty Property)> _held =
		new List<(DependencyObject, DependencyProperty)>();
	Storyboard? _running;

	public VisualState()
	{
	}

	public string Name => NameCore;

	internal string NameCore { get; set; } = string.Empty;

	public SetterBaseCollection Setters { get; } = new SetterBaseCollection();

	public IList<StateTriggerBase> StateTriggers { get; } = new List<StateTriggerBase>();

	public Storyboard Storyboard { get; set; } = null!;

	/// <summary>Puts the setters in the animation overlay and starts the storyboard, resolving names inside <paramref name="root"/>.</summary>
	internal void Activate(FrameworkElement root, bool startStoryboard = true)
	{
		Deactivate();
		foreach (var item in Setters)
		{
			if (item is not Setter setter)
				continue;
			var slot = ResolveTarget(setter, root);
			if (slot == null)
				continue;
			try
			{
				object raw = setter.Value is ThemeRef themed ? themed.Resolve(root)! : setter.Value;
				object? value = BindingPath.Coerce(slot.Property.PropertyType, slot.Wrap?.Invoke(raw) ?? raw);
				object? before = slot.Owner.GetValue(slot.Property);
				slot.Owner.SetOverlayValue(slot.Property, setter, value);
				_held.Add((slot.Owner, slot.Property));
				_heldBefore.Add(before);
				_heldKeys.Add(setter);
			}
			catch (Exception e) when (e is ArgumentException or InvalidCastException or FormatException)
			{
				System.Diagnostics.Debug.WriteLine("VisualState " + Name + ": cannot set " + slot.Property + ": " + e.Message);
			}
		}
		if (startStoryboard)
			StartStoryboard(root);
	}

	/// <summary>Resolves the held setters whose value is a <see cref="ThemeRef"/> again (a theme change), leaving the rest.</summary>
	internal void ReresolveThemeRefs(FrameworkElement root)
	{
		foreach (var item in Setters)
		{
			if (item is not Setter { Value: ThemeRef themed } setter || !_heldKeys.Contains(setter)
				|| ResolveTarget(setter, root) is not { } slot)
				continue;
			try
			{
				object raw = themed.Resolve(root)!;
				slot.Owner.SetOverlayValue(slot.Property, setter,
					BindingPath.Coerce(slot.Property.PropertyType, slot.Wrap?.Invoke(raw) ?? raw));
			}
			catch (Exception e) when (e is ArgumentException or InvalidCastException or FormatException)
			{
				System.Diagnostics.Debug.WriteLine(
					"VisualState " + Name + ": cannot set " + slot.Property + ": " + e.Message);
			}
		}
	}

	/// <summary>Starts the state's storyboard; split from Activate so a transition can run first.</summary>
	internal void StartStoryboard(FrameworkElement root)
	{
		if (Storyboard == null)
			return;
		Storyboard.NameScopeRoot = root;
		Storyboard.Begin();
		_running = Storyboard;
	}

	readonly List<Setter> _heldKeys = new List<Setter>();
	readonly List<object?> _heldBefore = new List<object?>();

	/// <summary>What the setters hold, with the value each property had before the state set it.</summary>
	internal IEnumerable<(DependencyObject Owner, DependencyProperty Property, object? Before)> HeldSlots
	{
		get
		{
			for (int i = 0; i < _held.Count; i++)
				yield return (_held[i].Owner, _held[i].Property, _heldBefore[i]);
		}
	}

	internal void Deactivate()
	{
		_running?.Stop();
		_running = null;
		for (int i = 0; i < _held.Count; i++)
			_held[i].Owner.ClearOverlayValue(_held[i].Property, _heldKeys[i]);
		_held.Clear();
		_heldKeys.Clear();
		_heldBefore.Clear();
	}

	static PropertyPathResolver? ResolveTarget(Setter setter, FrameworkElement root)
	{
		var target = setter.Target;
		if (target == null)
			return null;
		if (target.Target is DependencyObject explicitTarget && target.Resolved != null)
			return PropertyPathResolver.Resolve(explicitTarget, target.Resolved.Name);
		string text = target.Path?.Path ?? string.Empty;
		if (target.Target is DependencyObject obj)
			return PropertyPathResolver.Resolve(obj, text);
		if (!PropertyPathResolver.SplitTarget(text, out var name, out var path))
			return null;
		return FrameworkElement.FindNameIn(root, name) is DependencyObject element
			? PropertyPathResolver.Resolve(element, path) : null;
	}
}

[Markup.ContentProperty(Name = "States")]
public sealed class VisualStateGroup : DependencyObject
{
	VisualStateChangedEventHandler? _changing;
	VisualStateChangedEventHandler? _changed;

	public VisualStateGroup()
	{
	}

	public string Name => NameCore;

	internal string NameCore { get; set; } = string.Empty;

	public IList<VisualState> States { get; } = new List<VisualState>();

	public IList<VisualTransition> Transitions { get; } = new List<VisualTransition>();

	/// <summary>The transition storyboards of this group that are still playing.</summary>
	internal List<Storyboard>? RunningTransitions { get; set; }

	internal void StopTransitions()
	{
		var boards = RunningTransitions;
		RunningTransitions = null;
		if (boards != null)
			foreach (var board in boards)
				board.Stop();
	}

	/// <summary>True while a transition of this group is playing.</summary>
	internal bool IsTransitioning => RunningTransitions is { Count: > 0 };

	public VisualState CurrentState { get; internal set; } = null!;

	public event VisualStateChangedEventHandler CurrentStateChanged
	{
		add => _changed += value;
		remove => _changed -= value;
	}

	public event VisualStateChangedEventHandler CurrentStateChanging
	{
		add => _changing += value;
		remove => _changing -= value;
	}

	internal void RaiseChanging(object sender, VisualStateChangedEventArgs e) => _changing?.Invoke(sender, e);

	internal void RaiseChanged(object sender, VisualStateChangedEventArgs e) => _changed?.Invoke(sender, e);

	internal VisualTransition? FindTransition(string? from, string to)
	{
		VisualTransition? best = null;
		int bestScore = -1;
		foreach (var t in Transitions)
		{
			bool fromOk = string.IsNullOrEmpty(t.From) || t.From == from;
			bool toOk = string.IsNullOrEmpty(t.To) || t.To == to;
			if (!fromOk || !toOk)
				continue;
			int score = (string.IsNullOrEmpty(t.From) ? 0 : 1) + (string.IsNullOrEmpty(t.To) ? 0 : 1);
			if (score > bestScore)
			{
				best = t;
				bestScore = score;
			}
		}
		return best;
	}

	/// <summary>The state whose triggers are active: the largest adaptive size, then the first declared.</summary>
	internal VisualState? PickTriggered()
	{
		VisualState? best = null;
		double bestWidth = -1, bestHeight = -1;
		foreach (var state in States)
		{
			if (state.StateTriggers.Count == 0 || !state.StateTriggers.Any(t => t.Active))
				continue;
			double width = state.StateTriggers.OfType<AdaptiveTrigger>().Where(t => t.Active)
				.Select(t => t.MinWindowWidth).DefaultIfEmpty(0).Max();
			double height = state.StateTriggers.OfType<AdaptiveTrigger>().Where(t => t.Active)
				.Select(t => t.MinWindowHeight).DefaultIfEmpty(0).Max();
			if (best == null || width > bestWidth || (width == bestWidth && height > bestHeight))
			{
				best = state;
				bestWidth = width;
				bestHeight = height;
			}
		}
		return best;
	}
}

[Markup.ContentProperty(Name = "Storyboard")]
public class VisualTransition : DependencyObject
{
	public VisualTransition()
	{
	}

	public string From { get; set; } = null!;

	public string To { get; set; } = null!;

	public Duration GeneratedDuration { get; set; } = new Duration(TimeSpan.Zero);

	public EasingFunctionBase GeneratedEasingFunction { get; set; } = null!;

	public Storyboard Storyboard { get; set; } = null!;
}

/// <summary>
/// Moves a control between the visual states its template declares, and holds the visual state groups of an element.
/// The default <see cref="GoToStateCore"/> plays the transition, applies the setters of the new state and starts its
/// storyboard; a <see cref="CustomVisualStateManager"/> on the template root derives from this class and overrides it.
/// </summary>
public class VisualStateManager : DependencyObject
{
	static readonly ConditionalWeakTable<FrameworkElement, List<VisualStateGroup>> _groups =
		new ConditionalWeakTable<FrameworkElement, List<VisualStateGroup>>();

	static readonly VisualStateManager _default = new VisualStateManager();

	public VisualStateManager()
	{
	}

	public static DependencyProperty CustomVisualStateManagerProperty { get; } = DependencyProperty.RegisterAttached(
		"CustomVisualStateManager", typeof(VisualStateManager), typeof(VisualStateManager),
		new PropertyMetadata(null!));

	public static IList<VisualStateGroup> GetVisualStateGroups(FrameworkElement obj)
	{
		if (obj == null) throw new ArgumentNullException(nameof(obj));
		return _groups.GetOrCreateValue(obj);
	}

	public static VisualStateManager GetCustomVisualStateManager(FrameworkElement obj) =>
		(VisualStateManager)obj.GetValue(CustomVisualStateManagerProperty);

	public static void SetCustomVisualStateManager(FrameworkElement obj, VisualStateManager value) =>
		obj.SetValue(CustomVisualStateManagerProperty, value);

	/// <summary>The groups of the element the control's states live on (the template root, or a user control's content).</summary>
	internal static List<VisualStateGroup>? GroupsOf(FrameworkElement? root) =>
		root != null && _groups.TryGetValue(root, out var list) ? list : null;

	public static bool GoToState(Control control, string stateName, bool useTransitions)
	{
		if (control == null) throw new ArgumentNullException(nameof(control));
		if (stateName == null) throw new ArgumentNullException(nameof(stateName));
		return GoToState(control.VisualStateRoot, control, stateName, useTransitions);
	}

	/// <summary>Moves the groups on <paramref name="root"/>; the control is null for states on a plain element.</summary>
	internal static bool GoToState(FrameworkElement? root, Control? control, string stateName, bool useTransitions)
	{
		var groups = GroupsOf(root);
		if (groups != null)
		{
			foreach (var group in groups)
			{
				var state = group.States.FirstOrDefault(s => s.Name == stateName);
				if (state == null)
					continue;
				var manager = GetCustomVisualStateManager(root!) ?? _default;
				return manager.GoToStateCore(control!, root!, stateName, group, state, useTransitions);
			}
		}
		return control != null && control.GoToElementState(stateName, useTransitions);
	}

	protected void RaiseCurrentStateChanging(
		VisualStateGroup stateGroup, VisualState oldState, VisualState newState, Control control) =>
		stateGroup.RaiseChanging(control, new VisualStateChangedEventArgs
		{
			Control = control, OldState = oldState, NewState = newState,
		});

	protected void RaiseCurrentStateChanged(
		VisualStateGroup stateGroup, VisualState oldState, VisualState newState, Control control) =>
		stateGroup.RaiseChanged(control, new VisualStateChangedEventArgs
		{
			Control = control, OldState = oldState, NewState = newState,
		});

	protected virtual bool GoToStateCore(
		Control control, FrameworkElement templateRoot, string stateName, VisualStateGroup group, VisualState state,
		bool useTransitions)
	{
		if (ReferenceEquals(group.CurrentState, state))
			return true;
		var old = group.CurrentState;
		RaiseCurrentStateChanging(group, old!, state, control);
		var transition = useTransitions ? group.FindTransition(old?.Name, state.Name) : null;
		bool generated = GeneratedTransitions.IsGenerated(transition);
		var plan = generated
			? GeneratedTransitions.Snapshot(old, state, group.RunningTransitions, templateRoot) : null;
		group.StopTransitions();
		old?.Deactivate();
		// The setters apply at once; the state's storyboard and the Changed event wait for the transition to end.
		state.Activate(templateRoot, startStoryboard: !generated && transition?.Storyboard == null);
		group.CurrentState = state;
		var boards = new List<Storyboard>();
		var waiting = new List<Storyboard>();
		if (generated)
		{
			if (GeneratedTransitions.Build(transition!, plan!) is { } animated)
				waiting.Add(animated);
			if (waiting.Count > 0 || transition!.Storyboard != null)
			{
				if (GeneratedTransitions.SwitchAtOnce(state, templateRoot) is { } immediate)
					boards.Add(immediate);
			}
		}
		if (transition?.Storyboard != null)
		{
			transition.Storyboard.NameScopeRoot = templateRoot;
			waiting.Add(transition.Storyboard);
		}
		if (waiting.Count == 0)
		{
			if (generated)
				state.StartStoryboard(templateRoot);
			RaiseCurrentStateChanged(group, old!, state, control);
			return true;
		}
		boards.AddRange(waiting);
		group.RunningTransitions = boards;
		int pending = waiting.Count;
		foreach (var playing in waiting)
		{
			playing.NameScopeRoot = templateRoot;
			EventHandler<object>? done = null;
			done = (s, e) =>
			{
				playing.Completed -= done;
				if (!ReferenceEquals(group.RunningTransitions, boards) || --pending > 0)
					return;
				group.StopTransitions();
				state.StartStoryboard(templateRoot);
				RaiseCurrentStateChanged(group, old!, state, control);
			};
			playing.Completed += done;
		}
		foreach (var board in boards)
			board.Begin();
		return true;
	}
}
