using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Navigation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>
/// Plays the theme transitions of an element, a panel or a content host with the theme animations: an element that
/// enters (a child added to a loaded panel, an element with <c>Transitions</c> that loads, replaced content, a page
/// of a navigation), a child that layout moved, and a child that is removed. Each animation runs in its own storyboard
/// that ends with the effect taken away, so the element is left as it was.
/// </summary>
static class ThemeTransitionPlayer
{
	sealed class Ghost
	{
		public Panel Panel = null!;
		public Storyboard Board = null!;
		public bool HitTest;
	}

	static readonly ConditionalWeakTable<Panel, List<UIElement>> _ghosts =
		new ConditionalWeakTable<Panel, List<UIElement>>();

	static readonly ConditionalWeakTable<UIElement, Ghost> _ghostOf = new ConditionalWeakTable<UIElement, Ghost>();

	static readonly ConditionalWeakTable<UIElement, object> _watched = new ConditionalWeakTable<UIElement, object>();

	/// <summary>The info and mode of the navigation whose page is about to become the content of a Frame.</summary>
	public static (NavigationTransitionInfo Info, NavigationMode Mode)? PendingNavigation { get; set; }

	/// <summary>The distance an entrance slides over.</summary>
	const double EntranceOffset = 140;

	/// <summary>The transitions that apply to the children of a panel: its own, else those of the items control it hosts.</summary>
	static TransitionCollection? Effective(Panel panel)
	{
		if (panel.ChildrenTransitions is { Count: > 0 } own)
			return own;
		return ItemsControl.GetItemsOwner(panel)?.ItemContainerTransitions is { Count: > 0 } items ? items : null;
	}

	static bool HasMoves(TransitionCollection? list)
	{
		if (list == null)
			return false;
		foreach (var t in list)
			if (t is RepositionThemeTransition or ReorderThemeTransition or AddDeleteThemeTransition)
				return true;
		return false;
	}

	/// <summary>Runs the animations on the element in one storyboard that leaves nothing behind when it ends.</summary>
	static Storyboard Play(UIElement target, bool holdEnd, params Timeline[] animations)
	{
		var board = new Storyboard { FillBehavior = holdEnd ? FillBehavior.HoldEnd : FillBehavior.Stop };
		foreach (var animation in animations)
		{
			Storyboard.SetTarget(animation, target);
			animation.FillBehavior = holdEnd ? FillBehavior.HoldEnd : FillBehavior.Stop;
			board.Children.Add(animation);
		}
		board.Begin();
		return board;
	}

	static void WhenLoaded(UIElement element, Action action)
	{
		if (element.Peer.IsLoaded)
		{
			action();
			return;
		}
		Wpf.RoutedEventHandler? handler = null;
		handler = (s, e) =>
		{
			element.Peer.Loaded -= handler;
			action();
		};
		element.Peer.Loaded += handler;
	}

	static void WhenSized(UIElement element, Action action)
	{
		if (element.Peer.ActualWidth > 0 || element.Peer.ActualHeight > 0)
		{
			action();
			return;
		}
		Wpf.SizeChangedEventHandler? handler = null;
		handler = (s, e) =>
		{
			element.Peer.SizeChanged -= handler;
			action();
		};
		element.Peer.SizeChanged += handler;
	}

