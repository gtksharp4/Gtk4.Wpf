using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace System.Windows;

public partial class Window
{
	// Windows 11's caption: 31 px, flat, the title left-aligned after a 16 px icon, 46 px wide caption buttons.
	// Without a compositor (X11 with no compositing manager, as under Xvfb) GTK marks a decorated window solid-csd
	// and Adwaita draws a 4 px padding and a 1 px border inside it; a WPF window has no such frame.
	const string CaptionClass = "wpf-caption";
	const string CaptionTitleClass = "wpf-caption-title";
	const string WindowClass = "wpf-window";
	const uint CaptionCssPriority = 800;
	const string CaptionCssBase = @"
window.wpf-window, window.wpf-window.csd { border-radius: 0; }
window.wpf-window.solid-csd { margin: 0; padding: 0; border: none; box-shadow: none; }
headerbar.wpf-caption { min-height: 31px; padding: 0; border: none; border-radius: 0; box-shadow: none;
	background: #f3f3f3; background-image: none; color: black; }
headerbar.wpf-caption:backdrop { background: #f3f3f3; }
headerbar.wpf-caption box { border-spacing: 0; }
headerbar.wpf-caption .titlebar-icon { margin: 7px 0 0 8px; padding: 0; }
headerbar.wpf-caption label.wpf-caption-title { margin: 0 0 0 6px; padding: 0; color: black; font-weight: 400;
	font-family: 'Segoe UI', sans-serif; font-size: 12px; }
headerbar.wpf-caption:backdrop label.wpf-caption-title { color: #999999; }
headerbar.wpf-caption windowcontrols { margin: 0; padding: 0; border-spacing: 0; }
headerbar.wpf-caption windowcontrols button { min-width: 46px; min-height: 31px; margin: 0; padding: 0;
	border: none; border-radius: 0; box-shadow: none; background-color: transparent; color: black;
	background-repeat: no-repeat; background-position: 0 0; background-size: 46px 31px; }
headerbar.wpf-caption windowcontrols button image { opacity: 0; }
headerbar.wpf-caption windowcontrols button:hover { background-color: rgba(0,0,0,0.09); }
headerbar.wpf-caption windowcontrols button.close:hover { background-color: #c42b1c; color: white; }
";

	// WPF draws the caption glyphs as 1 px strokes, 10 px square, in 46x31 buttons: the symbolic icons are hidden and
	// the glyphs are painted as the button background at their exact pixels.
	static string GlyphCss(string selector, string body, string stroke)
	{
		string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='46' height='31' viewBox='0 0 46 31'>"
			+ "<g fill='none' stroke='" + stroke + "' stroke-width='1'>" + body + "</g></svg>";
		return selector + " { background-image: url(\"data:image/svg+xml;base64,"
			+ Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(svg)) + "\"); }\n";
	}

	const string CaptionButton = "headerbar.wpf-caption windowcontrols button";
	// Windows 11 greys an inactive window's caption glyphs; strokes sit on pixel centres so each covers one pixel.
	internal const string InactiveGlyph = "#999999";
	const string MinimizeGlyph = "<path d='M19 15.5H29' shape-rendering='crispEdges'/>";
	const string MaximizeGlyph = "<path d='M18.5 10.5H27.5V19.5H18.5Z' shape-rendering='crispEdges'/>";
	const string CloseGlyph = "<path d='M18.5 10.5L27.5 19.5M27.5 10.5L18.5 19.5'/>";

	// With an icon font installed the glyphs are the font's (ChromeMinimize/Maximize/Close), rasterised like text over
	// the button's background: the SVG strokes above are only the fallback.
	static string GlyphCss(string selector, string svgBody, string stroke, char glyph, (double R, double G, double B) over)
	{
		var color = stroke == "white" ? new Gdk.RGBA { Red = 1, Green = 1, Blue = 1, Alpha = 1 }
			: stroke == InactiveGlyph ? new Gdk.RGBA { Red = 0.6f, Green = 0.6f, Blue = 0.6f, Alpha = 1 }
			: new Gdk.RGBA { Red = 0, Green = 0, Blue = 0, Alpha = 1 };
		byte[]? png = CaptionGlyphs.Render(glyph, color, over);
		if (png == null)
			return GlyphCss(selector, svgBody, stroke);
		return selector + " { background-image: url(\"data:image/png;base64," + Convert.ToBase64String(png) + "\"); }\n";
	}

	static readonly (double R, double G, double B) CaptionBackground = (243, 243, 243);
	// rgba(0,0,0,0.09) over the caption's #f3f3f3.
	static readonly (double R, double G, double B) HoverBackground = (221, 221, 221);
	static readonly (double R, double G, double B) CloseHoverBackground = (0xc4, 0x2b, 0x1c);

	static string? _captionCss;

	internal static string CaptionCss => _captionCss ??= CaptionCssBase
		+ GlyphCss(CaptionButton + ".minimize", MinimizeGlyph, "black", CaptionGlyphs.MinimizeChar, CaptionBackground)
		+ GlyphCss(CaptionButton + ".maximize", MaximizeGlyph, "black", CaptionGlyphs.MaximizeChar, CaptionBackground)
		+ GlyphCss(CaptionButton + ".close", CloseGlyph, "black", CaptionGlyphs.CloseChar, CaptionBackground)
		+ GlyphCss(CaptionButton + ".minimize:backdrop", MinimizeGlyph, InactiveGlyph, CaptionGlyphs.MinimizeChar, CaptionBackground)
		+ GlyphCss(CaptionButton + ".maximize:backdrop", MaximizeGlyph, InactiveGlyph, CaptionGlyphs.MaximizeChar, CaptionBackground)
		+ GlyphCss(CaptionButton + ".close:backdrop", CloseGlyph, InactiveGlyph, CaptionGlyphs.CloseChar, CaptionBackground)
		+ GlyphCss(CaptionButton + ".minimize:hover", MinimizeGlyph, "black", CaptionGlyphs.MinimizeChar, HoverBackground)
		+ GlyphCss(CaptionButton + ".maximize:hover", MaximizeGlyph, "black", CaptionGlyphs.MaximizeChar, HoverBackground)
		+ GlyphCss(CaptionButton + ".close:hover", CloseGlyph, "white", CaptionGlyphs.CloseChar, CloseHoverBackground);

	static Gtk.CssProvider? _captionProvider;

	CaptionLabel? _captionTitle;

	static void EnsureCaptionCss()
	{
		if (_captionProvider != null)
			return;
		var display = Gdk.Display.Default;
		if (display == null)
			return;
		_captionProvider = new Gtk.CssProvider();
		_captionProvider.LoadFromData(CaptionCss);
		Gtk.StyleContext.AddProviderForDisplay(display, _captionProvider, CaptionCssPriority);
	}

	/// <summary>Gives the header bar WPF's caption: the title as a left-aligned label next to the icon.</summary>
	void StyleCaption(Gtk.Window win, Gtk.HeaderBar bar)
	{
		EnsureCaptionCss();
		win.AddCssClass(WindowClass);
		bar.AddCssClass(CaptionClass);
		// An empty title widget hides GTK's centred bold title; the label below replaces it.
		bar.TitleWidget = new Gtk.Label();
		_captionTitle = new CaptionLabel(Title)
		{
			Xalign = 0f,
			Ellipsize = Pango.EllipsizeMode.End,
		};
		_captionTitle.AddCssClass(CaptionTitleClass);
		bar.PackStart(_captionTitle);
	}

	internal Gtk.Label? CaptionTitleLabel => _captionTitle;

	// DWM draws the caption title in greyscale (see IGreyscaleText).
	[Gtk.CssName("label")]
	sealed class CaptionLabel : Gtk.Label, IGreyscaleText
	{
		internal CaptionLabel(string title) : base(title) { }

		protected override void OnSnapshot(Gtk.Snapshot snapshot) =>
			FractionalTextWidth.Snapshot(this, snapshot, base.OnSnapshot);
	}

	/// <summary>
	/// The icon files WPF would take the default icon from: the executable of the application (the apphost next
	/// to a framework-dependent entry assembly carries the <c>ApplicationIcon</c>), then the entry assembly.
	/// </summary>
	internal static IEnumerable<string> DefaultIconCandidates()
	{
		var assemblies = new List<Assembly?>();
		assemblies.Add(Application.Current?.GetType().Assembly);
		assemblies.Add(Assembly.GetEntryAssembly());
		foreach (var assembly in assemblies)
		{
			string? location = null;
			try { location = assembly?.Location; }
			catch (NotSupportedException) { }
			if (location == null || location.Length == 0)
				continue;
			string exe = Path.ChangeExtension(location, ".exe");
			if (File.Exists(exe))
				yield return exe;
			yield return location;
		}
		string? process = null;
		try { process = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName; }
		catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception
				or NotSupportedException) { }
		if (process != null && process.Length > 0)
			yield return process;
	}

	/// <summary>The application icon of the executable, as a 16 px image, or null when it has none.</summary>
	internal static Gtk.Image? LoadApplicationIconImage()
	{
		foreach (string candidate in DefaultIconCandidates())
		{
			var frame = ApplicationIconResource.Read(candidate, IconSize);
			if (frame == null)
				continue;
			try
			{
				Gdk.Texture texture;
				if (frame.Png != null)
					texture = new Gdk.Texture(new GLib.Bytes(frame.Png));
				else
					texture = new Gdk.MemoryTexture(frame.Width, frame.Height, Gdk.MemoryFormat.B8g8r8a8Premultiplied,
						new GLib.Bytes(Premultiply(frame.Bgra!)), (ulong)(frame.Width * 4));
				return new Gtk.Image { Paintable = texture, PixelSize = IconSize };
			}
			catch (Exception ex) when (ex is GLib.GException or ArgumentException)
			{
				// An undecodable frame is cosmetic: try the next candidate, then the bundled icon.
			}
		}
		return null;
	}

	static byte[] Premultiply(byte[] bgra)
	{
		var result = new byte[bgra.Length];
		for (int i = 0; i < bgra.Length; i += 4)
		{
			int a = bgra[i + 3];
			result[i] = (byte)(bgra[i] * a / 255);
			result[i + 1] = (byte)(bgra[i + 1] * a / 255);
			result[i + 2] = (byte)(bgra[i + 2] * a / 255);
			result[i + 3] = (byte)a;
		}
		return result;
	}
}
