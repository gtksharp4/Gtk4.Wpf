using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Keeps the state triggers of the visual state groups on one root element evaluated: the root of a control's
/// template, the content of a UserControl or Page, or the content element of a window. It attaches when the load
/// target loads, follows the size of the window the root sits in (adaptive triggers), and lets go on unload so a
/// removed element is not kept alive by the window.
/// </summary>
sealed class StateTriggerHost
{
	static readonly ConditionalWeakTable<FrameworkElement, StateTriggerHost> _hosts =
		new ConditionalWeakTable<FrameworkElement, StateTriggerHost>();

	readonly FrameworkElement _loadTarget;
	readonly Control? _owner;
	readonly Func<FrameworkElement?> _rootOf;
	readonly List<StateTriggerBase> _subscribed = new List<StateTriggerBase>();
	Action? _detachWindow;

	StateTriggerHost(FrameworkElement loadTarget, Control? owner, Func<FrameworkElement?> rootOf)
	{
		_loadTarget = loadTarget;
		_owner = owner;
		_rootOf = rootOf;
	}

	/// <summary>
	/// Makes sure <paramref name="loadTarget"/> has a host, and (re)attaches it to the groups its root has now.
	/// <paramref name="owner"/> is the control the states belong to, null for a plain element in a window.
	/// </summary>
	public static void Hook(FrameworkElement loadTarget, Control? owner, Func<FrameworkElement?> rootOf)
	{
		if (!_hosts.TryGetValue(loadTarget, out var host))
		{
			host = new StateTriggerHost(loadTarget, owner, rootOf);
			_hosts.Add(loadTarget, host);
			loadTarget.Loaded += (s, e) => host.Attach();
			loadTarget.Unloaded += (s, e) => host.Detach();
		}
		host.Attach();
	}

	public static void Release(FrameworkElement loadTarget)
	{
		if (_hosts.TryGetValue(loadTarget, out var host))
			host.Detach();
	}

	void Attach()
	{
		Detach();
		var root = _rootOf();
		var groups = VisualStateManager.GroupsOf(root);
		if (groups == null || groups.Count == 0)
			return;
		foreach (var trigger in groups.SelectMany(g => g.States).SelectMany(s => s.StateTriggers))
		{
			trigger.ActiveChanged += Reevaluate;
			_subscribed.Add(trigger);
		}
		var window = FindWindow();
		if (window != null)
		{
#if GTK4_UWP
			WindowSizeChangedEventHandler handler =
#else
			global::Windows.Foundation.TypedEventHandler<object, WindowSizeChangedEventArgs> handler =
#endif
				(s, e) => PushWindowSize(e.Size.Width, e.Size.Height);
			window.SizeChanged += handler;
			_detachWindow = () => window.SizeChanged -= handler;
			PushWindowSize(window.Bounds.Width, window.Bounds.Height);
		}
		Reevaluate();
	}

	void Detach()
	{
		_detachWindow?.Invoke();
		_detachWindow = null;
		foreach (var trigger in _subscribed)
			trigger.ActiveChanged -= Reevaluate;
		_subscribed.Clear();
	}

	void PushWindowSize(double width, double height)
	{
		foreach (var trigger in _subscribed.OfType<AdaptiveTrigger>())
			trigger.SetWindowSize(width, height);
	}

	void Reevaluate()
	{
		var root = _rootOf();
		foreach (var group in VisualStateManager.GroupsOf(root) ?? new List<VisualStateGroup>())
		{
			var picked = group.PickTriggered();
			if (picked != null && !ReferenceEquals(picked, group.CurrentState))
				VisualStateManager.GoToState(root, _owner, picked.Name, true);
		}
	}

	Window? FindWindow()
	{
		DependencyObject top = _loadTarget;
		while (top is FrameworkElement fe && fe.ParentCore != null)
			top = fe.ParentCore;
		return WindowRegistry.Live().FirstOrDefault(w => ReferenceEquals(w.Content, top));
	}
}