	/// <summary>The animations a transition plays when the element enters; <paramref name="entrance"/> allows EntranceThemeTransition.</summary>
	static Timeline? EnterAnimation(Transition transition, UIElement element, bool entrance, bool all,
		TimeSpan delay = default)
	{
		switch (transition)
		{
			case EntranceThemeTransition e when entrance:
				return new PopInThemeAnimation
				{
					FromHorizontalOffset = e.FromHorizontalOffset, FromVerticalOffset = e.FromVerticalOffset,
					Duration = new Duration(ThemeCurves.Ms(400)),
					BeginTime = delay > TimeSpan.Zero && e.IsStaggeringEnabled ? delay : (TimeSpan?)null,
					HoldStartBeforeBegin = delay > TimeSpan.Zero && e.IsStaggeringEnabled,
				};
			case ContentThemeTransition c when all:
				return new PopInThemeAnimation
				{
					FromHorizontalOffset = c.HorizontalOffset, FromVerticalOffset = c.VerticalOffset,
				};
			case AddDeleteThemeTransition when all:
				return new FadeInThemeAnimation();
			case PopupThemeTransition p when all:
				return new PopInThemeAnimation
				{
					FromHorizontalOffset = p.FromHorizontalOffset, FromVerticalOffset = p.FromVerticalOffset,
				};
			case EdgeUIThemeTransition ui when all:
				return EdgeAnimation(ui.Edge, element, entering: true);
			case PaneThemeTransition pane when all:
				return EdgeAnimation(pane.Edge, element, entering: true);
			default:
				return null;
		}
	}

	static Vector2 EdgeVector(EdgeTransitionLocation edge, UIElement element)
	{
		double w = (element as FrameworkElement)?.ActualWidth ?? 0;
		double h = (element as FrameworkElement)?.ActualHeight ?? 0;
		return edge switch
		{
			EdgeTransitionLocation.Left => new Vector2((float)-w, 0),
			EdgeTransitionLocation.Top => new Vector2(0, (float)-h),
			EdgeTransitionLocation.Right => new Vector2((float)w, 0),
			_ => new Vector2(0, (float)h),
		};
	}

	static Timeline EdgeAnimation(EdgeTransitionLocation edge, UIElement element, bool entering)
	{
		var v = EdgeVector(edge, element);
		return entering
			? new PopInThemeAnimation { FromHorizontalOffset = v.X, FromVerticalOffset = v.Y }
			: new SwipeHintThemeAnimation { ToHorizontalOffset = v.X, ToVerticalOffset = v.Y };
	}

	static bool NeedsSize(TransitionCollection list)
	{
		foreach (var t in list)
			if (t is EdgeUIThemeTransition or PaneThemeTransition)
				return true;
		return false;
	}

	/// <summary>Plays the enter transitions of <paramref name="list"/> on the element (after it is loaded, and sized when an edge needs it).</summary>
	static void PlayEnter(UIElement element, TransitionCollection list, bool entrance, bool all,
		TimeSpan delay = default)
	{
		Action play = () =>
		{
			var animations = new List<Timeline>();
			foreach (var transition in list)
			{
				var animation = EnterAnimation(transition, element, entrance, all, delay);
				if (animation != null)
					animations.Add(animation);
			}
			if (animations.Count > 0)
				Play(element, holdEnd: false, animations.ToArray());
		};
		if (all && NeedsSize(list))
			WhenSized(element, play);
		else
			play();
	}

	/// <summary>The enter transitions of an element's own <c>Transitions</c>, once it loaded (EntranceThemeTransition is played elsewhere).</summary>
	public static void PlayElementEnter(UIElement element, TransitionCollection? list)
	{
		if (list != null && list.Count > 0)
			PlayEnter(element, list, entrance: false, all: true);
	}

	/// <summary>The element's <c>Transitions</c> changed: it follows layout moves when they ask for it.</summary>
	public static void OnElementTransitionsChanged(UIElement element)
	{
		if (HasMoves(element.Transitions))
			WatchMoves(element);
	}

	/// <summary>A child entered a panel (its children are moved by layout and enter animated when the panel asks for it).</summary>
	public static void OnChildInserted(Panel panel, UIElement child)
	{
		var list = Effective(panel);
		if (list == null)
			return;
		if (HasMoves(list))
			WatchMoves(child);
		bool panelLoaded = panel.Peer.IsLoaded;
		var delay = StaggerDelay(panel);
		WhenLoaded(child, () => PlayEnter(child, list, entrance: true, all: panelLoaded, delay));
	}

