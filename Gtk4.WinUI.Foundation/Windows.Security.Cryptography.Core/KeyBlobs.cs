using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using BigInteger = global::System.Numerics.BigInteger;

namespace Windows.Security.Cryptography.Core;

/// <summary>
/// DER encoding of the key formats WinRT names (PKCS#8, X.509 SubjectPublicKeyInfo, PKCS#1) and the BCRYPT RSA and ECC
/// blobs, written by hand because the netstandard2.0 System.Security.Cryptography has no Import/ExportPkcs8 members.
/// Capi1 and the full ECC blobs are not implemented.
/// </summary>
static class KeyBlobs
{
	const string RsaOid = "1.2.840.113549.1.1.1";
	const string EcOid = "1.2.840.10045.2.1";

	static readonly (string Oid, int Bits)[] _curves =
	{
		("1.2.840.10045.3.1.7", 256),
		("1.3.132.0.34", 384),
		("1.3.132.0.35", 521),
	};

	public static byte[] ExportPrivate(CryptographicKey key, CryptographicPrivateKeyBlobType type)
	{
		if (key.Asymmetric is RSA rsa)
		{
			var p = rsa.ExportParameters(true);
			switch (type)
			{
				case CryptographicPrivateKeyBlobType.Pkcs1RsaPrivateKey:
					return RsaPrivate(p);
				case CryptographicPrivateKeyBlobType.Pkcs8RawPrivateKeyInfo:
					return Der.Sequence(Der.Integer(new byte[] { 0 }), Der.Sequence(Der.Oid(RsaOid), Der.Null()),
						Der.Octets(RsaPrivate(p)));
				case CryptographicPrivateKeyBlobType.BCryptPrivateKey:
					return BCryptRsa(p, true);
			}
		}
		else if (key.Asymmetric is ECDsa ec)
		{
			var p = ec.ExportParameters(true);
			switch (type)
			{
				case CryptographicPrivateKeyBlobType.Pkcs8RawPrivateKeyInfo:
					var point = Point(p);
					var inner = Der.Sequence(Der.Integer(new byte[] { 1 }), Der.Octets(p.D!),
						Der.Context(1, Der.BitString(point)));
					return Der.Sequence(Der.Integer(new byte[] { 0 }),
						Der.Sequence(Der.Oid(EcOid), Der.Oid(CurveOid(ec.KeySize))), Der.Octets(inner));
				case CryptographicPrivateKeyBlobType.BCryptPrivateKey:
					return BCryptEc(p, ec.KeySize, true);
			}
		}
		throw new NotSupportedException("The private key blob type " + type + " is not implemented for this key.");
	}

	public static byte[] ExportPublic(CryptographicKey key, CryptographicPublicKeyBlobType type)
	{
		if (key.Asymmetric is RSA rsa)
		{
			var p = rsa.ExportParameters(false);
			switch (type)
			{
				case CryptographicPublicKeyBlobType.Pkcs1RsaPublicKey:
					return RsaPublic(p);
				case CryptographicPublicKeyBlobType.X509SubjectPublicKeyInfo:
					return Der.Sequence(Der.Sequence(Der.Oid(RsaOid), Der.Null()), Der.BitString(RsaPublic(p)));
				case CryptographicPublicKeyBlobType.BCryptPublicKey:
					return BCryptRsa(p, false);
			}
		}
		else if (key.Asymmetric is ECDsa ec)
		{
			var p = ec.ExportParameters(false);
			switch (type)
			{
				case CryptographicPublicKeyBlobType.X509SubjectPublicKeyInfo:
					return Der.Sequence(Der.Sequence(Der.Oid(EcOid), Der.Oid(CurveOid(ec.KeySize))),
						Der.BitString(Point(p)));
				case CryptographicPublicKeyBlobType.BCryptPublicKey:
					return BCryptEc(p, ec.KeySize, false);
			}
		}
		throw new NotSupportedException("The public key blob type " + type + " is not implemented for this key.");
	}

