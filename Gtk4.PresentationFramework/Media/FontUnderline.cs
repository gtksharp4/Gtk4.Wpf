using System.Runtime.InteropServices;

namespace System.Windows.Media;

/// <summary>
/// The underline offset and thickness a font states in its post table, which WPF draws a TextDecoration with.
/// Pango's own FontMetrics are not the table's values (a rounded fallback on some backends), so the HarfBuzz font
/// behind the Pango font is asked; its scale is the em size in Pango units.
/// </summary>
static class FontUnderline
{
	const int PangoScale = 1024;
	const uint UnderlineSize = 0x756e6473; // 'unds'
	const uint UnderlineOffset = 0x756e646f; // 'undo'

	delegate IntPtr GetHbFont(IntPtr font);

	delegate int GetPosition(IntPtr hbFont, uint tag, out int position);

	delegate void GetScale(IntPtr hbFont, out int x, out int y);

	static readonly object Gate = new object();
	static bool _loaded;
	static GetHbFont? _hbFont;
	static GetPosition? _position;
	static GetScale? _scale;

	/// <summary>
	/// The underline centre relative to the baseline (negative below it) and its thickness, in pixels.
	/// Falls back to Pango's metrics when HarfBuzz cannot be reached.
	/// </summary>
	internal static (double Position, double Thickness) Measure(Pango.Font font)
	{
		if (TryFromHarfBuzz(font, out var result)) return result;
		var m = font.GetMetrics(null);
		return (m.UnderlinePosition / (double)PangoScale, m.UnderlineThickness / (double)PangoScale);
	}

	static bool TryFromHarfBuzz(Pango.Font font, out (double, double) result)
	{
		result = default;
		try
		{
			if (!Load()) return false;
			IntPtr hb = _hbFont!(font.Handle);
			if (hb == IntPtr.Zero) return false;
			_scale!(hb, out int em, out _);
			if (em <= 0) return false;
			if (_position!(hb, UnderlineOffset, out int offset) == 0 || _position(hb, UnderlineSize, out int size) == 0)
				return false;
			if (size <= 0) return false;
			result = (offset / (double)PangoScale, size / (double)PangoScale);
			return true;
		}
		catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException
			|| e is BadImageFormatException)
		{
			return false;
		}
	}

	static bool Load()
	{
		lock (Gate)
		{
			if (_loaded) return _position != null;
			_loaded = true;
			string[] pango, harfbuzz;
			if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			{
				pango = new[] { "pango-1.0-0.dll" };
				harfbuzz = new[] { "harfbuzz.dll", "libharfbuzz-0.dll" };
			}
			else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
			{
				pango = new[] { "libpango-1.0.0.dylib", "libpango-1.0.dylib" };
				harfbuzz = new[] { "libharfbuzz.0.dylib", "libharfbuzz.dylib" };
			}
			else
			{
				pango = new[] { "libpango-1.0.so.0" };
				harfbuzz = new[] { "libharfbuzz.so.0" };
			}
			var pangoLib = Open(pango);
			var hbLib = Open(harfbuzz);
			if (pangoLib == IntPtr.Zero || hbLib == IntPtr.Zero) return false;
			_hbFont = Bind<GetHbFont>(pangoLib, "pango_font_get_hb_font");
			_position = Bind<GetPosition>(hbLib, "hb_ot_metrics_get_position");
			_scale = Bind<GetScale>(hbLib, "hb_font_get_scale");
			if (_hbFont == null || _position == null || _scale == null) _position = null;
			return _position != null;
		}
	}

#if NETSTANDARD2_0
	static IntPtr Open(string[] names) => IntPtr.Zero;

	static T? Bind<T>(IntPtr library, string symbol) where T : class => null;
#else
	static IntPtr Open(string[] names)
	{
		foreach (var name in names)
			if (NativeLibrary.TryLoad(name, out var handle)) return handle;
		return IntPtr.Zero;
	}

	static T? Bind<T>(IntPtr library, string symbol) where T : class
	{
		return NativeLibrary.TryGetExport(library, symbol, out var address)
			? Marshal.GetDelegateForFunctionPointer<T>(address) : null;
	}
#endif
}
