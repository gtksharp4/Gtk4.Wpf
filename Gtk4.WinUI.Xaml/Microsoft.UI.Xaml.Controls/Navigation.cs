using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Navigation;

namespace Microsoft.UI.Xaml.Controls;

public class Page : UserControl
{
	public Page()
	{
	}

	public static DependencyProperty FrameProperty { get; } = DependencyProperty.Register(
		nameof(Frame), typeof(Frame), typeof(Page), new PropertyMetadata(null!));

	public static DependencyProperty NavigationCacheModeProperty { get; } = DependencyProperty.Register(
		nameof(NavigationCacheMode), typeof(NavigationCacheMode), typeof(Page),
		new PropertyMetadata(NavigationCacheMode.Disabled));

	public Frame Frame
	{
		get => (Frame)GetValue(FrameProperty);
		internal set => SetValue(FrameProperty, value);
	}

	public NavigationCacheMode NavigationCacheMode
	{
		get => (NavigationCacheMode)GetValue(NavigationCacheModeProperty);
		set => SetValue(NavigationCacheModeProperty, value);
	}

	protected virtual void OnNavigatedTo(NavigationEventArgs e)
	{
	}

	protected virtual void OnNavigatedFrom(NavigationEventArgs e)
	{
	}

	internal void RaiseNavigatedTo(NavigationEventArgs e) => OnNavigatedTo(e);

	internal void RaiseNavigatedFrom(NavigationEventArgs e) => OnNavigatedFrom(e);
}

/// <summary>Hosts one page at a time and keeps a back stack of the pages navigated away from.</summary>
public class Frame : ContentControl
{
	readonly List<Entry> _back = new List<Entry>();
	readonly List<Entry> _forward = new List<Entry>();
	Entry? _current;

	public Frame()
	{
	}

	public static DependencyProperty SourcePageTypeProperty { get; } = DependencyProperty.Register(
		nameof(SourcePageType), typeof(Type), typeof(Frame), new PropertyMetadata(null!));

	public bool CanGoBack => _back.Count > 0;

	public int BackStackDepth => _back.Count;

	public Type SourcePageType
	{
		get => (Type)GetValue(SourcePageTypeProperty);
		set
		{
			SetValue(SourcePageTypeProperty, value);
			if (value != null && !ReferenceEquals(_current?.PageType, value))
				Navigate(value);
		}
	}

	public Type CurrentSourcePageType => _current?.PageType!;

	public event NavigatedEventHandler? Navigated;

	public bool Navigate(Type sourcePageType) => Navigate(sourcePageType, null!);

	public bool Navigate(Type sourcePageType, object parameter)
	{
		if (sourcePageType == null) throw new ArgumentNullException(nameof(sourcePageType));
		if (!typeof(Page).IsAssignableFrom(sourcePageType))
			throw new ArgumentException("The type must derive from Page.", nameof(sourcePageType));
		if (_current != null)
		{
			_back.Add(_current);
			_forward.Clear();
		}
		Show(new Entry(sourcePageType, parameter), NavigationMode.New);
		return true;
	}

	public void GoBack()
	{
		if (_back.Count == 0)
			throw new InvalidOperationException("There is no page to go back to.");
		var target = _back[_back.Count - 1];
		_back.RemoveAt(_back.Count - 1);
		if (_current != null)
			_forward.Add(_current);
		Show(target, NavigationMode.Back);
	}

	void Show(Entry entry, NavigationMode mode)
	{
		var previous = _current;
		var previousPage = previous?.Page;
		var page = entry.Page != null && entry.Page.NavigationCacheMode != NavigationCacheMode.Disabled
			? entry.Page
			: (Page)Activator.CreateInstance(entry.PageType, true)!;
		entry.Page = page;
		var args = new NavigationEventArgs
		{
			Content = page,
			Parameter = entry.Parameter,
			SourcePageType = entry.PageType,
			NavigationMode = mode,
		};
		previousPage?.RaiseNavigatedFrom(args);
		_current = entry;
		if (previousPage != null)
			previousPage.Frame = null!;
		page.Frame = this;
		Content = page;
		SetValue(SourcePageTypeProperty, entry.PageType);
		page.RaiseNavigatedTo(args);
		Navigated?.Invoke(this, args);
	}

	sealed class Entry
	{
		public Entry(Type pageType, object parameter)
		{
			PageType = pageType;
			Parameter = parameter;
		}

		public Type PageType { get; }

		public object Parameter { get; }

		public Page? Page { get; set; }
	}
}