	public static RSA ImportRsa(byte[] blob, CryptographicPrivateKeyBlobType type)
	{
		RSAParameters p;
		switch (type)
		{
			case CryptographicPrivateKeyBlobType.Pkcs1RsaPrivateKey:
				p = ParseRsaPrivate(new Der(blob).ReadSequence());
				break;
			case CryptographicPrivateKeyBlobType.Pkcs8RawPrivateKeyInfo:
				var info = new Der(blob).ReadSequence();
				info.ReadInteger();
				var alg = info.ReadSequence();
				RequireOid(alg.ReadOid(), RsaOid);
				p = ParseRsaPrivate(new Der(info.ReadOctets()).ReadSequence());
				break;
			case CryptographicPrivateKeyBlobType.BCryptPrivateKey:
				p = ParseBCryptRsa(blob, true);
				break;
			default:
				throw new NotSupportedException("The private key blob type " + type + " is not implemented.");
		}
		return FromParameters(p);
	}

	public static RSA ImportRsaPublic(byte[] blob, CryptographicPublicKeyBlobType type)
	{
		RSAParameters p;
		switch (type)
		{
			case CryptographicPublicKeyBlobType.Pkcs1RsaPublicKey:
				p = ParseRsaPublic(new Der(blob).ReadSequence());
				break;
			case CryptographicPublicKeyBlobType.X509SubjectPublicKeyInfo:
				var info = new Der(blob).ReadSequence();
				var alg = info.ReadSequence();
				RequireOid(alg.ReadOid(), RsaOid);
				p = ParseRsaPublic(new Der(info.ReadBitString()).ReadSequence());
				break;
			case CryptographicPublicKeyBlobType.BCryptPublicKey:
				p = ParseBCryptRsa(blob, false);
				break;
			default:
				throw new NotSupportedException("The public key blob type " + type + " is not implemented.");
		}
		return FromParameters(p);
	}

	public static ECDsa ImportEc(byte[] blob, CryptographicPrivateKeyBlobType type)
	{
		switch (type)
		{
			case CryptographicPrivateKeyBlobType.Pkcs8RawPrivateKeyInfo:
				var info = new Der(blob).ReadSequence();
				info.ReadInteger();
				var alg = info.ReadSequence();
				RequireOid(alg.ReadOid(), EcOid);
				var bits = CurveBits(alg.ReadOid());
				var inner = new Der(info.ReadOctets()).ReadSequence();
				inner.ReadInteger();
				var d = inner.ReadOctets();
				var point = inner.TryReadContext(1) ?? throw new NotSupportedException(
					"A private EC key without its public point is not supported.");
				var q = new Der(point).ReadBitString();
				return FromEc(bits, q, d);
			case CryptographicPrivateKeyBlobType.BCryptPrivateKey:
				return ParseBCryptEc(blob, true);
			default:
				throw new NotSupportedException("The private key blob type " + type + " is not implemented.");
		}
	}

	public static ECDsa ImportEcPublic(byte[] blob, CryptographicPublicKeyBlobType type)
	{
		switch (type)
		{
			case CryptographicPublicKeyBlobType.X509SubjectPublicKeyInfo:
				var info = new Der(blob).ReadSequence();
				var alg = info.ReadSequence();
				RequireOid(alg.ReadOid(), EcOid);
				var bits = CurveBits(alg.ReadOid());
				return FromEc(bits, info.ReadBitString(), null);
			case CryptographicPublicKeyBlobType.BCryptPublicKey:
				return ParseBCryptEc(blob, false);
			default:
				throw new NotSupportedException("The public key blob type " + type + " is not implemented.");
		}
	}

	/// <summary>True when the blob is an RSA (rather than an EC) PKCS#8 or SPKI structure.</summary>
	public static bool IsRsa(byte[] blob, bool pkcs8)
	{
		var outer = new Der(blob).ReadSequence();
		if (pkcs8)
			outer.ReadInteger();
		return outer.ReadSequence().ReadOid() == RsaOid;
	}

	static ECCurve Curve(int bits) =>
		bits == 256 ? ECCurve.NamedCurves.nistP256 : bits == 384 ? ECCurve.NamedCurves.nistP384
		: bits == 521 ? ECCurve.NamedCurves.nistP521 : throw new NotSupportedException("The curve is not supported.");

	static string CurveOid(int bits) => _curves.First(c => c.Bits == bits).Oid;

	static int CurveBits(string oid)
	{
		foreach (var c in _curves)
			if (c.Oid == oid)
				return c.Bits;
		throw new NotSupportedException("The curve " + oid + " is not supported (P-256, P-384 and P-521 are).");
	}

