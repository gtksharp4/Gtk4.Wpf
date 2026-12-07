using System;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using Windows.Storage.Streams;

namespace Windows.Security.Cryptography.Core;

/// <summary>The parsed name of an asymmetric algorithm.</summary>
sealed class AsymmetricSpec
{
	public string Name { get; private set; } = "";

	public bool IsRsa { get; private set; }

	public bool IsSigning { get; private set; }

	public HashAlgorithmName Hash { get; private set; }

	public RSAEncryptionPadding? Encryption { get; private set; }

	public RSASignaturePadding? Signature { get; private set; }

	/// <summary>The curve size of a fixed-curve ECDSA algorithm, or 0 when the curve is chosen at key creation.</summary>
	public int CurveBits { get; private set; }

	public static AsymmetricSpec Parse(string name)
	{
		if (name == null) throw new ArgumentNullException(nameof(name));
		var spec = new AsymmetricSpec { Name = name };
		if (name == "RSAES_PKCS1_V1_5")
		{
			spec.IsRsa = true;
			spec.Encryption = RSAEncryptionPadding.Pkcs1;
			return spec;
		}
		if (name.StartsWith("RSAES_OAEP_SHA", StringComparison.Ordinal))
		{
			spec.IsRsa = true;
			var hash = HashOf(name.Substring("RSAES_OAEP_".Length), name);
			spec.Encryption = hash == HashAlgorithmName.SHA1 ? RSAEncryptionPadding.OaepSHA1
				: hash == HashAlgorithmName.SHA256 ? RSAEncryptionPadding.OaepSHA256
				: hash == HashAlgorithmName.SHA384 ? RSAEncryptionPadding.OaepSHA384 : RSAEncryptionPadding.OaepSHA512;
			return spec;
		}
		if (name.StartsWith("RSASSA_PKCS1_V1_5_", StringComparison.Ordinal))
		{
			spec.IsRsa = spec.IsSigning = true;
			spec.Hash = HashOf(name.Substring("RSASSA_PKCS1_V1_5_".Length), name);
			spec.Signature = RSASignaturePadding.Pkcs1;
			return spec;
		}
		if (name.StartsWith("RSASSA_PSS_", StringComparison.Ordinal))
		{
			spec.IsRsa = spec.IsSigning = true;
			spec.Hash = HashOf(name.Substring("RSASSA_PSS_".Length), name);
			spec.Signature = RSASignaturePadding.Pss;
			return spec;
		}
		if (name.StartsWith("ECDSA_P", StringComparison.Ordinal))
		{
			var parts = name.Split('_');
			spec.IsSigning = true;
			spec.CurveBits = parts.Length == 3 ? int.Parse(parts[1].Substring(1)) : 0;
			spec.Hash = HashOf(parts[parts.Length - 1], name);
			return spec;
		}
		if (name.StartsWith("ECDSA_SHA", StringComparison.Ordinal))
		{
			spec.IsSigning = true;
			spec.Hash = HashOf(name.Substring("ECDSA_".Length), name);
			return spec;
		}
		if (name.StartsWith("DSA_", StringComparison.Ordinal))
			throw new NotSupportedException("DSA is not supported (it is missing on macOS and deprecated).");
		throw new ArgumentException("The asymmetric algorithm '" + name + "' is not supported.", nameof(name));
	}

	static HashAlgorithmName HashOf(string text, string name)
	{
		switch (text)
		{
			case "SHA1":
				return HashAlgorithmName.SHA1;
			case "SHA256":
				return HashAlgorithmName.SHA256;
			case "SHA384":
				return HashAlgorithmName.SHA384;
			case "SHA512":
				return HashAlgorithmName.SHA512;
			default:
				throw new ArgumentException("The asymmetric algorithm '" + name + "' is not supported.", nameof(name));
		}
	}
}

