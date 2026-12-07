using System;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace Windows.Security.Cryptography.Core;

/// <summary>
/// Encryption, signing and key derivation over System.Security.Cryptography. HMAC, AES, DES, 3DES, RSA, ECDSA and
/// PBKDF2 are implemented; see the provider classes for what is not.
/// </summary>
public static class CryptographicEngine
{
	/// <summary>Encrypts with a symmetric or RSA key. A null or empty IV of CBC is an all-zero IV.</summary>
	public static IBuffer Encrypt(CryptographicKey key, IBuffer data, IBuffer? iv)
	{
		Require(key, data);
		if (key.Kind == KeyKind.Rsa)
			return Rsa(key).Encrypt(data.ToArray(), Spec(key).Encryption ?? throw NotForEncryption(key)).AsBuffer();
		RequireKind(key, KeyKind.Symmetric);
		return SymmetricCipher.Transform(key, data.ToArray(), iv?.ToArray(), true).AsBuffer();
	}

	public static IBuffer Decrypt(CryptographicKey key, IBuffer data, IBuffer? iv)
	{
		Require(key, data);
		if (key.Kind == KeyKind.Rsa)
			return Rsa(key).Decrypt(data.ToArray(), Spec(key).Encryption ?? throw NotForEncryption(key)).AsBuffer();
		RequireKind(key, KeyKind.Symmetric);
		return SymmetricCipher.Transform(key, data.ToArray(), iv?.ToArray(), false).AsBuffer();
	}

	public static IAsyncOperation<IBuffer> DecryptAsync(CryptographicKey key, IBuffer data, IBuffer? iv) =>
		Async.Run(() => Decrypt(key, data, iv));

	/// <summary>AES-GCM or AES-CCM with a 16 byte tag.</summary>
	public static EncryptedAndAuthenticatedData EncryptAndAuthenticate(
		CryptographicKey key, IBuffer data, IBuffer nonce, IBuffer? authenticatedData)
	{
		Require(key, data);
		if (nonce == null) throw new ArgumentNullException(nameof(nonce));
		return Aead.Encrypt(key, data.ToArray(), nonce.ToArray(), authenticatedData?.ToArray());
	}

	public static IBuffer DecryptAndAuthenticate(
		CryptographicKey key, IBuffer data, IBuffer nonce, IBuffer authenticationTag, IBuffer? authenticatedData)
	{
		Require(key, data);
		if (nonce == null) throw new ArgumentNullException(nameof(nonce));
		if (authenticationTag == null) throw new ArgumentNullException(nameof(authenticationTag));
		return Aead.Decrypt(key, data.ToArray(), nonce.ToArray(), authenticationTag.ToArray(), authenticatedData?.ToArray())
			.AsBuffer();
	}

	/// <summary>The MAC of a MAC key, or the signature of an RSA or ECDSA key (the data is hashed first).</summary>
	public static IBuffer Sign(CryptographicKey key, IBuffer data)
	{
		Require(key, data);
		switch (key.Kind)
		{
			case KeyKind.Mac:
				using (var mac = MacAlgorithmProvider.Create(key.Algorithm, key.Material))
					return mac.ComputeHash(data.ToArray()).AsBuffer();
			case KeyKind.Rsa:
				var rsaSpec = SigningSpec(key);
				return Rsa(key).SignData(data.ToArray(), rsaSpec.Hash, rsaSpec.Signature!).AsBuffer();
			case KeyKind.Ecdsa:
				return Ecdsa(key).SignData(data.ToArray(), SigningSpec(key).Hash).AsBuffer();
			default:
				throw new ArgumentException("The key cannot sign.", nameof(key));
		}
	}

	public static IAsyncOperation<IBuffer> SignAsync(CryptographicKey key, IBuffer data) => Async.Run(() => Sign(key, data));

