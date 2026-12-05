using System;
using System.IO;

namespace Windows.Storage.FileProperties;

/// <summary>Reads the pixel size of PNG, JPEG, GIF and BMP files from their headers, without decoding the image.</summary>
static class ImageHeader
{
	public static bool TryReadSize(string path, out uint width, out uint height)
	{
		width = height = 0;
		try
		{
			using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			return TryReadSize(stream, out width, out height);
		}
		catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
		{
			return false;
		}
	}

	public static bool TryReadSize(Stream stream, out uint width, out uint height)
	{
		width = height = 0;
		var head = new byte[32];
		int n = Fill(stream, head);
		if (n >= 24 && head[0] == 0x89 && head[1] == 'P' && head[2] == 'N' && head[3] == 'G')
		{
			width = BigEndian(head, 16);
			height = BigEndian(head, 20);
			return width > 0 && height > 0;
		}
		if (n >= 10 && head[0] == 'G' && head[1] == 'I' && head[2] == 'F')
		{
			width = (uint)(head[6] | (head[7] << 8));
			height = (uint)(head[8] | (head[9] << 8));
			return width > 0 && height > 0;
		}
		if (n >= 26 && head[0] == 'B' && head[1] == 'M')
		{
			int headerSize = head[14] | (head[15] << 8) | (head[16] << 16) | (head[17] << 24);
			if (headerSize == 12)
			{
				width = (uint)(head[18] | (head[19] << 8));
				height = (uint)(head[20] | (head[21] << 8));
			}
			else
			{
				int w = head[18] | (head[19] << 8) | (head[20] << 16) | (head[21] << 24);
				int h = head[22] | (head[23] << 8) | (head[24] << 16) | (head[25] << 24);
				width = (uint)Math.Abs(w);
				height = (uint)Math.Abs(h);
			}
			return width > 0 && height > 0;
		}
		if (n >= 3 && head[0] == 0xFF && head[1] == 0xD8)
			return TryReadJpeg(stream, out width, out height);
		return false;
	}

	static bool TryReadJpeg(Stream stream, out uint width, out uint height)
	{
		width = height = 0;
		stream.Position = 2;
		while (true)
		{
			int b = stream.ReadByte();
			while (b != 0xFF && b >= 0)
				b = stream.ReadByte();
			int marker;
			do
				marker = stream.ReadByte();
			while (marker == 0xFF);
			if (marker < 0)
				return false;
			if (marker == 0xD8 || marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
				continue;
			int hi = stream.ReadByte(), lo = stream.ReadByte();
			if (lo < 0)
				return false;
			int length = (hi << 8) | lo;
			bool startOfFrame = marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC;
			if (startOfFrame)
			{
				var frame = new byte[5];
				if (Fill(stream, frame) < 5)
					return false;
				height = (uint)((frame[1] << 8) | frame[2]);
				width = (uint)((frame[3] << 8) | frame[4]);
				return width > 0 && height > 0;
			}
			stream.Seek(length - 2, SeekOrigin.Current);
		}
	}

	static int Fill(Stream stream, byte[] buffer)
	{
		int total = 0;
		while (total < buffer.Length)
		{
			int read = stream.Read(buffer, total, buffer.Length - total);
			if (read == 0)
				break;
			total += read;
		}
		return total;
	}

	static uint BigEndian(byte[] b, int at) =>
		((uint)b[at] << 24) | ((uint)b[at + 1] << 16) | ((uint)b[at + 2] << 8) | b[at + 3];
}
