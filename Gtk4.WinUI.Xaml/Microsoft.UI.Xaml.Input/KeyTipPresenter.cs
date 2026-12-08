using System;
using System.Collections.Generic;
using System.Linq;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Input;

/// <summary>
/// Draws the key tips of <see cref="AccessKeyManager"/> display mode: a small card with the access key text over the
/// window content, next to its element, hit-test transparent and never taking focus. The card is placed by
/// <see cref="UIElement.KeyTipPlacementMode"/> relative to <see cref="UIElement.KeyTipTarget"/> (the element itself when
/// none) and moved by <see cref="UIElement.KeyTipHorizontalOffset"/> and <see cref="UIElement.KeyTipVerticalOffset"/>;
/// <see cref="KeyTipPlacementMode.Hidden"/> draws none. The metadata gives no geometry, so the placement is this
/// layer's reading: Auto is Bottom, and the card is centred on the chosen edge of the target (Center on its middle).
/// The card uses the KeyTip theme values of generic.xaml (gray background, white text, padding 4, font size 12);
/// <c>Control.IsTemplateKeyTipTarget</c> is not read.
/// </summary>
static class KeyTipPresenter
{
	static readonly Dictionary<UIElement, OverlaySurface> _shown = new Dictionary<UIElement, OverlaySurface>();

	/// <summary>The elements that show a key tip at the moment (tests).</summary>
	internal static IReadOnlyCollection<UIElement> Showing => _shown.Keys;

	/// <summary>The text of the key tip of <paramref name="element"/>, or null when none is shown (tests).</summary>
	internal static string? TextOf(UIElement element) =>
		_shown.TryGetValue(element, out var surface) && surface.Card is WpfC.Border { Child: WpfC.TextBlock text }
			? text.Text : null;

	internal static Wpf.FrameworkElement? CardOf(UIElement element) =>
		_shown.TryGetValue(element, out var surface) ? surface.Card : null;

	/// <summary>The bounds of the card of <paramref name="element"/> in the overlay, when one is shown (tests).</summary>
	internal static Wpf.Rect? BoundsOf(UIElement element)
	{
		if (!_shown.TryGetValue(element, out var surface) || surface.Card is not { } card)
			return null;
		return new Wpf.Rect(card.Margin.Left, card.Margin.Top, card.ActualWidth, card.ActualHeight);
	}

	/// <summary>Shows the tips of <paramref name="elements"/> and hides the ones of every other element.</summary>
	internal static void Sync(Window window, IReadOnlyCollection<UIElement> elements)
	{
		foreach (var gone in new List<UIElement>(_shown.Keys))
			if (!elements.Contains(gone))
				Hide(gone);
		foreach (var element in elements)
			Show(window, element);
	}

	internal static void HideAll()
	{
		foreach (var element in new List<UIElement>(_shown.Keys))
			Hide(element);
	}

	static void Hide(UIElement element)
	{
		if (!_shown.Remove(element, out var surface))
			return;
		if (surface.Card is WpfC.Border border)
			border.Child = null;
		surface.Close();
	}

	static void Show(Window window, UIElement element)
	{
		var mode = element.KeyTipPlacementMode;
		if (mode == KeyTipPlacementMode.Hidden || _shown.ContainsKey(element))
			return;
		var target = element.KeyTipTarget as UIElement ?? element;
		if (!ReferenceEquals(target.XamlRoot?.Window, window) && !ReferenceEquals(element.XamlRoot?.Window, window))
			return;
		var theme = OverlaySurface.ThemeOf(element);
		var text = new WpfC.TextBlock { Text = element.AccessKey };
		text.FontSize = 12;
		text.SetValue(Wpf.Documents.TextElement.ForegroundProperty,
			OverlaySurface.ThemeBrush("SystemControlBackgroundChromeWhiteBrush", theme) ?? Wpf.Media.Brushes.White);
		var card = new WpfC.Border
		{
			Background = OverlaySurface.ThemeBrush("SystemControlForegroundChromeGrayBrush", theme)
				?? Wpf.Media.Brushes.DimGray,
			BorderBrush = Wpf.Media.Brushes.Transparent,
			BorderThickness = new Wpf.Thickness(1),
			CornerRadius = new Wpf.CornerRadius(4),
			Padding = new Wpf.Thickness(4),
			Child = text,
			IsHitTestVisible = false,
		};
		card.Measure(new Wpf.Size(double.PositiveInfinity, double.PositiveInfinity));
		Func<Wpf.Size, Wpf.Point> place = size =>
		{
			var rect = window.RectInOverlay(target.Peer, null);
			return Place(mode, rect, size, element.KeyTipHorizontalOffset, element.KeyTipVerticalOffset);
		};
		var surface = new OverlaySurface(window, null, null) { RegisterAsPopup = false };
		surface.Show(card, place(card.DesiredSize));
		surface.Follow(place);
		_shown[element] = surface;
	}

	/// <summary>The top-left of a tip card of <paramref name="size"/> for a target rectangle.</summary>
	internal static Wpf.Point Place(KeyTipPlacementMode mode, Wpf.Rect target, Wpf.Size size, double dx, double dy)
	{
		double cx = target.X + target.Width / 2 - size.Width / 2;
		double cy = target.Y + target.Height / 2 - size.Height / 2;
		Wpf.Point at = mode switch
		{
			KeyTipPlacementMode.Top => new Wpf.Point(cx, target.Y - size.Height / 2),
			KeyTipPlacementMode.Left => new Wpf.Point(target.X - size.Width / 2, cy),
			KeyTipPlacementMode.Right => new Wpf.Point(target.Right - size.Width / 2, cy),
			KeyTipPlacementMode.Center => new Wpf.Point(cx, cy),
			_ => new Wpf.Point(cx, target.Bottom - size.Height / 2),
		};
		return new Wpf.Point(at.X + dx, at.Y + dy);
	}
}