	static ECDsa FromEc(int bits, byte[] point, byte[]? d)
	{
		var size = (bits + 7) / 8;
		if (point.Length != 1 + 2 * size || point[0] != 4)
			throw new ArgumentException("The EC point is not an uncompressed point of the curve.");
		var p = new ECParameters
		{
			Curve = Curve(bits),
			Q = new ECPoint { X = point.Skip(1).Take(size).ToArray(), Y = point.Skip(1 + size).ToArray() },
			D = d == null ? null : Pad(d, size),
		};
		return ECDsa.Create(p) ?? throw new CryptographicException("The EC key could not be created.");
	}

	static byte[] Point(ECParameters p) =>
		new byte[] { 4 }.Concat(p.Q.X!).Concat(p.Q.Y!).ToArray();

	static void RequireOid(string actual, string expected)
	{
		if (actual != expected)
			throw new ArgumentException("The key blob is for another algorithm (" + actual + ").");
	}

	static RSA FromParameters(RSAParameters p)
	{
		var rsa = RSA.Create();
		try
		{
			rsa.ImportParameters(p);
			return rsa;
		}
		catch (Exception)
		{
			rsa.Dispose();
			throw;
		}
	}

	static byte[] RsaPublic(RSAParameters p) => Der.Sequence(Der.Integer(p.Modulus!), Der.Integer(p.Exponent!));

	static byte[] RsaPrivate(RSAParameters p) => Der.Sequence(Der.Integer(new byte[] { 0 }), Der.Integer(p.Modulus!),
		Der.Integer(p.Exponent!), Der.Integer(p.D!), Der.Integer(p.P!), Der.Integer(p.Q!), Der.Integer(p.DP!),
		Der.Integer(p.DQ!), Der.Integer(p.InverseQ!));

	static RSAParameters ParseRsaPublic(Der seq) => new RSAParameters { Modulus = seq.ReadInteger(), Exponent = seq.ReadInteger() };

	static RSAParameters ParseRsaPrivate(Der seq)
	{
		seq.ReadInteger();
		var n = seq.ReadInteger();
		var e = seq.ReadInteger();
		var d = seq.ReadInteger();
		var p = seq.ReadInteger();
		var q = seq.ReadInteger();
		var dp = seq.ReadInteger();
		var dq = seq.ReadInteger();
		var iq = seq.ReadInteger();
		var half = (n.Length + 1) / 2;
		return new RSAParameters
		{
			Modulus = n,
			Exponent = e,
			D = Pad(d, n.Length),
			P = Pad(p, half),
			Q = Pad(q, half),
			DP = Pad(dp, half),
			DQ = Pad(dq, half),
			InverseQ = Pad(iq, half),
		};
	}

	/// <summary>BCRYPT_RSAKEY_BLOB: magic, bit length, three or five sizes, then big-endian e, n (and p, q).</summary>
	static byte[] BCryptRsa(RSAParameters p, bool isPrivate)
	{
		var n = p.Modulus!;
		var e = Der.Trim(p.Exponent!);
		var output = new MemoryStream();
		UInt32(output, isPrivate ? 0x32415352u : 0x31415352u);
		UInt32(output, (uint)(n.Length * 8));
		UInt32(output, (uint)e.Length);
		UInt32(output, (uint)n.Length);
		UInt32(output, isPrivate ? (uint)p.P!.Length : 0);
		UInt32(output, isPrivate ? (uint)p.Q!.Length : 0);
		output.Write(e, 0, e.Length);
		output.Write(n, 0, n.Length);
		if (isPrivate)
		{
			output.Write(p.P!, 0, p.P!.Length);
			output.Write(p.Q!, 0, p.Q!.Length);
		}
		return output.ToArray();
	}

