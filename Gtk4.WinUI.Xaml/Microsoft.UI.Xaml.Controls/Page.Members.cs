using System;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// <see cref="TopAppBar"/> and <see cref="BottomAppBar"/>: the page lays them out above and below its content, in
/// a grid of its own. Without either the content fills the page as before.
/// </summary>
public partial class Page
{
	Grid? _barHost;
	Border? _contentWrap;

	public static DependencyProperty TopAppBarProperty { get; } = DependencyProperty.Register(
		nameof(TopAppBar), typeof(AppBar), typeof(Page), new PropertyMetadata(null!));

	public static DependencyProperty BottomAppBarProperty { get; } = DependencyProperty.Register(
		nameof(BottomAppBar), typeof(AppBar), typeof(Page), new PropertyMetadata(null!));

	public AppBar TopAppBar
	{
		get => (AppBar)GetValue(TopAppBarProperty);
		set => SetValue(TopAppBarProperty, value);
	}

	public AppBar BottomAppBar
	{
		get => (AppBar)GetValue(BottomAppBarProperty);
		set => SetValue(BottomAppBarProperty, value);
	}

	internal override global::System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren =>
		_barHost != null ? new DependencyObject[] { _barHost } : base.LogicalChildren;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ContentProperty || dp == TopAppBarProperty || dp == BottomAppBarProperty)
			UpdateAppBars();
	}

	void UpdateAppBars()
	{
		if (IsTemplated)
			return;
		var peer = (WpfC.ContentControl)Peer;
		var top = TopAppBar;
		var bottom = BottomAppBar;
		var content = Content;
		if (top == null && bottom == null && _barHost == null)
			return;
		ContentHost.Set(this, peer, null!);
		if (_contentWrap != null)
			_contentWrap.Child = null!;
		_barHost?.Children.Clear();
		if (top == null && bottom == null)
		{
			_barHost = null;
			ContentHost.Set(this, peer, content);
			return;
		}
		if (_barHost == null)
		{
			_barHost = new Grid();
			_barHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			_barHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
			_barHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		}
		if (top != null)
		{
			Grid.SetRow(top, 0);
			_barHost.Children.Add(top);
		}
		if (content != null)
		{
			_contentWrap ??= new Border();
			_contentWrap.Child = content;
			Grid.SetRow(_contentWrap, 1);
			_barHost.Children.Add(_contentWrap);
		}
		if (bottom != null)
		{
			Grid.SetRow(bottom, 2);
			_barHost.Children.Add(bottom);
		}
		ContentHost.Set(this, peer, _barHost);
	}
}
