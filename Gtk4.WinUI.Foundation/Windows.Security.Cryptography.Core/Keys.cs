using System;
using System.Security.Cryptography;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Storage.Streams;

namespace Windows.Security.Cryptography.Core;

enum KeyKind
{
	Mac,
	Symmetric,
	Derivation,
	Rsa,
	Ecdsa,
}

/// <summary>A MAC, symmetric, key derivation, RSA or ECDSA key. Symmetric keys cannot be exported.</summary>
public sealed class CryptographicKey
{
	internal CryptographicKey(string algorithm, KeyKind kind, byte[] material, AsymmetricAlgorithm? asymmetric)
	{
		Algorithm = algorithm;
		Kind = kind;
		Material = material;
		Asymmetric = asymmetric;
	}

	internal string Algorithm { get; }

	internal KeyKind Kind { get; }

	internal byte[] Material { get; }

	internal AsymmetricAlgorithm? Asymmetric { get; }

	public uint KeySize => Asymmetric != null ? (uint)Asymmetric.KeySize : (uint)(Material.Length * 8);

	public IBuffer Export() => Export(CryptographicPrivateKeyBlobType.Pkcs8RawPrivateKeyInfo);

	public IBuffer Export(CryptographicPrivateKeyBlobType BlobType)
	{
		if (Asymmetric == null)
			throw new NotSupportedException("Only an asymmetric key pair can be exported.");
		return KeyBlobs.ExportPrivate(this, BlobType).AsBuffer();
	}

	public IBuffer ExportPublicKey() => ExportPublicKey(CryptographicPublicKeyBlobType.X509SubjectPublicKeyInfo);

	public IBuffer ExportPublicKey(CryptographicPublicKeyBlobType BlobType)
	{
		if (Asymmetric == null)
			throw new NotSupportedException("Only an asymmetric key can export a public key.");
		return KeyBlobs.ExportPublic(this, BlobType).AsBuffer();
	}
}

/// <summary>The result of an authenticated encryption: the cipher text and the authentication tag.</summary>
public sealed class EncryptedAndAuthenticatedData
{
	internal EncryptedAndAuthenticatedData(IBuffer encryptedData, IBuffer authenticationTag)
	{
		EncryptedData = encryptedData;
		AuthenticationTag = authenticationTag;
	}

	public IBuffer EncryptedData { get; }

	public IBuffer AuthenticationTag { get; }
}
