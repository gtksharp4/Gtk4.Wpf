using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace System.Windows;

/// <summary>
/// Reads the Win32 icon of an executable (the csproj <c>ApplicationIcon</c>: an RT_GROUP_ICON resource and its
/// RT_ICON frames in the PE <c>.rsrc</c> section) without P/Invoke, so it works on every platform.
/// </summary>
internal static class ApplicationIconResource
{
	const int RtIcon = 3;
	const int RtGroupIcon = 14;

	/// <summary>One decoded icon frame: straight BGRA pixels, or an embedded PNG when <see cref="Png"/> is set.</summary>
	internal sealed class Frame
	{
		internal int Width;
		internal int Height;
		internal byte[]? Bgra;
		internal byte[]? Png;
	}

	/// <summary>The frame of the first group icon of <paramref name="path"/> that best fits <paramref name="size"/>.</summary>
	internal static Frame? Read(string path, int size)
	{
		try
		{
			using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
				FileShare.ReadWrite | FileShare.Delete);
			var section = ReadResourceSection(stream, out int dirOffset, out int sectionRva);
			if (section == null)
				return null;
			var groups = FindResources(section, dirOffset, sectionRva, RtGroupIcon);
			if (groups.Count == 0)
				return null;
			var icons = FindResources(section, dirOffset, sectionRva, RtIcon);
			return PickFrame(groups, icons, size);
		}
		catch (Exception ex) when (ex is IOException or IndexOutOfRangeException or ArgumentException
			or UnauthorizedAccessException)
		{
			return null;
		}
	}

	// Locates the resource directory of a PE file (data directory 2) and returns the raw bytes of its section.
	static byte[]? ReadResourceSection(Stream stream, out int dirOffset, out int sectionRva)
	{
		dirOffset = 0;
		sectionRva = 0;
		var dos = new byte[64];
		if (stream.Read(dos, 0, 64) != 64 || dos[0] != 'M' || dos[1] != 'Z')
			return null;
		int pe = (int)U32(dos, 0x3C);
		stream.Position = pe;
		var head = new byte[24 + 240];
		int read = stream.Read(head, 0, head.Length);
		if (read < 24 + 96 || head[0] != 'P' || head[1] != 'E')
			return null;
		int sections = U16(head, 6);
		int optionalSize = U16(head, 20);
		bool pe32Plus = U16(head, 24) == 0x20B;
		int directories = 24 + (pe32Plus ? 112 : 96);
		int resourceEntry = directories + 2 * 8;
		if (resourceEntry + 8 > read)
			return null;
		int resourceRva = (int)U32(head, resourceEntry);
		if (resourceRva == 0 || U32(head, resourceEntry + 4) == 0)
			return null;

		stream.Position = pe + 24 + optionalSize;
		var table = new byte[sections * 40];
		if (stream.Read(table, 0, table.Length) != table.Length)
			return null;
		for (int i = 0; i < sections; i++)
		{
			int o = i * 40;
			int virtualSize = (int)U32(table, o + 8), rva = (int)U32(table, o + 12);
			int rawSize = (int)U32(table, o + 16), rawOffset = (int)U32(table, o + 20);
			if (resourceRva < rva || resourceRva >= rva + Math.Max(virtualSize, rawSize) || rawSize <= 0)
				continue;
			var raw = new byte[rawSize];
			stream.Position = rawOffset;
			int total = 0;
			while (total < rawSize)
			{
				int n = stream.Read(raw, total, rawSize - total);
				if (n <= 0)
					break;
				total += n;
			}
			dirOffset = resourceRva - rva;
			sectionRva = rva;
			return raw;
		}
		return null;
	}

	static Frame? PickFrame(List<(int Id, byte[] Data)> groups, List<(int Id, byte[] Data)> icons, int size)
	{
		var group = groups[0].Data;
		if (group.Length < 6)
			return null;
		int count = U16(group, 4);
		var frames = new List<(int Size, int Bpp, int Id)>();
		for (int i = 0; i < count && 6 + (i + 1) * 14 <= group.Length; i++)
		{
			int o = 6 + i * 14;
			int w = group[o] == 0 ? 256 : group[o];
			frames.Add((w, U16(group, o + 6), U16(group, o + 12)));
		}
		// Exact size with the most colours; otherwise the smallest frame above it, otherwise the largest below.
		var ordered = frames.OrderBy(f => Rank(f.Size, size)).ThenByDescending(f => f.Bpp);
		foreach (var candidate in ordered)
		{
			foreach (var icon in icons)
			{
				if (icon.Id != candidate.Id)
					continue;
				var frame = Decode(icon.Data);
				if (frame != null)
					return frame;
			}
		}
		return null;
	}

	static int Rank(int frameSize, int wanted) =>
		frameSize == wanted ? 0 : frameSize > wanted ? frameSize - wanted : 10000 + wanted - frameSize;

	/// <summary>Decodes an RT_ICON payload: a PNG, or a DIB (BITMAPINFOHEADER, pixels, 1 bpp AND mask).</summary>
	internal static Frame? Decode(byte[] data)
	{
		if (data.Length > 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
			return new Frame { Png = data };
		if (data.Length < 40)
			return null;
		int headerSize = (int)U32(data, 0);
		int width = (int)U32(data, 4);
		int height = (int)U32(data, 8) / 2;
		int bpp = U16(data, 14);
		int colors = (int)U32(data, 32);
		if (headerSize < 40 || width <= 0 || height <= 0 || width > 1024 || height > 1024)
			return null;
		if (bpp != 1 && bpp != 4 && bpp != 8 && bpp != 24 && bpp != 32)
			return null;
		if (colors == 0 && bpp <= 8)
			colors = 1 << bpp;
		int paletteOffset = headerSize;
		int pixelOffset = paletteOffset + (bpp <= 8 ? colors * 4 : 0);
		int stride = ((width * bpp + 31) / 32) * 4;
		int maskStride = ((width + 31) / 32) * 4;
		int maskOffset = pixelOffset + stride * height;
		if (pixelOffset + stride * height > data.Length)
			return null;

		var bgra = new byte[width * height * 4];
		bool hasAlpha = false;
		for (int y = 0; y < height; y++)
		{
			int row = pixelOffset + (height - 1 - y) * stride;
			for (int x = 0; x < width; x++)
			{
				int d = (y * width + x) * 4;
				switch (bpp)
				{
					case 32:
						Array.Copy(data, row + x * 4, bgra, d, 4);
						hasAlpha |= bgra[d + 3] != 0;
						break;
					case 24:
						Array.Copy(data, row + x * 3, bgra, d, 3);
						bgra[d + 3] = 255;
						break;
					default:
					{
						int bit = x * bpp;
						int index = (data[row + bit / 8] >> (8 - bpp - bit % 8)) & ((1 << bpp) - 1);
						int p = paletteOffset + index * 4;
						if (p + 3 < data.Length)
							Array.Copy(data, p, bgra, d, 3);
						bgra[d + 3] = 255;
						break;
					}
				}
			}
		}

		// A 32 bpp frame whose alpha channel is all zero relies on the AND mask for transparency.
		if ((bpp != 32 || !hasAlpha) && maskOffset + maskStride * height <= data.Length)
		{
			for (int y = 0; y < height; y++)
			{
				int row = maskOffset + (height - 1 - y) * maskStride;
				for (int x = 0; x < width; x++)
				{
					bool transparent = (data[row + x / 8] & (0x80 >> (x % 8))) != 0;
					bgra[(y * width + x) * 4 + 3] = transparent ? (byte)0 : (byte)255;
				}
			}
		}
		return new Frame { Width = width, Height = height, Bgra = bgra };
	}

	// Walks type -> name -> language of the resource tree and returns every leaf of resource type `type`.
	static List<(int Id, byte[] Data)> FindResources(byte[] rsrc, int dir, int rsrcRva, int type)
	{
		var result = new List<(int, byte[])>();
		foreach (var (typeId, typeOffset) in Entries(rsrc, dir))
		{
			if (typeId != type || !IsDirectory(typeOffset))
				continue;
			foreach (var (nameId, nameOffset) in Entries(rsrc, dir + (typeOffset & 0x7FFFFFFF)))
			{
				int leaf = nameOffset;
				if (IsDirectory(nameOffset))
				{
					var languages = Entries(rsrc, dir + (nameOffset & 0x7FFFFFFF));
					if (languages.Count == 0)
						continue;
					leaf = languages[0].Offset;
				}
				int dataEntry = dir + (leaf & 0x7FFFFFFF);
				int dataRva = (int)U32(rsrc, dataEntry);
				int dataSize = (int)U32(rsrc, dataEntry + 4);
				int start = dataRva - rsrcRva;
				if (start < 0 || dataSize < 0 || start + dataSize > rsrc.Length)
					continue;
				var bytes = new byte[dataSize];
				Array.Copy(rsrc, start, bytes, 0, dataSize);
				result.Add((nameId, bytes));
			}
		}
		return result;
	}

	static bool IsDirectory(int offset) => offset < 0;

	static List<(int Id, int Offset)> Entries(byte[] rsrc, int directory)
	{
		var list = new List<(int, int)>();
		int count = U16(rsrc, directory + 12) + U16(rsrc, directory + 14);
		for (int i = 0; i < count; i++)
		{
			int o = directory + 16 + i * 8;
			if (o + 8 > rsrc.Length)
				break;
			list.Add(((int)U32(rsrc, o), (int)U32(rsrc, o + 4)));
		}
		return list;
	}

	static int U16(byte[] b, int o) => b[o] | b[o + 1] << 8;

	static uint U32(byte[] b, int o) => (uint)(b[o] | b[o + 1] << 8 | b[o + 2] << 16 | b[o + 3] << 24);
}