	/// <summary>Signs data that is already hashed with the hash of the key's algorithm.</summary>
	public static IBuffer SignHashedData(CryptographicKey key, IBuffer data)
	{
		Require(key, data);
		switch (key.Kind)
		{
			case KeyKind.Rsa:
				var spec = SigningSpec(key);
				return Rsa(key).SignHash(data.ToArray(), spec.Hash, spec.Signature!).AsBuffer();
			case KeyKind.Ecdsa:
				return Ecdsa(key).SignHash(data.ToArray()).AsBuffer();
			default:
				throw new ArgumentException("The key cannot sign hashed data.", nameof(key));
		}
	}

	public static IAsyncOperation<IBuffer> SignHashedDataAsync(CryptographicKey key, IBuffer data) =>
		Async.Run(() => SignHashedData(key, data));

	public static bool VerifySignature(CryptographicKey key, IBuffer data, IBuffer signature)
	{
		Require(key, data);
		if (signature == null) throw new ArgumentNullException(nameof(signature));
		switch (key.Kind)
		{
			case KeyKind.Mac:
				return CryptographicBuffer.Compare(Sign(key, data), signature);
			case KeyKind.Rsa:
				var spec = SigningSpec(key);
				return Rsa(key).VerifyData(data.ToArray(), signature.ToArray(), spec.Hash, spec.Signature!);
			case KeyKind.Ecdsa:
				return Ecdsa(key).VerifyData(data.ToArray(), signature.ToArray(), SigningSpec(key).Hash);
			default:
				throw new ArgumentException("The key cannot verify signatures.", nameof(key));
		}
	}

	public static bool VerifySignatureWithHashInput(CryptographicKey key, IBuffer data, IBuffer signature)
	{
		Require(key, data);
		if (signature == null) throw new ArgumentNullException(nameof(signature));
		switch (key.Kind)
		{
			case KeyKind.Rsa:
				var spec = SigningSpec(key);
				return Rsa(key).VerifyHash(data.ToArray(), signature.ToArray(), spec.Hash, spec.Signature!);
			case KeyKind.Ecdsa:
				return Ecdsa(key).VerifyHash(data.ToArray(), signature.ToArray());
			default:
				throw new ArgumentException("The key cannot verify hashed data.", nameof(key));
		}
	}

	/// <summary>PBKDF2 key material; <paramref name="desiredKeySize"/> is in bytes, as for WinRT.</summary>
	public static IBuffer DeriveKeyMaterial(CryptographicKey key, KeyDerivationParameters parameters, uint desiredKeySize)
	{
		if (key == null) throw new ArgumentNullException(nameof(key));
		return KeyDerivationAlgorithmProvider.DeriveKeyMaterial(key, parameters, desiredKeySize).AsBuffer();
	}

	static void Require(CryptographicKey key, IBuffer data)
	{
		if (key == null) throw new ArgumentNullException(nameof(key));
		if (data == null) throw new ArgumentNullException(nameof(data));
	}

	static void RequireKind(CryptographicKey key, KeyKind kind)
	{
		if (key.Kind != kind)
			throw new ArgumentException("The key of " + key.Algorithm + " cannot be used for this operation.", nameof(key));
	}

	static RSA Rsa(CryptographicKey key) => (RSA)key.Asymmetric!;

	static ECDsa Ecdsa(CryptographicKey key) => (ECDsa)key.Asymmetric!;

	static AsymmetricSpec Spec(CryptographicKey key) => AsymmetricSpec.Parse(key.Algorithm);

	static AsymmetricSpec SigningSpec(CryptographicKey key)
	{
		var spec = Spec(key);
		if (!spec.IsSigning)
			throw new ArgumentException("The key of " + key.Algorithm + " is not a signing key.", nameof(key));
		return spec;
	}

	static ArgumentException NotForEncryption(CryptographicKey key) =>
		new ArgumentException("The key of " + key.Algorithm + " is a signing key.", nameof(key));
}
