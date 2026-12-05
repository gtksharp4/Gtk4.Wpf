using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfImaging = System.Windows.Media.Imaging;
using WpfShell = System.Windows.Shell;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A composite of icon, title and subtitle in a 48 px row. The native window decoration stays, so the strip is
/// duplicated until the custom GTK title bar of phase 2.
/// </summary>
[Markup.ContentProperty(Name = "Content")]
public partial class TitleBar : Control
{
	readonly WpfC.Grid _grid;
	readonly WpfC.TextBlock _title = new WpfC.TextBlock { VerticalAlignment = Wpf.VerticalAlignment.Center };
	readonly WpfC.TextBlock _subtitle = new WpfC.TextBlock { VerticalAlignment = Wpf.VerticalAlignment.Center };
	readonly WpfC.Image _icon = new WpfC.Image { Width = 16, Height = 16 };
	readonly WpfC.Button _back = new WpfC.Button { Content = "←", MinWidth = 40 };
	readonly WpfC.Button _toggle = new WpfC.Button { Content = "☰", MinWidth = 40 };
	TypedEventHandler<TitleBar, object>? _backRequested;
	TypedEventHandler<TitleBar, object>? _paneToggleRequested;

	public TitleBar()
	{
		_grid = (WpfC.Grid)Peer;
		_grid.Height = 48;
		_subtitle.Margin = new Wpf.Thickness(8, 0, 0, 0);
		_title.Margin = new Wpf.Thickness(8, 0, 0, 0);
		_back.Click += (s, e) => _backRequested?.Invoke(this, null!);
		_toggle.Click += (s, e) => _paneToggleRequested?.Invoke(this, null!);
		// The buttons stay clickable when the title bar is the drag area of a window that extends into it.
		WpfShell.WindowChrome.SetIsHitTestVisibleInChrome(_back, true);
		WpfShell.WindowChrome.SetIsHitTestVisibleInChrome(_toggle, true);
		Rebuild();
	}

	public static DependencyProperty TitleProperty { get; } = DependencyProperty.Register(
		nameof(Title), typeof(string), typeof(TitleBar), new PropertyMetadata(string.Empty));

	public static DependencyProperty SubtitleProperty { get; } = DependencyProperty.Register(
		nameof(Subtitle), typeof(string), typeof(TitleBar), new PropertyMetadata(string.Empty));

