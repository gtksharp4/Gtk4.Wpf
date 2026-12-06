using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Hosts one page at a time with a back and a forward stack. A navigation runs in the WinUI order:
/// Navigating (cancelable), the current page's OnNavigatingFrom (cancelable), the new page is created, the old page's
/// OnNavigatedFrom, the new page becomes Content, its OnNavigatedTo, then Navigated. A cancelled navigation raises
/// NavigationStopped and changes nothing; a page that cannot be created raises NavigationFailed.
/// </summary>
public partial class Frame : ContentControl
{
	readonly NotifyingList<PageStackEntry> _back;
	readonly NotifyingList<PageStackEntry> _forward;
	readonly Dictionary<Type, Page> _pageCache = new Dictionary<Type, Page>();
	PageStackEntry? _currentEntry;
	NavigatedEventHandler? _navigated;
	NavigatingCancelEventHandler? _navigating;
	NavigationFailedEventHandler? _failed;
	NavigationStoppedEventHandler? _stopped;

	public Frame()
	{
		_back = new NotifyingList<PageStackEntry>(UpdateStackProperties);
		_forward = new NotifyingList<PageStackEntry>(UpdateStackProperties);
		// The default style of the real Frame stretches the page to the frame.
		HorizontalContentAlignment = HorizontalAlignment.Stretch;
		VerticalContentAlignment = VerticalAlignment.Stretch;
	}

	public static DependencyProperty SourcePageTypeProperty { get; } = DependencyProperty.Register(
		nameof(SourcePageType), typeof(Type), typeof(Frame), new PropertyMetadata(null!));

	public static DependencyProperty CurrentSourcePageTypeProperty { get; } = DependencyProperty.Register(
		nameof(CurrentSourcePageType), typeof(Type), typeof(Frame), new PropertyMetadata(null!));

	public static DependencyProperty CanGoBackProperty { get; } = DependencyProperty.Register(
		nameof(CanGoBack), typeof(bool), typeof(Frame), new PropertyMetadata(false));

	public static DependencyProperty CanGoForwardProperty { get; } = DependencyProperty.Register(
		nameof(CanGoForward), typeof(bool), typeof(Frame), new PropertyMetadata(false));

	public static DependencyProperty BackStackDepthProperty { get; } = DependencyProperty.Register(
		nameof(BackStackDepth), typeof(int), typeof(Frame), new PropertyMetadata(0));

	public static DependencyProperty BackStackProperty { get; } = DependencyProperty.Register(
		nameof(BackStack), typeof(IList<PageStackEntry>), typeof(Frame), new PropertyMetadata(null!));

	public static DependencyProperty ForwardStackProperty { get; } = DependencyProperty.Register(
		nameof(ForwardStack), typeof(IList<PageStackEntry>), typeof(Frame), new PropertyMetadata(null!));

	public static DependencyProperty CacheSizeProperty { get; } = DependencyProperty.Register(
		nameof(CacheSize), typeof(int), typeof(Frame), new PropertyMetadata(10));