	/// <summary>The stagger between the entrances of the children a panel receives in one pass.</summary>
	static readonly TimeSpan StaggerStep = ThemeCurves.Ms(83);

	/// <summary>The most children that wait for their turn; later ones enter with the last.</summary>
	const int StaggerLimit = 10;

	sealed class Batch
	{
		public int Count;
	}

	static readonly ConditionalWeakTable<Panel, Batch> _batches = new ConditionalWeakTable<Panel, Batch>();

	/// <summary>The delay of the next child that enters the panel: its position among the children added in this pass.</summary>
	static TimeSpan StaggerDelay(Panel panel)
	{
		var batch = _batches.GetOrCreateValue(panel);
		int index = Math.Min(batch.Count++, StaggerLimit);
		if (batch.Count == 1)
			panel.Peer.Dispatcher.BeginInvoke(new Action(() => batch.Count = 0),
				Wpf.Threading.DispatcherPriority.Background);
		return TimeSpan.FromTicks(StaggerStep.Ticks * index);
	}

	static void WatchMoves(UIElement element)
	{
		if (_watched.TryGetValue(element, out _))
			return;
		_watched.Add(element, new object());
		ElementCompositionPreview.ElementVisualOf(element).LayoutMoved += delta => OnMoved(element, delta);
	}


	static void OnMoved(UIElement element, Vector3 delta)
	{
		if (Math.Abs(delta.X) < 0.5 && Math.Abs(delta.Y) < 0.5)
			return;
		var parent = (element as FrameworkElement)?.Parent as Panel;
		if (!HasMoves(element.Transitions) && !HasMoves(parent == null ? null : Effective(parent)))
			return;
		Play(element, holdEnd: false, new RepositionThemeAnimation
		{
			FromHorizontalOffset = -delta.X, FromVerticalOffset = -delta.Y,
		});
	}

	/// <summary>
	/// A child is being removed from a panel that animates removals: it stays in the peer panel (the layout keeps its
	/// space and it takes no input) while it leaves, then <see cref="FinishGhost"/> removes it. False: remove it at once.
	/// </summary>
	public static bool TryDeferRemoval(Panel panel, UIElement child)
	{
		var list = Effective(panel);
		if (list == null || !panel.Peer.IsLoaded || !child.Peer.IsLoaded || _ghostOf.TryGetValue(child, out _))
			return false;
		var exits = new List<Timeline>();
		foreach (var transition in list)
		{
			switch (transition)
			{
				case AddDeleteThemeTransition:
					exits.Add(new FadeOutThemeAnimation());
					break;
				case EdgeUIThemeTransition ui:
					exits.Add(EdgeAnimation(ui.Edge, child, entering: false));
					exits.Add(new FadeOutThemeAnimation());
					break;
				case PaneThemeTransition pane:
					exits.Add(EdgeAnimation(pane.Edge, child, entering: false));
					exits.Add(new FadeOutThemeAnimation());
					break;
			}
		}
		if (exits.Count == 0)
			return false;
		var ghost = new Ghost { Panel = panel, HitTest = child.Peer.IsHitTestVisible };
		child.Peer.IsHitTestVisible = false;
		_ghosts.GetOrCreateValue(panel).Add(child);
		_ghostOf.Add(child, ghost);
		ghost.Board = Play(child, holdEnd: true, exits.ToArray());
		ghost.Board.Completed += (s, e) => FinishGhost(child);
		return true;
	}

	/// <summary>Takes a removed child that was left in its panel for its exit animation out of the peer panel.</summary>
	static void FinishGhost(UIElement child)
	{
		if (!_ghostOf.TryGetValue(child, out var ghost))
			return;
		_ghostOf.Remove(child);
		if (_ghosts.TryGetValue(ghost.Panel, out var list))
			list.Remove(child);
		var peers = ((WpfC.Panel)ghost.Panel.Peer).Children;
		if (peers.Contains(child.Peer))
			peers.Remove(child.Peer);
		child.Peer.IsHitTestVisible = ghost.HitTest;
		ghost.Board.Stop();
	}

