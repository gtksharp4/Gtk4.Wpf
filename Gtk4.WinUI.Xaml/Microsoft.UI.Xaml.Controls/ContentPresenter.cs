using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Presents a content value: an element is hosted, anything else is shown as text. ContentTemplate, transitions and
/// the text properties are not implemented before the templating phase.
/// </summary>
[Markup.ContentProperty(Name = "Content")]
public partial class ContentPresenter : FrameworkElement
{
	public ContentPresenter()
	{
		var peer = (WpfC.ContentControl)Peer;
		peer.HorizontalContentAlignment = Wpf.HorizontalAlignment.Left;
		peer.VerticalContentAlignment = Wpf.VerticalAlignment.Top;
	}

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(object), typeof(ContentPresenter), new PropertyMetadata(null!));

	public static DependencyProperty BackgroundProperty { get; } = DependencyProperty.Register(
		nameof(Background), typeof(Brush), typeof(ContentPresenter), new PropertyMetadata(null!));

	public static DependencyProperty BorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(BorderBrush), typeof(Brush), typeof(ContentPresenter), new PropertyMetadata(null!));

	public static DependencyProperty BorderThicknessProperty { get; } = DependencyProperty.Register(
		nameof(BorderThickness), typeof(Thickness), typeof(ContentPresenter),
		new PropertyMetadata(default(Thickness)));

	public static DependencyProperty CornerRadiusProperty { get; } = DependencyProperty.Register(
		nameof(CornerRadius), typeof(CornerRadius), typeof(ContentPresenter),
		new PropertyMetadata(default(CornerRadius)));

	public static DependencyProperty PaddingProperty { get; } = DependencyProperty.Register(
		nameof(Padding), typeof(Thickness), typeof(ContentPresenter), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty HorizontalContentAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalContentAlignment), typeof(HorizontalAlignment), typeof(ContentPresenter),
		new PropertyMetadata(HorizontalAlignment.Left));

	public static DependencyProperty VerticalContentAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(VerticalContentAlignment), typeof(VerticalAlignment), typeof(ContentPresenter),
		new PropertyMetadata(VerticalAlignment.Top));

	public object Content
	{
		get => GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
	}

	public Brush Background
	{
		get => (Brush)GetValue(BackgroundProperty);
		set => SetValue(BackgroundProperty, value);
	}

	public Brush BorderBrush
	{
		get => (Brush)GetValue(BorderBrushProperty);
		set => SetValue(BorderBrushProperty, value);
	}

	public Thickness BorderThickness
	{
		get => (Thickness)GetValue(BorderThicknessProperty);
		set => SetValue(BorderThicknessProperty, value);
	}

	/// <summary>Stored only.</summary>
	public CornerRadius CornerRadius
	{
		get => (CornerRadius)GetValue(CornerRadiusProperty);
		set => SetValue(CornerRadiusProperty, value);
	}

	public Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty);
		set => SetValue(PaddingProperty, value);
	}

	public HorizontalAlignment HorizontalContentAlignment
	{
		get => (HorizontalAlignment)GetValue(HorizontalContentAlignmentProperty);
		set => SetValue(HorizontalContentAlignmentProperty, value);
	}

	public VerticalAlignment VerticalContentAlignment
	{
		get => (VerticalAlignment)GetValue(VerticalContentAlignmentProperty);
		set => SetValue(VerticalContentAlignmentProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new PaddedContentControl();

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		Content is UIElement element ? new DependencyObject[] { element } : Array.Empty<DependencyObject>();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyTextToPeer(dp, value);
		var peer = (WpfC.ContentControl)Peer;
		if (dp == ContentProperty) ContentHost.Set(this, peer, value);
		else if (dp == BackgroundProperty) peer.Background = ((Brush?)value).ToWpf();
		else if (dp == BorderBrushProperty) peer.BorderBrush = ((Brush?)value).ToWpf();
		else if (dp == BorderThicknessProperty) peer.BorderThickness = ((Thickness)value!).ToWpf();
		else if (dp == PaddingProperty)
		{
			peer.Padding = ((Thickness)value!).ToWpf();
			((PaddedContentControl)peer).ApplyPadding();
		}
		else if (dp == HorizontalContentAlignmentProperty)
			peer.HorizontalContentAlignment = ((HorizontalAlignment)value!).ToWpf();
		else if (dp == VerticalContentAlignmentProperty)
			peer.VerticalContentAlignment = ((VerticalAlignment)value!).ToWpf();
	}
}