	public static DependencyProperty IsNavigationStackEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsNavigationStackEnabled), typeof(bool), typeof(Frame), new PropertyMetadata(true));

	public bool CanGoBack => _back.Count > 0;

	public bool CanGoForward => _forward.Count > 0;

	public int BackStackDepth => _back.Count;

	public IList<PageStackEntry> BackStack => _back;

	public IList<PageStackEntry> ForwardStack => _forward;

	/// <summary>How many pages with NavigationCacheMode Enabled the frame keeps; Required pages are always kept.</summary>
	public int CacheSize
	{
		get => (int)GetValue(CacheSizeProperty);
		set
		{
			SetValue(CacheSizeProperty, value);
			TrimCache();
		}
	}

	/// <summary>When false the frame keeps no back or forward stack.</summary>
	public bool IsNavigationStackEnabled
	{
		get => (bool)GetValue(IsNavigationStackEnabledProperty);
		set => SetValue(IsNavigationStackEnabledProperty, value);
	}

	public Type SourcePageType
	{
		get => (Type)GetValue(SourcePageTypeProperty);
		set
		{
			SetValue(SourcePageTypeProperty, value);
			if (value != null && !ReferenceEquals(_currentEntry?.SourcePageType, value))
				Navigate(value);
		}
	}

	public Type CurrentSourcePageType => (Type)GetValue(CurrentSourcePageTypeProperty);

	public event NavigatedEventHandler Navigated
	{
		add => _navigated += value;
		remove => _navigated -= value;
	}

	public event NavigatingCancelEventHandler Navigating
	{
		add => _navigating += value;
		remove => _navigating -= value;
	}

	public event NavigationFailedEventHandler NavigationFailed
	{
		add => _failed += value;
		remove => _failed -= value;
	}

	public event NavigationStoppedEventHandler NavigationStopped
	{
		add => _stopped += value;
		remove => _stopped -= value;
	}

	public bool Navigate(Type sourcePageType) => Navigate(sourcePageType, null!, null!);

	public bool Navigate(Type sourcePageType, object parameter) => Navigate(sourcePageType, parameter, null!);

	public bool Navigate(Type sourcePageType, object parameter, NavigationTransitionInfo infoOverride)
	{
		if (sourcePageType == null) throw new ArgumentNullException(nameof(sourcePageType));
		if (!typeof(Page).IsAssignableFrom(sourcePageType))
			throw new ArgumentException("The type must derive from Page.", nameof(sourcePageType));
		return Run(NavigationMode.New, sourcePageType, parameter, infoOverride, null, () =>
		{
			if ((_stackOverride ?? IsNavigationStackEnabled) && _currentEntry != null)
			{
				_back.ReplaceSilently(_back.Append(_currentEntry).ToList());
				_forward.ReplaceSilently(Array.Empty<PageStackEntry>());
			}
			return new PageStackEntry(sourcePageType, parameter, infoOverride);
		});
	}

	public void GoBack() => GoBack(null!);

	public void GoBack(NavigationTransitionInfo transitionInfoOverride)
	{
		if (_back.Count == 0)
			throw new InvalidOperationException("There is no page to go back to.");
		var target = _back[_back.Count - 1];
		Run(NavigationMode.Back, target.SourcePageType, target.Parameter, transitionInfoOverride, target, () =>
		{
			_back.ReplaceSilently(_back.Take(_back.Count - 1).ToList());
			if (_currentEntry != null)
				_forward.ReplaceSilently(_forward.Append(_currentEntry).ToList());
			return target;
		});
	}

	public void GoForward()
	{
		if (_forward.Count == 0)
			throw new InvalidOperationException("There is no page to go forward to.");
		var target = _forward[_forward.Count - 1];
		Run(NavigationMode.Forward, target.SourcePageType, target.Parameter, null!, target, () =>
		{
			_forward.ReplaceSilently(_forward.Take(_forward.Count - 1).ToList());
			if (_currentEntry != null)
				_back.ReplaceSilently(_back.Append(_currentEntry).ToList());
			return target;
		});
	}

	/// <summary>
	/// The navigation history as a string for <see cref="SetNavigationState(string)"/>. Parameters of the simple types
	/// (string, integers, double, bool, Guid) are kept; any other parameter is stored as null.
	/// </summary>
	public string GetNavigationState() => NavigationState.Write(_back, _currentEntry, _forward);

	public void SetNavigationState(string navigationState) => SetNavigationState(navigationState, false);

	public void SetNavigationState(string navigationState, bool suppressNavigate)
	{
		if (navigationState == null) throw new ArgumentNullException(nameof(navigationState));
		NavigationState.Read(navigationState, out var back, out var current, out var forward);
		_back.ReplaceSilently(back);
		_forward.ReplaceSilently(forward);
		UpdateStackProperties();
		if (current == null)
			return;
		if (suppressNavigate)
		{
			if (Content is Page shown && shown.GetType() != current.SourcePageType)
			{
				shown.Frame = null!;
				Content = null!;
			}
			_currentEntry = current;
			SetValue(CurrentSourcePageTypeProperty, current.SourcePageType);
			SetValue(SourcePageTypeProperty, current.SourcePageType);
			return;
		}
		Run(NavigationMode.New, current.SourcePageType, current.Parameter, null!, null, () => current);
	}

	bool Run(
		NavigationMode mode, Type type, object parameter, NavigationTransitionInfo info, PageStackEntry? target,
		Func<PageStackEntry> commit)
	{
		var shownInfo = info ?? new EntranceNavigationTransitionInfo();
		var navigating = new NavigatingCancelEventArgs(mode, type, parameter, shownInfo);
		_navigating?.Invoke(this, navigating);
		var oldPage = Content as Page;
		if (!navigating.Cancel && oldPage != null)
		{
			navigating = new NavigatingCancelEventArgs(mode, type, parameter, shownInfo);
			oldPage.RaiseNavigatingFrom(navigating);
		}
		if (navigating.Cancel)
		{
			RaiseStopped(mode, type, parameter, shownInfo);
			return false;
		}

		Page page;
		try
		{
			page = target?.CachedPage ?? FindCachedPage(type) ?? CreatePage(type);
		}
		catch (Exception ex)
		{
			var failed = new NavigationFailedEventArgs(type, ex);
			_failed?.Invoke(this, failed);
			if (!failed.Handled)
				throw;
			return false;
		}

		var oldEntry = _currentEntry;
		var entry = commit();
		var args = new NavigationEventArgs
		{
			Content = page,
			Parameter = parameter,
			SourcePageType = type,
			NavigationMode = mode,
			NavigationTransitionInfo = shownInfo,
		};
		if (oldPage != null)
		{
			oldPage.RaiseNavigatedFrom(args);
			if (oldEntry != null)
			{
				bool cache = oldPage.NavigationCacheMode != NavigationCacheMode.Disabled;
				if (cache)
					_pageCache[oldPage.GetType()] = oldPage;
				if (oldEntry.SourcePageType == oldPage.GetType())
					oldEntry.CachedPage = cache ? oldPage : null;
			}
		}
		_currentEntry = entry;
		if (!ReferenceEquals(oldPage, page))
		{
			if (oldPage != null)
				oldPage.Frame = null!;
			page.Frame = this;
		}
		entry.CachedPage = null;
		ThemeTransitionPlayer.PendingNavigation = (shownInfo, mode);
		Content = page;
		ThemeTransitionPlayer.PendingNavigation = null;
		SetValue(SourcePageTypeProperty, type);
		SetValue(CurrentSourcePageTypeProperty, type);
		UpdateStackProperties();
		TrimCache();
		page.RaiseNavigatedTo(args);
		_navigated?.Invoke(this, args);
		return true;
	}

	Page? FindCachedPage(Type type) =>
		_pageCache.TryGetValue(type, out var cached) && cached.NavigationCacheMode != NavigationCacheMode.Disabled
			? cached : null;

	static Page CreatePage(Type type)
	{
		try
		{
			return (Page)Activator.CreateInstance(type, true)!;
		}
		catch (TargetInvocationException ex) when (ex.InnerException != null)
		{
			ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
			throw;
		}
	}

	void RaiseStopped(NavigationMode mode, Type type, object parameter, NavigationTransitionInfo info) =>
		_stopped?.Invoke(this, new NavigationEventArgs
		{
			Content = Content,
			Parameter = parameter,
			SourcePageType = type,
			NavigationMode = mode,
			NavigationTransitionInfo = info,
		});

	void UpdateStackProperties()
	{
		SetValue(CanGoBackProperty, CanGoBack);
		SetValue(CanGoForwardProperty, CanGoForward);
		SetValue(BackStackDepthProperty, _back.Count);
		SetValue(BackStackProperty, _back);
		SetValue(ForwardStackProperty, _forward);
	}

	/// <summary>Required pages are always kept; of the Enabled pages only the CacheSize nearest the current one.</summary>
	void TrimCache()
	{
		int kept = 0;
		var nearestFirst = _back.Reverse().Concat(_forward.Reverse());
		foreach (var entry in nearestFirst)
		{
			var page = entry.CachedPage;
			if (page == null || page.NavigationCacheMode == NavigationCacheMode.Required)
				continue;
			if (++kept > CacheSize)
				entry.CachedPage = null;
		}
		var held = new HashSet<Page>(_back.Concat(_forward).Select(e => e.CachedPage).Where(p => p != null)!);
		foreach (var type in _pageCache.Where(p => p.Value.NavigationCacheMode != NavigationCacheMode.Required
			&& !held.Contains(p.Value)).Select(p => p.Key).ToList())
			_pageCache.Remove(type);
	}

	static class NavigationState
	{
		const string Header = "GTK4WINUI-NAV1";

		public static string Write(
			IEnumerable<PageStackEntry> back, PageStackEntry? current, IEnumerable<PageStackEntry> forward)
		{
			var entries = back.ToList();
			int backCount = entries.Count;
			if (current != null)
				entries.Add(current);
			entries.AddRange(forward.Reverse());
			var fields = new List<string> { Header, backCount.ToString(CultureInfo.InvariantCulture),
				current != null ? "1" : "0" };
			foreach (var e in entries)
			{
				fields.Add(Uri.EscapeDataString(e.SourcePageType.AssemblyQualifiedName!));
				Encode(e.Parameter, out var code, out var text);
				fields.Add(code + Uri.EscapeDataString(text));
			}
			return string.Join(";", fields);
		}

		public static void Read(
			string state, out List<PageStackEntry> back, out PageStackEntry? current, out List<PageStackEntry> forward)
		{
			var fields = state.Split(';');
			if (fields.Length < 3 || fields[0] != Header)
				throw new ArgumentException("The navigation state is not valid.", nameof(state));
			int backCount = int.Parse(fields[1], CultureInfo.InvariantCulture);
			bool hasCurrent = fields[2] == "1";
			var entries = new List<PageStackEntry>();
			for (int i = 3; i + 1 < fields.Length; i += 2)
			{
				var type = Type.GetType(Uri.UnescapeDataString(fields[i]), true)!;
				entries.Add(new PageStackEntry(type, Decode(fields[i + 1])!, null!));
			}
			back = entries.Take(backCount).ToList();
			current = hasCurrent && entries.Count > backCount ? entries[backCount] : null;
			var rest = entries.Skip(backCount + (hasCurrent ? 1 : 0)).ToList();
			rest.Reverse();
			forward = rest;
		}

		static void Encode(object? value, out char code, out string text)
		{
			switch (value)
			{
				case string s: code = 's'; text = s; break;
				case int i: code = 'i'; text = i.ToString(CultureInfo.InvariantCulture); break;
				case long l: code = 'l'; text = l.ToString(CultureInfo.InvariantCulture); break;
				case bool b: code = 'b'; text = b ? "1" : "0"; break;
				case double d: code = 'd'; text = d.ToString("R", CultureInfo.InvariantCulture); break;
				case Guid g: code = 'g'; text = g.ToString(); break;
				default: code = 'n'; text = string.Empty; break;
			}
		}

		static object? Decode(string field)
		{
			string text = Uri.UnescapeDataString(field.Substring(1));
			return field[0] switch
			{
				's' => text,
				'i' => int.Parse(text, CultureInfo.InvariantCulture),
				'l' => long.Parse(text, CultureInfo.InvariantCulture),
				'b' => text == "1",
				'd' => double.Parse(text, CultureInfo.InvariantCulture),
				'g' => Guid.Parse(text),
				_ => null,
			};
		}
	}
}