	/// <summary>A child that is added while it is still leaving a panel is taken out of that panel first.</summary>
	public static void FlushGhost(UIElement? child)
	{
		if (child != null && _ghostOf.TryGetValue(child, out _))
			FinishGhost(child);
	}

	/// <summary>The index in the peer panel for the model index of a child, which skips the children still leaving.</summary>
	public static int PeerIndex(Panel panel, int modelIndex)
	{
		if (!_ghosts.TryGetValue(panel, out var ghosts) || ghosts.Count == 0)
			return modelIndex;
		var peers = ((WpfC.Panel)panel.Peer).Children;
		int real = 0;
		for (int i = 0; i < peers.Count; i++)
		{
			if (UIElement.OwnerOf(peers[i]) is { } owner && ghosts.Contains(owner))
				continue;
			if (real == modelIndex)
				return i;
			real++;
		}
		return peers.Count;
	}

	/// <summary>The child of a host that has no content property (a Border) was set: it enters animated.</summary>
	public static void OnChildSet(FrameworkElement host, UIElement? child, TransitionCollection? list)
	{
		if (child == null || list == null || list.Count == 0 || !host.Peer.IsLoaded)
			return;
		WhenLoaded(child, () =>
		{
			var animations = new List<Timeline>();
			foreach (var transition in list)
				if (EnterAnimation(transition, child, entrance: true, all: true) is { } animation)
					animations.Add(animation);
			if (animations.Count > 0)
				Play(child, holdEnd: false, animations.ToArray());
		});
	}

	/// <summary>The content of a ContentControl or ContentPresenter changed: the new content element enters animated.</summary>
	public static void OnContentChanged(FrameworkElement host, TransitionCollection? list)
	{
		var navigation = PendingNavigation;
		PendingNavigation = null;
		if (list == null || list.Count == 0 || !host.Peer.IsLoaded)
			return;
		if ((host.Peer as WpfC.ContentControl)?.Content is not Wpf.DependencyObject peer
			|| UIElement.OwnerOf(peer) is not { } content)
			return;
		WhenLoaded(content, () =>
		{
			var animations = new List<Timeline>();
			foreach (var transition in list)
			{
				var animation = transition is NavigationThemeTransition nav
					? NavigationAnimation(nav, navigation, content)
					: EnterAnimation(transition, content, entrance: true, all: true);
				if (animation != null)
					animations.Add(animation);
			}
			if (animations.Count > 0)
				Play(content, holdEnd: false, animations.ToArray());
		});
	}

	static Timeline? NavigationAnimation(NavigationThemeTransition transition,
		(NavigationTransitionInfo Info, NavigationMode Mode)? navigation, UIElement page)
	{
		var info = navigation?.Info ?? transition.DefaultNavigationTransitionInfo;
		var mode = navigation?.Mode ?? NavigationMode.New;
		switch (info)
		{
			case SuppressNavigationTransitionInfo:
				return null;
			case DrillInNavigationTransitionInfo:
				return mode == NavigationMode.Back
					? new DrillOutThemeAnimation { EntranceTarget = page }
					: new DrillInThemeAnimation { EntranceTarget = page };
			case SlideNavigationTransitionInfo slide:
				var from = slide.Effect switch
				{
					SlideNavigationTransitionEffect.FromLeft => new Vector2((float)-EntranceOffset, 0),
					SlideNavigationTransitionEffect.FromRight => new Vector2((float)EntranceOffset, 0),
					_ => new Vector2(0, (float)EntranceOffset),
				};
				return new PopInThemeAnimation
				{
					FromHorizontalOffset = from.X, FromVerticalOffset = from.Y,
					Duration = new Duration(ThemeCurves.Ms(400)),
				};
			default:
				return new PopInThemeAnimation
				{
					FromVerticalOffset = EntranceOffset, Duration = new Duration(ThemeCurves.Ms(400)),
				};
		}
	}
}