	public static DependencyProperty IconSourceProperty { get; } = DependencyProperty.Register(
		nameof(IconSource), typeof(IconSource), typeof(TitleBar), new PropertyMetadata(null!));

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(UIElement), typeof(TitleBar), new PropertyMetadata(null!));

	public static DependencyProperty LeftHeaderProperty { get; } = DependencyProperty.Register(
		nameof(LeftHeader), typeof(UIElement), typeof(TitleBar), new PropertyMetadata(null!));

	public static DependencyProperty RightHeaderProperty { get; } = DependencyProperty.Register(
		nameof(RightHeader), typeof(UIElement), typeof(TitleBar), new PropertyMetadata(null!));

	public static DependencyProperty IsBackButtonVisibleProperty { get; } = DependencyProperty.Register(
		nameof(IsBackButtonVisible), typeof(bool), typeof(TitleBar), new PropertyMetadata(false));

	public static DependencyProperty IsBackButtonEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsBackButtonEnabled), typeof(bool), typeof(TitleBar), new PropertyMetadata(true));

	public static DependencyProperty IsPaneToggleButtonVisibleProperty { get; } = DependencyProperty.Register(
		nameof(IsPaneToggleButtonVisible), typeof(bool), typeof(TitleBar), new PropertyMetadata(false));

	public string Title
	{
		get => (string)GetValue(TitleProperty);
		set => SetValue(TitleProperty, value ?? string.Empty);
	}

	public string Subtitle
	{
		get => (string)GetValue(SubtitleProperty);
		set => SetValue(SubtitleProperty, value ?? string.Empty);
	}

	public IconSource IconSource
	{
		get => (IconSource)GetValue(IconSourceProperty);
		set => SetValue(IconSourceProperty, value);
	}

	public UIElement Content
	{
		get => (UIElement)GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
	}

	public UIElement LeftHeader
	{
		get => (UIElement)GetValue(LeftHeaderProperty);
		set => SetValue(LeftHeaderProperty, value);
	}

	public UIElement RightHeader
	{
		get => (UIElement)GetValue(RightHeaderProperty);
		set => SetValue(RightHeaderProperty, value);
	}

	public bool IsBackButtonVisible
	{
		get => (bool)GetValue(IsBackButtonVisibleProperty);
		set => SetValue(IsBackButtonVisibleProperty, value);
	}

	public bool IsBackButtonEnabled
	{
		get => (bool)GetValue(IsBackButtonEnabledProperty);
		set => SetValue(IsBackButtonEnabledProperty, value);
	}

	public bool IsPaneToggleButtonVisible
	{
		get => (bool)GetValue(IsPaneToggleButtonVisibleProperty);
		set => SetValue(IsPaneToggleButtonVisibleProperty, value);
	}

	public event TypedEventHandler<TitleBar, object> BackRequested
	{
		add => _backRequested += value;
		remove => _backRequested -= value;
	}

	public event TypedEventHandler<TitleBar, object> PaneToggleRequested
	{
		add => _paneToggleRequested += value;
		remove => _paneToggleRequested -= value;
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Grid();

	internal override IEnumerable<DependencyObject> LogicalChildren
	{
		get
		{
			if (LeftHeader != null) yield return LeftHeader;
			if (Content != null) yield return Content;
			if (RightHeader != null) yield return RightHeader;
		}
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyMemberToPeer(dp, value);
		if (dp == TitleProperty || dp == SubtitleProperty || dp == IconSourceProperty || dp == IsBackButtonVisibleProperty
			|| dp == IsPaneToggleButtonVisibleProperty)
			Rebuild();
		else if (dp == IsBackButtonEnabledProperty)
			_back.IsEnabled = (bool)value!;
		else if (dp == ContentProperty || dp == LeftHeaderProperty || dp == RightHeaderProperty)
			Rebuild();
	}

	void Rebuild()
	{
		_grid.Children.Clear();
		_grid.ColumnDefinitions.Clear();
		foreach (var slot in new[] { LeftHeader, Content, RightHeader })
			if (slot is FrameworkElement fe && !ReferenceEquals(fe.ParentCore, this))
				fe.SetParentCore(this);

		void Place(Wpf.UIElement element, Wpf.GridLength width)
		{
			_grid.ColumnDefinitions.Add(new WpfC.ColumnDefinition { Width = width });
			WpfC.Grid.SetColumn(element, _grid.ColumnDefinitions.Count - 1);
			_grid.Children.Add(element);
		}

		if (IsBackButtonVisible) Place(_back, Wpf.GridLength.Auto);
		if (IsPaneToggleButtonVisible) Place(_toggle, Wpf.GridLength.Auto);
		if (LoadIcon()) Place(_icon, Wpf.GridLength.Auto);
		if (LeftHeader != null) Place(LeftHeader.Peer, Wpf.GridLength.Auto);
		_title.Text = Title;
		Place(_title, Wpf.GridLength.Auto);
		if (Subtitle.Length > 0)
		{
			_subtitle.Text = Subtitle;
			Place(_subtitle, Wpf.GridLength.Auto);
		}
		Place(Content != null ? Content.Peer : new WpfC.Border(), new Wpf.GridLength(1, Wpf.GridUnitType.Star));
		if (RightHeader != null) Place(RightHeader.Peer, Wpf.GridLength.Auto);
	}

	// A missing or unsupported image loader leaves the icon out; the title bar still works.
	bool LoadIcon()
	{
		if (IconSource is not ImageIconSource { ImageSource: BitmapImage { UriSource: { } uri } })
			return false;
		try
		{
			_icon.Source = new WpfImaging.BitmapImage(uri);
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}
}
