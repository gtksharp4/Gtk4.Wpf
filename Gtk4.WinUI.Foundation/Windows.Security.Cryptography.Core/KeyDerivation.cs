using System;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using Windows.Storage.Streams;

namespace Windows.Security.Cryptography.Core;

/// <summary>The parameters of a key derivation. Only PBKDF2 can be built; SP 800-108, SP 800-56A and CAPI are not.</summary>
public sealed class KeyDerivationParameters
{
	KeyDerivationParameters(IBuffer salt, uint iterations)
	{
		KdfGenericBinary = salt;
		IterationCount = iterations;
	}

	public IBuffer KdfGenericBinary { get; set; }

	public uint IterationCount { get; }

	public static KeyDerivationParameters BuildForPbkdf2(IBuffer pbkdf2Salt, uint iterationCount)
	{
		if (pbkdf2Salt == null) throw new ArgumentNullException(nameof(pbkdf2Salt));
		return new KeyDerivationParameters(pbkdf2Salt, iterationCount);
	}
}

/// <summary>PBKDF2 over HMAC (MD5, SHA-1, SHA-256, SHA-384, SHA-512). The other derivation functions are not implemented.</summary>
public sealed class KeyDerivationAlgorithmProvider
{
	KeyDerivationAlgorithmProvider(string name)
	{
		AlgorithmName = name;
	}

	public string AlgorithmName { get; }

	public static KeyDerivationAlgorithmProvider OpenAlgorithm(string algorithm)
	{
		if (algorithm == null) throw new ArgumentNullException(nameof(algorithm));
		HmacName(algorithm);
		return new KeyDerivationAlgorithmProvider(algorithm);
	}

	public CryptographicKey CreateKey(IBuffer keyMaterial)
	{
		if (keyMaterial == null) throw new ArgumentNullException(nameof(keyMaterial));
		return new CryptographicKey(AlgorithmName, KeyKind.Derivation, keyMaterial.ToArray(), null);
	}

	static string HmacName(string algorithm)
	{
		if (algorithm.StartsWith("PBKDF2_", StringComparison.Ordinal))
		{
			var hash = algorithm.Substring("PBKDF2_".Length);
			if (hash == "MD5" || hash == "SHA1" || hash == "SHA256" || hash == "SHA384" || hash == "SHA512")
				return "HMAC_" + hash;
		}
		if (algorithm.StartsWith("PBKDF2", StringComparison.Ordinal) || algorithm.StartsWith("CAPI_KDF", StringComparison.Ordinal)
			|| algorithm.StartsWith("SP800_", StringComparison.Ordinal))
			throw new NotSupportedException("The key derivation '" + algorithm + "' is not implemented; only PBKDF2 is.");
		throw new ArgumentException("The key derivation algorithm '" + algorithm + "' is unknown.", nameof(algorithm));
	}

	/// <summary>RFC 8018 PBKDF2 with a HMAC (the netstandard2.0 Rfc2898DeriveBytes is SHA-1 only).</summary>
	internal static byte[] DeriveKeyMaterial(CryptographicKey key, KeyDerivationParameters parameters, uint length)
	{
		if (key.Kind != KeyKind.Derivation)
			throw new ArgumentException("The key was not created by a key derivation provider.", nameof(key));
		if (parameters == null) throw new ArgumentNullException(nameof(parameters));
		if (parameters.IterationCount == 0)
			throw new ArgumentException("The iteration count must be positive.", nameof(parameters));
		var hmacName = HmacName(key.Algorithm);
		var salt = parameters.KdfGenericBinary.ToArray();
		var result = new byte[length];
		using (var hmac = MacAlgorithmProvider.Create(hmacName, key.Material))
		{
			var hashLength = hmac.HashSize / 8;
			var input = new byte[salt.Length + 4];
			global::System.Buffer.BlockCopy(salt, 0, input, 0, salt.Length);
			for (uint block = 1, offset = 0; offset < length; block++, offset += (uint)hashLength)
			{
				input[salt.Length] = (byte)(block >> 24);
				input[salt.Length + 1] = (byte)(block >> 16);
				input[salt.Length + 2] = (byte)(block >> 8);
				input[salt.Length + 3] = (byte)block;
				var u = hmac.ComputeHash(input);
				var t = (byte[])u.Clone();
				for (uint i = 1; i < parameters.IterationCount; i++)
				{
					u = hmac.ComputeHash(u);
					for (var j = 0; j < t.Length; j++)
						t[j] ^= u[j];
				}
				global::System.Buffer.BlockCopy(t, 0, result, (int)offset, (int)Math.Min((uint)hashLength, length - offset));
			}
		}
		return result;
	}
}
