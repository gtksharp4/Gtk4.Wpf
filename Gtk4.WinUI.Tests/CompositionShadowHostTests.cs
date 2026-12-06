using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>A drop shadow and a rounded rectangle clip on a visual hosted over an element of a real window.</summary>
public class CompositionShadowHostTests : GtkTestBase
{
	[Fact]
	public void A_shadow_and_a_clip_are_drawn_over_a_hosted_element()
	{
		Run(() =>
		{
			var element = new Border
			{
				Width = 200, Height = 160, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
			};
			var window = new Window { NoActivate = true, Content = element };
			try
			{
				window.Activate();
				var compositor = window.Compositor;
				Assert.True(Pump(() => element.Peer.Widget.IsMapped && element.Peer.Widget.Width > 0), "not laid out");

				var shadowed = compositor.CreateSpriteVisual();
				shadowed.Offset = new Vector3(20, 20, 0);
				shadowed.Size = new Vector2(60, 60);
				shadowed.Brush = compositor.CreateColorBrush(Color.FromArgb(255, 255, 0, 0));
				var shadow = compositor.CreateDropShadow();
				shadow.BlurRadius = 0;
				shadow.Color = Color.FromArgb(255, 0, 0, 255);
				shadow.Offset = new Vector3(70, 40, 0);
				shadowed.Shadow = shadow;
				var clipped = compositor.CreateSpriteVisual();
				clipped.Offset = new Vector3(120, 100, 0);
				clipped.Size = new Vector2(50, 50);
				clipped.Brush = compositor.CreateColorBrush(Color.FromArgb(255, 0, 160, 0));
				clipped.Clip = compositor.CreateRectangleClip(0, 0, 50, 50, new Vector2(25, 25), new Vector2(25, 25),
					new Vector2(25, 25), new Vector2(25, 25));
				var root = compositor.CreateContainerVisual();
				root.Children.InsertAtTop(shadowed);
				root.Children.InsertAtTop(clipped);
				ElementCompositionPreview.SetElementChildVisual(element, root);

				Pump(() => false, 400);
				var pixels = WidgetPixels.Capture(window.Peer.Widget);
				Assert.True(element.Peer.Widget.ComputeBounds(window.Peer.Widget, out var bounds), "no bounds");
				int x = (int)Math.Round(bounds.X), y = (int)Math.Round(bounds.Y);
				var red = pixels.At(x + 40, y + 40);
				Assert.True(red.R > 200 && red.G < 60 && red.B < 60, $"the sprite: {red}");
				var blue = pixels.At(x + 110, y + 90);
				Assert.True(blue.B > 200 && blue.R < 60 && blue.G < 60, $"the shadow, 70 px right and 40 px down: {blue}");
				var inside = pixels.At(x + 145, y + 125);
				Assert.True(inside.G > 120 && inside.R < 60, $"the clipped square, in the middle: {inside}");
				var corner = pixels.At(x + 122, y + 102);
				Assert.False(corner.G > 120 && corner.R < 60 && corner.B < 60, $"the clipped corner is cut: {corner}");
			}
			finally
			{
				window.Close();
			}
		});
	}
}
