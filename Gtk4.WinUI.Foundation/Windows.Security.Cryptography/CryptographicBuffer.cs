using System;
using System.Security.Cryptography;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using Windows.Storage.Streams;

namespace Windows.Security.Cryptography;

public enum BinaryStringEncoding
{
	Utf8 = 0,
	Utf16LE = 1,
	Utf16BE = 2,
}

/// <summary>Conversions between buffers, strings and byte arrays, and random data, over System.Security.Cryptography.</summary>
public static class CryptographicBuffer
{
	public static bool Compare(IBuffer object1, IBuffer object2)
	{
		var a = object1 == null ? Array.Empty<byte>() : object1.ToArray();
		var b = object2 == null ? Array.Empty<byte>() : object2.ToArray();
		if (a.Length != b.Length)
			return false;
		for (int i = 0; i < a.Length; i++)
			if (a[i] != b[i])
				return false;
		return true;
	}

	public static IBuffer GenerateRandom(uint length)
	{
		var bytes = new byte[length];
		using (var rng = RandomNumberGenerator.Create())
			rng.GetBytes(bytes);
		return bytes.AsBuffer();
	}

	public static uint GenerateRandomNumber()
	{
		var bytes = new byte[4];
		using (var rng = RandomNumberGenerator.Create())
			rng.GetBytes(bytes);
		return BitConverter.ToUInt32(bytes, 0);
	}

	public static IBuffer CreateFromByteArray(byte[] value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		return ((byte[])value.Clone()).AsBuffer();
	}

	/// <summary>Copies the buffer into a new array; an empty or null buffer gives an empty array.</summary>
	public static void CopyToByteArray(IBuffer buffer, out byte[] value)
	{
		value = buffer == null ? Array.Empty<byte>() : buffer.ToArray();
	}

	public static IBuffer DecodeFromHexString(string value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		if (value.Length % 2 != 0)
			throw new ArgumentException("A hexadecimal string has an even number of digits.", nameof(value));
		var bytes = new byte[value.Length / 2];
		for (int i = 0; i < bytes.Length; i++)
			bytes[i] = Convert.ToByte(value.Substring(i * 2, 2), 16);
		return bytes.AsBuffer();
	}

	/// <summary>Lower-case hexadecimal digits, as Windows writes them.</summary>
	public static string EncodeToHexString(IBuffer buffer)
	{
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		var bytes = buffer.ToArray();
		var sb = new StringBuilder(bytes.Length * 2);
		foreach (var b in bytes)
			sb.Append(b.ToString("x2"));
		return sb.ToString();
	}

	public static IBuffer DecodeFromBase64String(string value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		return Convert.FromBase64String(value).AsBuffer();
	}

	public static string EncodeToBase64String(IBuffer buffer)
	{
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		return Convert.ToBase64String(buffer.ToArray());
	}

	public static IBuffer ConvertStringToBinary(string value, BinaryStringEncoding encoding)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		return EncodingOf(encoding).GetBytes(value).AsBuffer();
	}

	public static string ConvertBinaryToString(BinaryStringEncoding encoding, IBuffer buffer)
	{
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		return EncodingOf(encoding).GetString(buffer.ToArray());
	}

	static Encoding EncodingOf(BinaryStringEncoding encoding)
	{
		switch (encoding)
		{
			case BinaryStringEncoding.Utf8:
				return new UTF8Encoding(false, true);
			case BinaryStringEncoding.Utf16LE:
				return new global::System.Text.UnicodeEncoding(false, false, true);
			case BinaryStringEncoding.Utf16BE:
				return new global::System.Text.UnicodeEncoding(true, false, true);
			default:
				throw new ArgumentOutOfRangeException(nameof(encoding));
		}
	}
}