	static RSAParameters ParseBCryptRsa(byte[] blob, bool isPrivate)
	{
		if (blob.Length < 24)
			throw new ArgumentException("The key blob is too short.");
		var magic = ReadUInt32(blob, 0);
		if (magic != (isPrivate ? 0x32415352u : 0x31415352u))
			throw new ArgumentException("The key blob is not a BCRYPT RSA " + (isPrivate ? "private" : "public") + " key.");
		int e = (int)ReadUInt32(blob, 8), n = (int)ReadUInt32(blob, 12), p = (int)ReadUInt32(blob, 16), q = (int)ReadUInt32(blob, 20);
		var offset = 24;
		var result = new RSAParameters { Exponent = Take(blob, ref offset, e), Modulus = Take(blob, ref offset, n) };
		if (!isPrivate)
			return result;
		result.P = Take(blob, ref offset, p);
		result.Q = Take(blob, ref offset, q);
		// A BCRYPT_RSAPRIVATE_BLOB has no CRT exponents or d (those are in the FULL blob): compute them.
		var bp = ToBig(result.P);
		var bq = ToBig(result.Q);
		var phi = (bp - 1) * (bq - 1);
		var d = ModInverse(ToBig(result.Exponent), phi);
		var half = result.P.Length;
		result.D = Pad(FromBig(d), n);
		result.DP = Pad(FromBig(d % (bp - 1)), half);
		result.DQ = Pad(FromBig(d % (bq - 1)), half);
		result.InverseQ = Pad(FromBig(ModInverse(bq, bp)), half);
		return result;
	}

	static byte[] BCryptEc(ECParameters p, int bits, bool isPrivate)
	{
		var size = (bits + 7) / 8;
		var output = new MemoryStream();
		UInt32(output, EcMagic(bits, isPrivate));
		UInt32(output, (uint)size);
		Write(output, Pad(p.Q.X!, size));
		Write(output, Pad(p.Q.Y!, size));
		if (isPrivate)
			Write(output, Pad(p.D!, size));
		return output.ToArray();
	}

	static ECDsa ParseBCryptEc(byte[] blob, bool isPrivate)
	{
		if (blob.Length < 8)
			throw new ArgumentException("The key blob is too short.");
		var magic = ReadUInt32(blob, 0);
		var size = (int)ReadUInt32(blob, 4);
		var bits = size == 32 ? 256 : size == 48 ? 384 : size == 66 ? 521 : throw new NotSupportedException("The curve is not supported.");
		if (magic != EcMagic(bits, isPrivate) || blob.Length != 8 + size * (isPrivate ? 3 : 2))
			throw new ArgumentException("The key blob is not a BCRYPT ECC " + (isPrivate ? "private" : "public") + " key.");
		var point = new byte[] { 4 }.Concat(blob.Skip(8).Take(size * 2)).ToArray();
		return FromEc(bits, point, isPrivate ? blob.Skip(8 + size * 2).ToArray() : null);
	}

	static uint EcMagic(int bits, bool isPrivate) =>
		(bits == 256 ? 0x31534345u : bits == 384 ? 0x33534345u : 0x35534345u) + (isPrivate ? 0x01000000u : 0);

	static BigInteger ToBig(byte[] bigEndian) => new BigInteger(Reverse(bigEndian).Concat(new byte[] { 0 }).ToArray());

	static byte[] FromBig(BigInteger value) => Reverse(value.ToByteArray()).SkipWhile(b => b == 0).ToArray();

	static BigInteger ModInverse(BigInteger a, BigInteger m)
	{
		BigInteger g = m, x = 0, y = 1, aa = a % m;
		while (aa != 0)
		{
			var q = g / aa;
			(g, aa) = (aa, g - q * aa);
			(x, y) = (y, x - q * y);
		}
		var result = x % m;
		return result < 0 ? result + m : result;
	}

	static byte[] Reverse(byte[] value) => value.Reverse().ToArray();

	static byte[] Take(byte[] blob, ref int offset, int count)
	{
		if (count < 0 || offset + count > blob.Length)
			throw new ArgumentException("The key blob is truncated.");
		var result = new byte[count];
		Buffer.BlockCopy(blob, offset, result, 0, count);
		offset += count;
		return result;
	}

	static void Write(Stream stream, byte[] bytes) => stream.Write(bytes, 0, bytes.Length);

	static void UInt32(Stream stream, uint value) =>
		Write(stream, new[] { (byte)value, (byte)(value >> 8), (byte)(value >> 16), (byte)(value >> 24) });

	static uint ReadUInt32(byte[] blob, int offset) =>
		(uint)(blob[offset] | blob[offset + 1] << 8 | blob[offset + 2] << 16 | blob[offset + 3] << 24);

	/// <summary>Left-pads (or trims leading zeros of) an unsigned big-endian value to the length.</summary>
	static byte[] Pad(byte[] value, int length)
	{
		if (value.Length == length)
			return value;
		if (value.Length > length)
		{
			var extra = value.Length - length;
			if (value.Take(extra).Any(b => b != 0))
				throw new ArgumentException("The key value is longer than its field.");
			return value.Skip(extra).ToArray();
		}
		var result = new byte[length];
		Buffer.BlockCopy(value, 0, result, length - value.Length, value.Length);
		return result;
	}
}

