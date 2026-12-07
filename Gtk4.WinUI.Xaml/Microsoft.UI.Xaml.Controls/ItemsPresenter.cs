using System;
using System.Collections.Generic;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Hosts the items panel of an items control with an optional header and footer above and below it. The control
/// creates it itself (there are no control templates yet); the panel and the header are laid out vertically.
/// </summary>
public sealed partial class ItemsPresenter : FrameworkElement
{
	ContentPresenter? _headerHost;
	ContentPresenter? _footerHost;
	Panel? _panel;

	public ItemsPresenter()
	{
	}

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(ItemsPresenter), new PropertyMetadata(null!, OnHostChanged));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(ItemsPresenter), new PropertyMetadata(null!, OnHostChanged));

	public static DependencyProperty FooterProperty { get; } = DependencyProperty.Register(
		nameof(Footer), typeof(object), typeof(ItemsPresenter), new PropertyMetadata(null!, OnHostChanged));

	public static DependencyProperty FooterTemplateProperty { get; } = DependencyProperty.Register(
		nameof(FooterTemplate), typeof(DataTemplate), typeof(ItemsPresenter), new PropertyMetadata(null!, OnHostChanged));

	public static DependencyProperty PaddingProperty { get; } = DependencyProperty.Register(
		nameof(Padding), typeof(Thickness), typeof(ItemsPresenter), new PropertyMetadata(default(Thickness)));

	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	public object Footer
	{
		get => GetValue(FooterProperty);
		set => SetValue(FooterProperty, value);
	}

	public DataTemplate FooterTemplate
	{
		get => (DataTemplate)GetValue(FooterTemplateProperty);
		set => SetValue(FooterTemplateProperty, value);
	}

	/// <summary>Stored only.</summary>
	public Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty);
		set => SetValue(PaddingProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.StackPanel();

	internal override IEnumerable<DependencyObject> LogicalChildren
	{
		get
		{
			if (_headerHost != null) yield return _headerHost;
			if (_panel != null) yield return _panel;
			if (_footerHost != null) yield return _footerHost;
		}
	}

	static void OnHostChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((ItemsPresenter)d).UpdateHosts();

	/// <summary>Puts <paramref name="panel"/> between the header and the footer, replacing the previous one.</summary>
	internal void SetPanel(Panel? panel)
	{
		var children = ((WpfC.StackPanel)Peer).Children;
		if (_panel != null)
		{
			children.Remove(_panel.Peer);
			_panel.SetParentCore(null);
		}
		UnhookPanelSnapPoints();
		_panel = panel;
		HookPanelSnapPoints();
		if (panel != null)
		{
			children.Insert(_headerHost != null ? 1 : 0, panel.Peer);
			panel.SetParentCore(this);
		}
	}

	void UpdateHosts()
	{
		_headerHost = Sync(_headerHost, Header, HeaderTemplate, true);
		_footerHost = Sync(_footerHost, Footer, FooterTemplate, false);
	}

	ContentPresenter? Sync(ContentPresenter? host, object? content, DataTemplate? template, bool atStart)
	{
		var children = ((WpfC.StackPanel)Peer).Children;
		if (content == null)
		{
			if (host != null)
			{
				children.Remove(host.Peer);
				host.SetParentCore(null);
			}
			return null;
		}
		if (host == null)
		{
			host = new ContentPresenter { HorizontalContentAlignment = HorizontalAlignment.Stretch };
			children.Insert(atStart ? 0 : children.Count, host.Peer);
			host.SetParentCore(this);
		}
		host.Content = (content is UIElement ? content : TemplateRealizer.Realize(content, template, null, host))
			?? content;
		PlayTransitions(host, atStart);
		return host;
	}
}
