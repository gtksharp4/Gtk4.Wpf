using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The row of a node in a <see cref="TreeView"/>: indentation, an expander glyph and the content. The default glyphs
/// (E76C, E70D) are drawn as simple arrows because the Segoe icon font exists on Windows only. Drag and drop and the
/// multi-select checkbox are not implemented.
/// </summary>
public class TreeViewItem : ListViewItem
{
	readonly Grid _row = new Grid();
	readonly Border _indent = new Border();
	readonly TextBlock _glyph = new TextBlock
	{
		HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
		Margin = new Thickness(4, 0, 4, 0),
	};
	readonly Border _glyphHost = new Border { Width = 28, Background = FluentBrush.Transparent };
	readonly ContentPresenter _presenter = new ContentPresenter
	{
		VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
	};
	readonly TreeViewItemTemplateSettings _settings = new TreeViewItemTemplateSettings();
	bool _fromOwner;

	public TreeViewItem()
	{
		Padding = new Thickness(0, 0, 12, 0);
		MinWidth = 0;
		MinHeight = 32;
		_row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_row.ColumnDefinitions.Add(new ColumnDefinition());
		Grid.SetColumn(_glyphHost, 1);
		Grid.SetColumn(_presenter, 2);
		_glyphHost.Child = _glyph;
		_row.Children.Add(_indent);
		_row.Children.Add(_glyphHost);
		_row.Children.Add(_presenter);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _row);
		_glyphHost.Tapped += (s, e) =>
		{
			if (Node == null || !CanExpand)
				return;
			e.Handled = true;
			IsExpanded = !IsExpanded;
		};
		RefreshGlyph();
	}

	public static DependencyProperty CollapsedGlyphProperty { get; } = DependencyProperty.Register(
		nameof(CollapsedGlyph), typeof(string), typeof(TreeViewItem), new PropertyMetadata("\uE76C"));

	public static DependencyProperty ExpandedGlyphProperty { get; } = DependencyProperty.Register(
		nameof(ExpandedGlyph), typeof(string), typeof(TreeViewItem), new PropertyMetadata("\uE70D"));

	public static DependencyProperty GlyphBrushProperty { get; } = DependencyProperty.Register(
		nameof(GlyphBrush), typeof(Brush), typeof(TreeViewItem), new PropertyMetadata(null!));

	public static DependencyProperty GlyphOpacityProperty { get; } = DependencyProperty.Register(
		nameof(GlyphOpacity), typeof(double), typeof(TreeViewItem), new PropertyMetadata(1.0));

	public static DependencyProperty GlyphSizeProperty { get; } = DependencyProperty.Register(
		nameof(GlyphSize), typeof(double), typeof(TreeViewItem), new PropertyMetadata(12.0));

	public static DependencyProperty HasUnrealizedChildrenProperty { get; } = DependencyProperty.Register(
		nameof(HasUnrealizedChildren), typeof(bool), typeof(TreeViewItem), new PropertyMetadata(false));

	public static DependencyProperty IsExpandedProperty { get; } = DependencyProperty.Register(
		nameof(IsExpanded), typeof(bool), typeof(TreeViewItem), new PropertyMetadata(false));

	public static DependencyProperty ItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(ItemsSource), typeof(object), typeof(TreeViewItem), new PropertyMetadata(null!));

	public static DependencyProperty TreeViewItemTemplateSettingsProperty { get; } = DependencyProperty.Register(
		nameof(TreeViewItemTemplateSettings), typeof(TreeViewItemTemplateSettings), typeof(TreeViewItem),
		new PropertyMetadata(null!));

	public string CollapsedGlyph
	{
		get => (string)GetValue(CollapsedGlyphProperty);
		set => SetValue(CollapsedGlyphProperty, value);
	}

	public string ExpandedGlyph
	{
		get => (string)GetValue(ExpandedGlyphProperty);
		set => SetValue(ExpandedGlyphProperty, value);
	}

	public Brush GlyphBrush
	{
		get => (Brush)GetValue(GlyphBrushProperty);
		set => SetValue(GlyphBrushProperty, value);
	}

	public double GlyphOpacity
	{
		get => (double)GetValue(GlyphOpacityProperty);
		set => SetValue(GlyphOpacityProperty, value);
	}

	public double GlyphSize
	{
		get => (double)GetValue(GlyphSizeProperty);
		set => SetValue(GlyphSizeProperty, value);
	}

	public bool HasUnrealizedChildren
	{
		get => (bool)GetValue(HasUnrealizedChildrenProperty);
		set => SetValue(HasUnrealizedChildrenProperty, value);
	}

	public bool IsExpanded
	{
		get => (bool)GetValue(IsExpandedProperty);
		set => SetValue(IsExpandedProperty, value);
	}

	/// <summary>The child items of this item (the data of a hierarchical ItemTemplate); the tree makes nodes of them.</summary>
	public object ItemsSource
	{
		get => GetValue(ItemsSourceProperty);
		set => SetValue(ItemsSourceProperty, value);
	}

	public TreeViewItemTemplateSettings TreeViewItemTemplateSettings => _settings;

	internal TreeView? Owner { get; set; }

	internal TreeViewNode? Node { get; set; }

	bool CanExpand => Node != null && (Node.HasChildren || Node.HasUnrealizedChildren);

	internal UIElement GlyphElement => _glyphHost;

	internal UIElement Row => _row;

	/// <summary>The tree changed what the row shows (depth, children, expansion): redraw it.</summary>
	internal void Sync(bool expanded)
	{
		_fromOwner = true;
		try
		{
			IsExpanded = expanded;
			HasUnrealizedChildren = Node?.HasUnrealizedChildren ?? false;
		}
		finally
		{
			_fromOwner = false;
		}
		RefreshGlyph();
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _row };

	internal override void PresentContent(object? content)
	{
		_presenter.ContentTemplate = ContentTemplate;
		_presenter.ContentTemplateSelector = ContentTemplateSelector;
		_presenter.Content = content!;
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme)
	{
		base.OnActualThemeChangedCore(theme);
		RefreshGlyph();
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == IsSelectedProperty)
			Owner?.OnItemSelectedChanged(this, (bool)value!);
		else if (dp == IsExpandedProperty && !_fromOwner)
		{
			if (Node != null)
				Node.IsExpanded = (bool)value!;
			RefreshGlyph();
		}
		else if (dp == ItemsSourceProperty)
			Owner?.OnItemItemsSourceChanged(this);
		else if (dp == CollapsedGlyphProperty || dp == ExpandedGlyphProperty || dp == GlyphBrushProperty
			|| dp == GlyphOpacityProperty || dp == GlyphSizeProperty || dp == IsExpandedProperty)
			RefreshGlyph();
		else if (dp == HasUnrealizedChildrenProperty && !_fromOwner && Node != null)
			Node.HasUnrealizedChildren = (bool)value!;
	}

	void RefreshGlyph()
	{
		bool expanded = IsExpanded;
		int depth = Node == null ? 0 : global::System.Math.Max(Node.Depth, 0);
		_indent.Width = depth * 16;
		_indent.Visibility = depth > 0 ? Visibility.Visible : Visibility.Collapsed;
		_settings.Set(CanExpand, expanded, depth);
		string glyph = expanded ? ExpandedGlyph : CollapsedGlyph;
		if (glyph == "\uE70D") _glyph.Text = "\u2304";
		else if (glyph == "\uE76C") _glyph.Text = "\u203A";
		else
		{
			_glyph.Text = glyph;
			_glyph.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
		}
		_glyph.FontSize = GlyphSize;
		_glyph.Opacity = CanExpand ? GlyphOpacity : 0;
		_glyph.Foreground = GlyphBrush ?? FluentBrush.Get(this, "TextFillColorSecondaryBrush");
	}
}
