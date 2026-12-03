using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

namespace Gtk4.WinUI.Tests.Pixels;

/// <summary>An opaque-or-not 8-bit image in straight RGBA, loaded from a PNG (GDK decodes it) or built in memory.</summary>
sealed class RgbaImage
{
	delegate IntPtr LoadFn(IntPtr utf8Path, IntPtr error);

	delegate int IntFn(IntPtr a);

	delegate void DownloadFn(IntPtr texture, IntPtr data, nuint stride);

	delegate void UnrefFn(IntPtr obj);

	readonly byte[] _rgba;

	public RgbaImage(int width, int height, byte[] rgba)
	{
		Width = width;
		Height = height;
		_rgba = rgba;
	}

	public int Width { get; }

	public int Height { get; }

	static T Fn<T>(IntPtr lib, string symbol) where T : Delegate =>
		Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(lib, symbol));

	/// <summary>Reads a PNG through GDK (the GTK native library is already loaded by the fixture).</summary>
	public static RgbaImage Load(string path)
	{
		var gtk = NativeLibrary.Load(
			RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "gtk-4-1.dll"
			: RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "libgtk-4.1.dylib" : "libgtk-4.so.1");
		var gobject = NativeLibrary.Load(
			RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "gobject-2.0-0.dll"
			: RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "libgobject-2.0.0.dylib" : "libgobject-2.0.so.0");
		var utf8 = Marshal.StringToCoTaskMemUTF8(path);
		IntPtr texture;
		try
		{
			texture = Fn<LoadFn>(gtk, "gdk_texture_new_from_filename")(utf8, IntPtr.Zero);
		}
		finally
		{
			Marshal.FreeCoTaskMem(utf8);
		}

		if (texture == IntPtr.Zero)
		{
			throw new InvalidOperationException("GDK could not load " + path);
		}

		try
		{
			int w = Fn<IntFn>(gtk, "gdk_texture_get_width")(texture);
			int h = Fn<IntFn>(gtk, "gdk_texture_get_height")(texture);
			var data = new byte[w * h * 4];
			var pinned = GCHandle.Alloc(data, GCHandleType.Pinned);
			try
			{
				Fn<DownloadFn>(gtk, "gdk_texture_download")(texture, pinned.AddrOfPinnedObject(), (nuint)(w * 4));
			}
			finally
			{
				pinned.Free();
			}

			return FromPremultipliedBgra(w, h, data);
		}
		finally
		{
			Fn<UnrefFn>(gobject, "g_object_unref")(texture);
		}
	}

	/// <summary>Converts GDK's default memory layout (premultiplied BGRA) to straight RGBA.</summary>
	public static RgbaImage FromPremultipliedBgra(int width, int height, byte[] bgra)
	{
		var rgba = new byte[bgra.Length];
		for (var i = 0; i < bgra.Length; i += 4)
		{
			var a = bgra[i + 3];
			byte Un(byte c) => a == 0 ? (byte)0 : (byte)Math.Min(255, (c * 255 + a / 2) / a);
			rgba[i] = Un(bgra[i + 2]);
			rgba[i + 1] = Un(bgra[i + 1]);
			rgba[i + 2] = Un(bgra[i]);
			rgba[i + 3] = a;
		}

		return new RgbaImage(width, height, rgba);
	}

	public (byte R, byte G, byte B, byte A) At(int x, int y)
	{
		var i = (y * Width + x) * 4;
		return (_rgba[i], _rgba[i + 1], _rgba[i + 2], _rgba[i + 3]);
	}

	/// <summary>The part of the image inside the rectangle (clipped to the image).</summary>
	public RgbaImage Crop(int x, int y, int width, int height)
	{
		var right = (int)Math.Min(Width, (long)x + width);
		var bottom = (int)Math.Min(Height, (long)y + height);
		x = Math.Max(0, x);
		y = Math.Max(0, y);
		width = Math.Max(0, right - x);
		height = Math.Max(0, bottom - y);
		var data = new byte[width * height * 4];
		for (var row = 0; row < height; row++)
		{
			Buffer.BlockCopy(_rgba, ((y + row) * Width + x) * 4, data, row * width * 4, width * 4);
		}

		return new RgbaImage(width, height, data);
	}

	/// <summary>Writes a non-interlaced 8-bit RGBA PNG.</summary>
	public void Save(string path)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
		var raw = new byte[(Width * 4 + 1) * Height];
		for (var row = 0; row < Height; row++)
		{
			Buffer.BlockCopy(_rgba, row * Width * 4, raw, row * (Width * 4 + 1) + 1, Width * 4);
		}

		byte[] deflated;
		using (var buffer = new MemoryStream())
		{
			buffer.WriteByte(0x78);
			buffer.WriteByte(0x9C);
			using (var deflate = new DeflateStream(buffer, CompressionLevel.Fastest, leaveOpen: true))
			{
				deflate.Write(raw, 0, raw.Length);
			}

			uint a = 1, b = 0;
			foreach (var v in raw)
			{
				a = (a + v) % 65521;
				b = (b + a) % 65521;
			}

			var adler = (b << 16) | a;
			buffer.Write(new[] { (byte)(adler >> 24), (byte)(adler >> 16), (byte)(adler >> 8), (byte)adler });
			deflated = buffer.ToArray();
		}

		using var file = File.Create(path);
		file.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
		var header = new byte[13];
		WriteBigEndian(header, 0, (uint)Width);
		WriteBigEndian(header, 4, (uint)Height);
		header[8] = 8;
		header[9] = 6;
		Chunk(file, "IHDR", header);
		Chunk(file, "IDAT", deflated);
		Chunk(file, "IEND", Array.Empty<byte>());
	}

	static void WriteBigEndian(byte[] to, int at, uint value)
	{
		to[at] = (byte)(value >> 24);
		to[at + 1] = (byte)(value >> 16);
		to[at + 2] = (byte)(value >> 8);
		to[at + 3] = (byte)value;
	}

	static void Chunk(Stream to, string type, byte[] data)
	{
		var length = new byte[4];
		WriteBigEndian(length, 0, (uint)data.Length);
		to.Write(length);
		var body = new byte[4 + data.Length];
		Encoding.ASCII.GetBytes(type, 0, 4, body, 0);
		Buffer.BlockCopy(data, 0, body, 4, data.Length);
		to.Write(body);
		var crc = new byte[4];
		WriteBigEndian(crc, 0, Crc32(body));
		to.Write(crc);
	}

	static readonly uint[] CrcTable = BuildCrcTable();

	static uint[] BuildCrcTable()
	{
		var table = new uint[256];
		for (uint n = 0; n < 256; n++)
		{
			var c = n;
			for (var k = 0; k < 8; k++)
			{
				c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
			}

			table[n] = c;
		}

		return table;
	}

	static uint Crc32(byte[] data)
	{
		var crc = 0xFFFFFFFFu;
		foreach (var b in data)
		{
			crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
		}

		return crc ^ 0xFFFFFFFFu;
	}
}
