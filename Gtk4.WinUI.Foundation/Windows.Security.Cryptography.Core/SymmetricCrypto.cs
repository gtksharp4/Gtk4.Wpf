using System;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using Windows.Storage.Streams;

namespace Windows.Security.Cryptography.Core;

enum AeadMode
{
	None,
	Gcm,
	Ccm,
}

/// <summary>The parsed name of a symmetric algorithm: cipher, mode, padding.</summary>
sealed class SymmetricSpec
{
	SymmetricSpec(string name, string cipher, CipherMode mode, PaddingMode padding, AeadMode aead, int block)
	{
		Name = name;
		Cipher = cipher;
		Mode = mode;
		Padding = padding;
		Aead = aead;
		Block = block;
	}

	public string Name { get; }

	public string Cipher { get; }

	public CipherMode Mode { get; }

	public PaddingMode Padding { get; }

	public AeadMode Aead { get; }

	public int Block { get; }

	public static SymmetricSpec Parse(string name)
	{
		if (name == null) throw new ArgumentNullException(nameof(name));
		switch (name)
		{
			case "AES_GCM":
				return new SymmetricSpec(name, "AES", CipherMode.CBC, PaddingMode.None, AeadMode.Gcm, 16);
			case "AES_CCM":
				return new SymmetricSpec(name, "AES", CipherMode.CBC, PaddingMode.None, AeadMode.Ccm, 16);
			case "RC4":
			case "RC2_CBC":
			case "RC2_CBC_PKCS7":
			case "RC2_ECB":
			case "RC2_ECB_PKCS7":
				throw new NotSupportedException("RC2 and RC4 are not supported (RC2 is missing on macOS, RC4 in .NET).");
		}
		var parts = name.Split('_');
		if (parts.Length < 2 || parts.Length > 3)
			throw Unknown(name);
		string cipher;
		int block;
		switch (parts[0])
		{
			case "AES":
				cipher = "AES";
				block = 16;
				break;
			case "DES":
				cipher = "DES";
				block = 8;
				break;
			case "3DES":
				cipher = "3DES";
				block = 8;
				break;
			default:
				throw Unknown(name);
		}
		var mode = parts[1] == "CBC" ? CipherMode.CBC : parts[1] == "ECB" ? CipherMode.ECB : throw Unknown(name);
		var padding = PaddingMode.None;
		if (parts.Length == 3)
			padding = parts[2] == "PKCS7" ? PaddingMode.PKCS7 : throw Unknown(name);
		return new SymmetricSpec(name, cipher, mode, padding, AeadMode.None, block);
	}

	public SymmetricAlgorithm Create()
	{
		switch (Cipher)
		{
			case "AES":
				return Aes.Create();
			case "DES":
				return DES.Create();
			default:
				return TripleDES.Create();
		}
	}

	static ArgumentException Unknown(string name) =>
		new ArgumentException("The symmetric algorithm '" + name + "' is not supported.", nameof(name));
}

/// <summary>
/// AES (CBC, ECB, GCM, CCM), DES and 3DES keys over System.Security.Cryptography. RC2 and RC4 are not supported.
/// </summary>
public sealed class SymmetricKeyAlgorithmProvider
{
	readonly SymmetricSpec _spec;

	SymmetricKeyAlgorithmProvider(SymmetricSpec spec)
	{
		_spec = spec;
	}

	public string AlgorithmName => _spec.Name;

	public uint BlockLength => (uint)_spec.Block;

	public static SymmetricKeyAlgorithmProvider OpenAlgorithm(string algorithm) =>
		new SymmetricKeyAlgorithmProvider(SymmetricSpec.Parse(algorithm));

	public CryptographicKey CreateSymmetricKey(IBuffer keyMaterial)
	{
		if (keyMaterial == null) throw new ArgumentNullException(nameof(keyMaterial));
		var key = keyMaterial.ToArray();
		using (var cipher = _spec.Create())
		{
			try
			{
				cipher.Key = key;
			}
			catch (CryptographicException e)
			{
				throw new ArgumentException("The key material is not a valid key of " + _spec.Name + ".", e);
			}
		}
		return new CryptographicKey(_spec.Name, KeyKind.Symmetric, key, null);
	}
}