/// <summary>
/// RSA (PKCS#1 and OAEP encryption, PKCS#1 and PSS signatures) and ECDSA (P-256, P-384, P-521) key pairs over
/// System.Security.Cryptography. DSA and the Capi1 and full ECC key blobs are not supported.
/// </summary>
public sealed class AsymmetricKeyAlgorithmProvider
{
	readonly AsymmetricSpec _spec;

	AsymmetricKeyAlgorithmProvider(AsymmetricSpec spec)
	{
		_spec = spec;
	}

	public string AlgorithmName => _spec.Name;

	public static AsymmetricKeyAlgorithmProvider OpenAlgorithm(string algorithm) =>
		new AsymmetricKeyAlgorithmProvider(AsymmetricSpec.Parse(algorithm));

	public CryptographicKey CreateKeyPair(uint keySize)
	{
		if (_spec.IsRsa)
		{
			var rsa = RSA.Create();
			rsa.KeySize = (int)keySize;
			return Wrap(rsa);
		}
		if (_spec.CurveBits != 0 && _spec.CurveBits != (int)keySize)
			throw new ArgumentException("The key size does not match the curve of " + _spec.Name + ".", nameof(keySize));
		return Wrap(Ec((int)keySize));
	}

	public CryptographicKey CreateKeyPairWithCurveName(string curveName)
	{
		if (curveName == null) throw new ArgumentNullException(nameof(curveName));
		if (_spec.IsRsa)
			throw new NotSupportedException("A curve name is for ECDSA algorithms.");
		int bits;
		switch (curveName)
		{
			case "nistP256":
			case "secP256r1":
				bits = 256;
				break;
			case "nistP384":
			case "secP384r1":
				bits = 384;
				break;
			case "nistP521":
			case "secP521r1":
				bits = 521;
				break;
			default:
				throw new NotSupportedException("The curve '" + curveName + "' is not supported (P-256, P-384 and P-521 are).");
		}
		if (_spec.CurveBits != 0 && _spec.CurveBits != bits)
			throw new ArgumentException("The curve does not match " + _spec.Name + ".", nameof(curveName));
		return Wrap(Ec(bits));
	}

	public CryptographicKey ImportKeyPair(IBuffer keyBlob) =>
		ImportKeyPair(keyBlob, CryptographicPrivateKeyBlobType.Pkcs8RawPrivateKeyInfo);

	public CryptographicKey ImportKeyPair(IBuffer keyBlob, CryptographicPrivateKeyBlobType BlobType)
	{
		if (keyBlob == null) throw new ArgumentNullException(nameof(keyBlob));
		var blob = keyBlob.ToArray();
		if (_spec.IsRsa)
			return Wrap(KeyBlobs.ImportRsa(blob, BlobType));
		return Wrap(KeyBlobs.ImportEc(blob, BlobType));
	}

	public CryptographicKey ImportPublicKey(IBuffer keyBlob) =>
		ImportPublicKey(keyBlob, CryptographicPublicKeyBlobType.X509SubjectPublicKeyInfo);

	public CryptographicKey ImportPublicKey(IBuffer keyBlob, CryptographicPublicKeyBlobType BlobType)
	{
		if (keyBlob == null) throw new ArgumentNullException(nameof(keyBlob));
		var blob = keyBlob.ToArray();
		if (_spec.IsRsa)
			return Wrap(KeyBlobs.ImportRsaPublic(blob, BlobType));
		return Wrap(KeyBlobs.ImportEcPublic(blob, BlobType));
	}

	static ECDsa Ec(int bits)
	{
		var curve = bits == 256 ? ECCurve.NamedCurves.nistP256 : bits == 384 ? ECCurve.NamedCurves.nistP384
			: bits == 521 ? ECCurve.NamedCurves.nistP521
			: throw new ArgumentException("An ECDSA key is 256, 384 or 521 bits.", nameof(bits));
		return ECDsa.Create(curve) ?? throw new CryptographicException("The EC key could not be created.");
	}

	CryptographicKey Wrap(AsymmetricAlgorithm key) =>
		new CryptographicKey(_spec.Name, key is RSA ? KeyKind.Rsa : KeyKind.Ecdsa, new byte[0], key);
}
