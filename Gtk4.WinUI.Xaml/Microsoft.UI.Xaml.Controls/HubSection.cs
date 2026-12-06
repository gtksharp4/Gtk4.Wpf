using System.Collections.Generic;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The section whose header was pressed (<see cref="HubSection.IsHeaderInteractive"/>).</summary>
public sealed class HubSectionHeaderClickEventArgs
{
	public HubSectionHeaderClickEventArgs()
	{
	}

	public HubSection Section { get; internal set; } = null!;
}

public delegate void HubSectionHeaderClickEventHandler(object sender, HubSectionHeaderClickEventArgs e);

/// <summary>The sections that came into view and the ones that left it.</summary>
public class SectionsInViewChangedEventArgs
{
	internal SectionsInViewChangedEventArgs(IList<HubSection> added, IList<HubSection> removed)
	{
		AddedSections = added;
		RemovedSections = removed;
	}

	public IList<HubSection> AddedSections { get; }

	public IList<HubSection> RemovedSections { get; }
}

public delegate void SectionsInViewChangedEventHandler(object sender, SectionsInViewChangedEventArgs e);

/// <summary>
/// One section of a <see cref="Hub"/>: a header and a body that the ContentTemplate builds. A section with
/// <see cref="IsHeaderInteractive"/> shows a chevron after its header and raises the hub's SectionHeaderClick when the
/// header is tapped.
/// </summary>
[Markup.ContentProperty(Name = "ContentTemplate")]
public partial class HubSection : Control
{
	readonly Grid _layout = new Grid();
	readonly Grid _headerRow = new Grid { Margin = new Thickness(0, 0, 0, 12), Visibility = Visibility.Collapsed };
	readonly ContentPresenter _header = new ContentPresenter { Name = "Header", VerticalAlignment = VerticalAlignment.Center };
	readonly TextBlock _chevron = new TextBlock
	{
		Text = "\u203A", Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
		Visibility = Visibility.Collapsed,
	};
	readonly Border _body = new Border { Name = "ContentPresenter" };

	public HubSection()
	{
		_header.FontSize = 20;
		_headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(_chevron, 1);
		_headerRow.Children.Add(_header);
		_headerRow.Children.Add(_chevron);
		_headerRow.Background = FluentBrush.Transparent;
		_headerRow.Tapped += (s, e) =>
		{
			if (IsHeaderInteractive)
				Owner?.RaiseHeaderClick(this);
		};
		_layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		Grid.SetRow(_body, 1);
		_layout.Children.Add(_headerRow);
		_layout.Children.Add(_body);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _layout);
		HorizontalContentAlignment = HorizontalAlignment.Stretch;
		VerticalContentAlignment = VerticalAlignment.Stretch;
	}

	public static DependencyProperty ContentTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ContentTemplate), typeof(DataTemplate), typeof(HubSection), new PropertyMetadata(null!));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(HubSection), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(HubSection), new PropertyMetadata(null!));

	public static DependencyProperty IsHeaderInteractiveProperty { get; } = DependencyProperty.Register(
		nameof(IsHeaderInteractive), typeof(bool), typeof(HubSection), new PropertyMetadata(false));

	/// <summary>The template of the body: its tree is built when the template is set.</summary>
	public DataTemplate ContentTemplate
	{
		get => (DataTemplate)GetValue(ContentTemplateProperty);
		set => SetValue(ContentTemplateProperty, value);
	}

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

	/// <summary>Whether the header can be pressed (it then raises the hub's SectionHeaderClick).</summary>
	public bool IsHeaderInteractive
	{
		get => (bool)GetValue(IsHeaderInteractiveProperty);
		set => SetValue(IsHeaderInteractiveProperty, value);
	}

	internal Hub? Owner { get; set; }

	/// <summary>The row of the header, which the user taps when the header is interactive.</summary>
	internal UIElement HeaderRow => _headerRow;

	/// <summary>The element the ContentTemplate built, or null.</summary>
	internal UIElement? BodyRoot => _body.Child;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _layout };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == HeaderProperty)
		{
			_header.Content = value!;
			UpdateHeader();
			Owner?.OnSectionHeaderChanged(this);
		}
		else if (dp == HeaderTemplateProperty)
			_header.ContentTemplate = (DataTemplate)value!;
		else if (dp == IsHeaderInteractiveProperty)
			UpdateHeader();
		else if (dp == ContentTemplateProperty)
			_body.Child = ((DataTemplate?)value)?.LoadContent() as UIElement ?? null!;
	}

	void UpdateHeader()
	{
		_headerRow.Visibility = Header == null ? Visibility.Collapsed : Visibility.Visible;
		_chevron.Visibility = IsHeaderInteractive ? Visibility.Visible : Visibility.Collapsed;
	}
}
