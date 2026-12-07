using System.IO;
using System;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using Windows.Storage.Streams;

namespace Windows.Security.Cryptography.Core;

public static class HashAlgorithmNames
{
	public static string Md5 => "MD5";

	public static string Sha1 => "SHA1";

	public static string Sha256 => "SHA256";

	public static string Sha384 => "SHA384";

	public static string Sha512 => "SHA512";
}

public static class MacAlgorithmNames
{
	public static string AesCmac => "AES_CMAC";

	public static string HmacMd5 => "HMAC_MD5";

	public static string HmacSha1 => "HMAC_SHA1";

	public static string HmacSha256 => "HMAC_SHA256";

	public static string HmacSha384 => "HMAC_SHA384";

	public static string HmacSha512 => "HMAC_SHA512";
}

/// <summary>An incremental hash or MAC; the value resets the state.</summary>
public sealed class CryptographicHash
{
	readonly Func<HashAlgorithm> _create;
	MemoryStream _data = new MemoryStream();

	internal CryptographicHash(Func<HashAlgorithm> create)
	{
		_create = create;
	}

	public void Append(IBuffer data)
	{
		if (data == null) throw new ArgumentNullException(nameof(data));
		var bytes = data.ToArray();
		_data.Write(bytes, 0, bytes.Length);
	}

	public IBuffer GetValueAndReset()
	{
		var bytes = _data.ToArray();
		_data = new MemoryStream();
		using (var algorithm = _create())
			return algorithm.ComputeHash(bytes).AsBuffer();
	}
}

/// <summary>MD5, SHA-1, SHA-256, SHA-384 and SHA-512 over System.Security.Cryptography.</summary>
public sealed class HashAlgorithmProvider
{
	HashAlgorithmProvider(string name, uint length)
	{
		AlgorithmName = name;
		HashLength = length;
	}

	public string AlgorithmName { get; }

	public uint HashLength { get; }

	public static HashAlgorithmProvider OpenAlgorithm(string algorithm)
	{
		if (algorithm == null) throw new ArgumentNullException(nameof(algorithm));
		using (var hash = Create(algorithm))
			return new HashAlgorithmProvider(algorithm, (uint)(hash.HashSize / 8));
	}

	public IBuffer HashData(IBuffer data)
	{
		if (data == null) throw new ArgumentNullException(nameof(data));
		using (var hash = Create(AlgorithmName))
			return hash.ComputeHash(data.ToArray()).AsBuffer();
	}

	public CryptographicHash CreateHash() => new CryptographicHash(() => Create(AlgorithmName));

	static HashAlgorithm Create(string name)
	{
		switch (name)
		{
			case "MD5":
				return MD5.Create();
			case "SHA1":
				return SHA1.Create();
			case "SHA256":
				return SHA256.Create();
			case "SHA384":
				return SHA384.Create();
			case "SHA512":
				return SHA512.Create();
			default:
				throw new ArgumentException("The hash algorithm '" + name + "' is not supported.", nameof(name));
		}
	}
}

/// <summary>A key of a MAC provider (key material and algorithm).</summary>
public sealed class CryptographicKey
{
	internal CryptographicKey(string algorithm, byte[] material)
	{
		Algorithm = algorithm;
		Material = material;
	}

	internal string Algorithm { get; }

	internal byte[] Material { get; }

	public uint KeySize => (uint)(Material.Length * 8);
}

/// <summary>The HMAC algorithms over System.Security.Cryptography; AES-CMAC is not implemented.</summary>
public sealed class MacAlgorithmProvider
{
	MacAlgorithmProvider(string name, uint length)
	{
		AlgorithmName = name;
		MacLength = length;
	}

	public string AlgorithmName { get; }

	public uint MacLength { get; }

	public static MacAlgorithmProvider OpenAlgorithm(string algorithm)
	{
		if (algorithm == null) throw new ArgumentNullException(nameof(algorithm));
		using (var mac = Create(algorithm, new byte[1]))
			return new MacAlgorithmProvider(algorithm, (uint)(mac.HashSize / 8));
	}

	public CryptographicKey CreateKey(IBuffer keyMaterial)
	{
		if (keyMaterial == null) throw new ArgumentNullException(nameof(keyMaterial));
		return new CryptographicKey(AlgorithmName, keyMaterial.ToArray());
	}

	public CryptographicHash CreateHash(IBuffer keyMaterial)
	{
		if (keyMaterial == null) throw new ArgumentNullException(nameof(keyMaterial));
		var key = keyMaterial.ToArray();
		var name = AlgorithmName;
		return new CryptographicHash(() => Create(name, key));
	}

	internal static HMAC Create(string name, byte[] key)
	{
		switch (name)
		{
			case "HMAC_MD5":
				return new HMACMD5(key);
			case "HMAC_SHA1":
				return new HMACSHA1(key);
			case "HMAC_SHA256":
				return new HMACSHA256(key);
			case "HMAC_SHA384":
				return new HMACSHA384(key);
			case "HMAC_SHA512":
				return new HMACSHA512(key);
			default:
				throw new ArgumentException("The MAC algorithm '" + name + "' is not supported.", nameof(name));
		}
	}
}

/// <summary>Signing and verification with a MAC key; encryption, decryption and asymmetric keys are not implemented.</summary>
public static class CryptographicEngine
{
	public static IBuffer Sign(CryptographicKey key, IBuffer data)
	{
		if (key == null) throw new ArgumentNullException(nameof(key));
		if (data == null) throw new ArgumentNullException(nameof(data));
		using (var mac = MacAlgorithmProvider.Create(key.Algorithm, key.Material))
			return mac.ComputeHash(data.ToArray()).AsBuffer();
	}

	public static bool VerifySignature(CryptographicKey key, IBuffer data, IBuffer signature)
	{
		if (signature == null) throw new ArgumentNullException(nameof(signature));
		return CryptographicBuffer.Compare(Sign(key, data), signature);
	}
}