/// <summary>Block cipher transforms and the authenticated modes (GCM and CCM, through reflection, see Aead).</summary>
static class SymmetricCipher
{
	public static byte[] Transform(CryptographicKey key, byte[] data, byte[]? iv, bool encrypt)
	{
		var spec = SymmetricSpec.Parse(key.Algorithm);
		if (spec.Aead != AeadMode.None)
			throw new NotSupportedException(spec.Name + " is authenticated: use EncryptAndAuthenticate and DecryptAndAuthenticate.");
		using (var cipher = spec.Create())
		{
			cipher.Mode = spec.Mode;
			cipher.Padding = spec.Padding;
			cipher.Key = key.Material;
			if (spec.Mode == CipherMode.CBC)
			{
				if (iv == null || iv.Length == 0)
					iv = new byte[spec.Block];
				else if (iv.Length != spec.Block)
					throw new ArgumentException("The initialization vector must be " + spec.Block + " bytes.", nameof(iv));
				cipher.IV = iv;
			}
			else if (iv != null && iv.Length != 0)
				throw new ArgumentException("ECB takes no initialization vector.", nameof(iv));
			using (var transform = encrypt ? cipher.CreateEncryptor() : cipher.CreateDecryptor())
				return transform.TransformFinalBlock(data, 0, data.Length);
		}
	}
}

/// <summary>
/// AES-GCM and AES-CCM. The foundation targets netstandard2.0, which has neither type; they are reached by reflection on
/// the running runtime (.NET 5 and later). CCM is not available on macOS.
/// </summary>
static class Aead
{
	const int TagSize = 16;

	public static EncryptedAndAuthenticatedData Encrypt(
		CryptographicKey key, byte[] data, byte[] nonce, byte[]? associatedData)
	{
		var spec = Require(key);
		var cipherText = new byte[data.Length];
		var tag = new byte[TagSize];
		Invoke(spec, key.Material, "Encrypt", nonce, data, cipherText, tag, associatedData);
		return new EncryptedAndAuthenticatedData(cipherText.AsBuffer(), tag.AsBuffer());
	}

	public static byte[] Decrypt(
		CryptographicKey key, byte[] data, byte[] nonce, byte[] tag, byte[]? associatedData)
	{
		var spec = Require(key);
		var plain = new byte[data.Length];
		Invoke(spec, key.Material, "Decrypt", nonce, data, tag, plain, associatedData);
		return plain;
	}

	static SymmetricSpec Require(CryptographicKey key)
	{
		var spec = SymmetricSpec.Parse(key.Algorithm);
		if (spec.Aead == AeadMode.None)
			throw new NotSupportedException(spec.Name + " is not an authenticated algorithm: use Encrypt and Decrypt.");
		return spec;
	}

	static void Invoke(SymmetricSpec spec, byte[] key, string method, byte[] a, byte[] b, byte[] c, byte[] d, byte[]? aad)
	{
		var type = typeof(Aes).Assembly.GetType("System.Security.Cryptography.Aes" + (spec.Aead == AeadMode.Gcm ? "Gcm" : "Ccm"));
		if (type == null)
			throw new PlatformNotSupportedException(spec.Name + " needs .NET 5 or later.");
		var supported = type.GetProperty("IsSupported")?.GetValue(null) as bool?;
		if (supported == false)
			throw new PlatformNotSupportedException(spec.Name + " is not supported on this operating system.");
		var args = new object?[] { a, b, c, d, aad };
		var types = new[] { typeof(byte[]), typeof(byte[]), typeof(byte[]), typeof(byte[]), typeof(byte[]) };
		var target = type.GetMethod(method, BindingFlags.Public | BindingFlags.Instance, null, types, null)
			?? throw new PlatformNotSupportedException(spec.Name + " is not available.");
		var constructor = type.GetConstructor(new[] { typeof(byte[]), typeof(int) });
		var instance = constructor != null
			? constructor.Invoke(new object[] { key, TagSize })
			: Activator.CreateInstance(type, key)!;
		try
		{
			target.Invoke(instance, args);
		}
		catch (TargetInvocationException e) when (e.InnerException != null)
		{
			ExceptionDispatchInfo.Capture(e.InnerException).Throw();
		}
		finally
		{
			(instance as IDisposable)?.Dispose();
		}
	}
}
