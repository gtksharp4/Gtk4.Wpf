using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.Text;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public partial class Control : FrameworkElement
{
	protected Control()
	{
		HookEffectiveEnabled();
	}

	public static DependencyProperty ForegroundProperty { get; } = DependencyProperty.Register(
		nameof(Foreground), typeof(Brush), typeof(Control), new PropertyMetadata(null!));

	public static DependencyProperty BackgroundProperty { get; } = DependencyProperty.Register(
		nameof(Background), typeof(Brush), typeof(Control), new PropertyMetadata(null!));

	public static DependencyProperty BorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(BorderBrush), typeof(Brush), typeof(Control), new PropertyMetadata(null!));

	public static DependencyProperty BorderThicknessProperty { get; } = DependencyProperty.Register(
		nameof(BorderThickness), typeof(Thickness), typeof(Control), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty PaddingProperty { get; } = DependencyProperty.Register(
		nameof(Padding), typeof(Thickness), typeof(Control), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty FontSizeProperty { get; } = DependencyProperty.Register(
		nameof(FontSize), typeof(double), typeof(Control), new PropertyMetadata(14.0));

	public static DependencyProperty FontWeightProperty { get; } = DependencyProperty.Register(
		nameof(FontWeight), typeof(FontWeight), typeof(Control), new PropertyMetadata(new FontWeight(400)));

	public static DependencyProperty IsEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsEnabled), typeof(bool), typeof(Control), new PropertyMetadata(true));

	public static DependencyProperty HorizontalContentAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalContentAlignment), typeof(HorizontalAlignment), typeof(Control),
		new PropertyMetadata(HorizontalAlignment.Center));

	public static DependencyProperty VerticalContentAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(VerticalContentAlignment), typeof(VerticalAlignment), typeof(Control),
		new PropertyMetadata(VerticalAlignment.Center));

	public static DependencyProperty CornerRadiusProperty { get; } = DependencyProperty.Register(
		nameof(CornerRadius), typeof(CornerRadius), typeof(Control), new PropertyMetadata(default(CornerRadius)));

	public Brush Foreground
	{
		get => (Brush)GetValue(ForegroundProperty);
		set => SetValue(ForegroundProperty, value);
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

	public Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty);
		set => SetValue(PaddingProperty, value);
	}

	public double FontSize
	{
		get => (double)GetValue(FontSizeProperty);
		set => SetValue(FontSizeProperty, value);
	}

	public FontWeight FontWeight
	{
		get => (FontWeight)GetValue(FontWeightProperty);
		set => SetValue(FontWeightProperty, value);
	}

	public bool IsEnabled
	{
		get => EffectiveEnabled;
		set => SetValue(IsEnabledProperty, value);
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

	public CornerRadius CornerRadius
	{
		get => (CornerRadius)GetValue(CornerRadiusProperty);
		set => SetValue(CornerRadiusProperty, value);
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == TemplateProperty)
		{
			ApplyTemplate();
			return;
		}
		if (dp == IsEnabledProperty)
		{
			Peer.IsEnabled = (bool)value!;
			OnEffectiveEnabledChanged();
			ApplyLookAfter(dp);
			return;
		}
		ApplyMembersToPeer(dp, value);
		if (Peer is not WpfC.Control peer)
			return;
		if (dp == ForegroundProperty) peer.Foreground = ((Brush?)value).ToWpf();
		else if (dp == BackgroundProperty) { if (!IsTemplated) peer.Background = ((Brush?)value).ToWpf(); }
		else if (dp == BorderBrushProperty) { if (!IsTemplated) peer.BorderBrush = ((Brush?)value).ToWpf(); }
		else if (dp == BorderThicknessProperty) { if (!IsTemplated) peer.BorderThickness = ((Thickness)value!).ToWpf(); }
		else if (dp == PaddingProperty) { if (!IsTemplated) peer.Padding = ((Thickness)value!).ToWpf(); }
		else if (dp == FontSizeProperty) peer.FontSize = (double)value!;
		else if (dp == FontWeightProperty) peer.FontWeight = ((FontWeight)value!).ToWpf();
		else if (dp == FontFamilyProperty) ApplyFontFamily(peer, value);
		else if (dp == HorizontalContentAlignmentProperty)
		{
			if (!IsTemplated)
				peer.HorizontalContentAlignment = ((HorizontalAlignment)value!).ToWpf();
		}
		else if (dp == VerticalContentAlignmentProperty)
		{
			if (!IsTemplated)
				peer.VerticalContentAlignment = ((VerticalAlignment)value!).ToWpf();
		}
		ApplyLookAfter(dp);
	}
}

[Markup.ContentProperty(Name = "Content")]
public partial class ContentControl : Control
{
	public ContentControl()
	{
	}

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(object), typeof(ContentControl), new PropertyMetadata(null!));

	public object Content
	{
		get => GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if ((dp == ContentProperty || IsContentTemplateProperty(dp)) && !IsTemplated)
			PresentContent(Content);
		if (dp == ContentProperty && !IsTemplated)
			ThemeTransitionPlayer.OnContentChanged(this, ContentTransitions);
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => TemplateChildren ?? LogicalContentChildren();
}

/// <summary>Moves a content value into a WPF content peer and keeps the logical parent link.</summary>
static class ContentHost
{
	public static void Set(FrameworkElement owner, WpfC.ContentControl peer, object? value)
	{
		if (peer.Content is Wpf.DependencyObject oldPeer && UIElement.OwnerOf(oldPeer) is FrameworkElement old)
		{
			peer.Content = null;
			old.SetParentCore(null);
		}
		if (value is FrameworkElement child)
		{
			Media.Animation.ThemeTransitionPlayer.FlushGhost(child);
			peer.Content = child.Peer;
			child.SetParentCore(owner);
		}
		else
			peer.Content = value;
	}
}

[Markup.ContentProperty(Name = "Content")]
public class UserControl : Control
{
	public UserControl()
	{
		StretchUntemplatedContent();
	}

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(UIElement), typeof(UserControl), new PropertyMetadata(null!));

	public UIElement Content
	{
		get => (UIElement)GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ContentProperty && !IsTemplated)
			ContentHost.Set(this, (WpfC.ContentControl)Peer, value);
		if (dp == ContentProperty)
			HookContentStateTriggers();
		if (dp == HorizontalContentAlignmentProperty || dp == VerticalContentAlignmentProperty)
			StretchUntemplatedContent();
	}

	// Without a template a UserControl arranges its content over its whole area (the content's own alignment
	// applies); the content alignment properties place a template's presenter only. The WPF peer would align the
	// content Left/Top.
	internal void StretchUntemplatedContent()
	{
		if (IsTemplated || Peer is not WpfC.ContentControl peer)
			return;
		peer.HorizontalContentAlignment = Wpf.HorizontalAlignment.Stretch;
		peer.VerticalContentAlignment = Wpf.VerticalAlignment.Stretch;
	}

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		TemplateChildren ??
		(Content != null ? new DependencyObject[] { Content } : Array.Empty<DependencyObject>());
}
