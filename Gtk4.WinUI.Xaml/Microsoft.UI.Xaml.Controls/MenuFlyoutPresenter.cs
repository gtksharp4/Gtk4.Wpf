using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The control a <see cref="MenuFlyout"/> shows its items in (and the one of each submenu): a card with the surface
/// fill, the flyout border, rounded corners and a 4 epx vertical padding. A
/// <see cref="MenuFlyout.MenuFlyoutPresenterStyle"/> changes it through Background, BorderBrush, Padding, MinWidth ...
/// The items are the Items of this ItemsControl (menu items are their own containers).
/// </summary>
public partial class MenuFlyoutPresenter : ItemsControl
{
	readonly PresenterFrame _frame;

	public MenuFlyoutPresenter()
	{
		_frame = new PresenterFrame(this);
		RefreshStyle();
	}

	public static DependencyProperty IsDefaultShadowEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsDefaultShadowEnabled), typeof(bool), typeof(MenuFlyoutPresenter), new PropertyMetadata(true));

#if !GTK4_UWP
	public static DependencyProperty SystemBackdropProperty { get; } = DependencyProperty.Register(
		nameof(SystemBackdrop), typeof(SystemBackdrop), typeof(MenuFlyoutPresenter), new PropertyMetadata(null!));
#endif

	/// <summary>Stored only: the menu card of the GTK overlay is drawn without a drop shadow.</summary>
	public bool IsDefaultShadowEnabled
	{
		get => (bool)GetValue(IsDefaultShadowEnabledProperty);
		set => SetValue(IsDefaultShadowEnabledProperty, value);
	}

#if !GTK4_UWP
	/// <summary>Stored only: GTK has no system backdrop material.</summary>
	public SystemBackdrop SystemBackdrop
	{
		get => (SystemBackdrop)GetValue(SystemBackdropProperty);
		set => SetValue(SystemBackdropProperty, value);
	}
#endif

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _frame.Border };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		_frame.Apply(this, dp);
	}
}

/// <summary>
/// The control the overflow menu of a <see cref="CommandBar"/> shows the secondary commands in. Its look is the one of
/// <see cref="MenuFlyoutPresenter"/>; <see cref="CommandBar.CommandBarOverflowPresenterStyle"/> styles it.
/// </summary>
public partial class CommandBarOverflowPresenter : ItemsControl
{
	readonly PresenterFrame _frame;

	public CommandBarOverflowPresenter()
	{
		_frame = new PresenterFrame(this);
		RefreshStyle();
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _frame.Border };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		_frame.Apply(this, dp);
	}
}

/// <summary>
/// The chrome of an items control that has no control template: a border around the items presenter that follows the
/// control's Background, BorderBrush, BorderThickness, CornerRadius and Padding (the peer itself draws none of them).
/// </summary>
sealed class PresenterFrame
{
	public readonly Border Border = new Border();

	public PresenterFrame(ItemsControl owner) : this(owner, owner.Presenter)
	{
	}

	public PresenterFrame(Control owner, UIElement child)
	{
		var peer = (WpfC.ContentControl)owner.Peer;
		ContentHost.Set(owner, peer, null);
		Border.Child = child;
		ContentHost.Set(owner, peer, Border);
	}

	public void Apply(Control owner, DependencyProperty changed)
	{
		if (changed == Control.BackgroundProperty) Border.Background = owner.Background;
		else if (changed == Control.BorderBrushProperty) Border.BorderBrush = owner.BorderBrush;
		else if (changed == Control.BorderThicknessProperty) Border.BorderThickness = owner.BorderThickness;
		else if (changed == Control.CornerRadiusProperty) Border.CornerRadius = owner.CornerRadius;
		else if (changed == Control.PaddingProperty) Border.Padding = owner.Padding;
		else
			return;
		// The border draws the chrome: the content peer must not paint it a second time (square, under the border).
		var peer = (WpfC.Control)owner.Peer;
		peer.ClearValue(WpfC.Control.BackgroundProperty);
		peer.ClearValue(WpfC.Control.BorderBrushProperty);
		peer.ClearValue(WpfC.Control.BorderThicknessProperty);
		peer.ClearValue(WpfC.Control.PaddingProperty);
	}
}

[GenericStyleProvider]
static class MenuPresenterStyles
{
	static void Register()
	{
		GenericStyles.Register(typeof(MenuFlyoutPresenter), () => Chrome(typeof(MenuFlyoutPresenter), 128));
		GenericStyles.Register(typeof(CommandBarOverflowPresenter), () => Chrome(typeof(CommandBarOverflowPresenter), 160));
	}

	static Style Chrome(Type target, double minWidth)
	{
		var style = new Style(target);
		style.Setters.Add(new Setter(Control.BackgroundProperty, new ThemeRef("SolidBackgroundFillColorSecondaryBrush")));
		style.Setters.Add(new Setter(Control.BorderBrushProperty, new ThemeRef("SurfaceStrokeColorFlyoutBrush")));
		style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
		style.Setters.Add(new Setter(Control.CornerRadiusProperty, new CornerRadius(8)));
		style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0, 4, 0, 4)));
		style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, minWidth));
		if (target == typeof(MenuFlyoutPresenter))
			style.Setters.Add(new Setter(FrameworkElement.MaxWidthProperty, 456.0));
		return style;
	}
}