/// <summary>A minimal DER writer (static members) and reader (an instance over a sequence).</summary>
sealed class Der
{
	readonly byte[] _data;
	int _pos;

	public Der(byte[] data)
	{
		_data = data;
	}

	public static byte[] Trim(byte[] value)
	{
		var skip = 0;
		while (skip < value.Length - 1 && value[skip] == 0)
			skip++;
		return skip == 0 ? value : value.Skip(skip).ToArray();
	}

	public static byte[] Sequence(params byte[][] parts) => Tlv(0x30, parts.SelectMany(p => p).ToArray());

	public static byte[] Integer(byte[] unsignedBigEndian)
	{
		var value = Trim(unsignedBigEndian);
		return Tlv(0x02, value[0] >= 0x80 ? new byte[] { 0 }.Concat(value).ToArray() : value);
	}

	public static byte[] Octets(byte[] value) => Tlv(0x04, value);

	public static byte[] BitString(byte[] value) => Tlv(0x03, new byte[] { 0 }.Concat(value).ToArray());

	public static byte[] Null() => new byte[] { 0x05, 0 };

	public static byte[] Context(int number, byte[] content) => Tlv((byte)(0xA0 | number), content);

	public static byte[] Oid(string oid)
	{
		var parts = oid.Split('.').Select(long.Parse).ToArray();
		var bytes = new List<byte> { (byte)(parts[0] * 40 + parts[1]) };
		foreach (var part in parts.Skip(2))
		{
			var chunk = new Stack<byte>();
			var v = part;
			chunk.Push((byte)(v & 0x7F));
			while ((v >>= 7) > 0)
				chunk.Push((byte)(0x80 | (v & 0x7F)));
			bytes.AddRange(chunk);
		}
		return Tlv(0x06, bytes.ToArray());
	}

	static byte[] Tlv(byte tag, byte[] content)
	{
		var header = new List<byte> { tag };
		if (content.Length < 0x80)
			header.Add((byte)content.Length);
		else
		{
			var length = new Stack<byte>();
			for (var n = content.Length; n > 0; n >>= 8)
				length.Push((byte)n);
			header.Add((byte)(0x80 | length.Count));
			header.AddRange(length);
		}
		return header.Concat(content).ToArray();
	}

	byte[] Read(byte tag)
	{
		var content = Next(tag);
		return content ?? throw new ArgumentException("The key blob is not valid DER.");
	}

	byte[]? Next(byte tag)
	{
		if (_pos + 2 > _data.Length || _data[_pos] != tag)
			return null;
		var length = _data[_pos + 1];
		var start = _pos + 2;
		if (length >= 0x80)
		{
			var count = length & 0x7F;
			if (count == 0 || count > 4 || start + count > _data.Length)
				throw new ArgumentException("The key blob is not valid DER.");
			length = 0;
			var n = 0;
			for (var i = 0; i < count; i++)
				n = n << 8 | _data[start + i];
			start += count;
			if (n < 0 || start + n > _data.Length)
				throw new ArgumentException("The key blob is not valid DER.");
			_pos = start + n;
			return Slice(start, n);
		}
		if (start + length > _data.Length)
			throw new ArgumentException("The key blob is not valid DER.");
		_pos = start + length;
		return Slice(start, length);
	}

	byte[] Slice(int start, int length)
	{
		var result = new byte[length];
		Buffer.BlockCopy(_data, start, result, 0, length);
		return result;
	}

	public Der ReadSequence() => new Der(Read(0x30));

	public byte[] ReadInteger() => Trim(Read(0x02));

	public byte[] ReadOctets() => Read(0x04);

	public byte[] ReadBitString() => Read(0x03).Skip(1).ToArray();

	public byte[]? TryReadContext(int number) => Next((byte)(0xA0 | number));

	public string ReadOid()
	{
		var bytes = Read(0x06);
		var parts = new List<long> { bytes[0] / 40, bytes[0] % 40 };
		long value = 0;
		foreach (var b in bytes.Skip(1))
		{
			value = value << 7 | (long)(b & 0x7F);
			if ((b & 0x80) == 0)
			{
				parts.Add(value);
				value = 0;
			}
		}
		return string.Join(".", parts);
	}
}
