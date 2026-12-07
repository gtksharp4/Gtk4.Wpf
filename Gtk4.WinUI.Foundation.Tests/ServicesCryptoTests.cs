using System;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using Windows.Security.Cryptography;
using Windows.Security.Cryptography.Core;
using Windows.Storage.Streams;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>Symmetric, asymmetric and key derivation providers with published vectors and cross-checks against the BCL.</summary>
public sealed class ServicesCryptoTests
{
	static readonly Lazy<CryptographicKey> _rsa = new Lazy<CryptographicKey>(() =>
		AsymmetricKeyAlgorithmProvider.OpenAlgorithm(AsymmetricAlgorithmNames.RsaSignPkcs1Sha256).CreateKeyPair(2048));

	static IBuffer Hex(string hex) => CryptographicBuffer.DecodeFromHexString(hex);

	static string ToHex(IBuffer buffer) => CryptographicBuffer.EncodeToHexString(buffer);

	static IBuffer Utf8(string s) => CryptographicBuffer.ConvertStringToBinary(s, BinaryStringEncoding.Utf8);

	static CryptographicKey AesKey(string algorithm, string keyHex) =>
		SymmetricKeyAlgorithmProvider.OpenAlgorithm(algorithm).CreateSymmetricKey(Hex(keyHex));

	[Fact]
	public void Aes_ecb_matches_the_fips_197_vectors()
	{
		var plain = Hex("00112233445566778899aabbccddeeff");
		var k128 = AesKey(SymmetricAlgorithmNames.AesEcb, "000102030405060708090a0b0c0d0e0f");
		Assert.Equal("69c4e0d86a7b0430d8cdb78070b4c55a", ToHex(CryptographicEngine.Encrypt(k128, plain, null)));
		var k256 = AesKey(SymmetricAlgorithmNames.AesEcb, "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f");
		Assert.Equal("8ea2b7ca516745bfeafc49904b496089", ToHex(CryptographicEngine.Encrypt(k256, plain, null)));
		Assert.Equal("00112233445566778899aabbccddeeff",
			ToHex(CryptographicEngine.Decrypt(k256, Hex("8ea2b7ca516745bfeafc49904b496089"), null)));
		Assert.Equal(256u, k256.KeySize);
		Assert.Equal(16u, SymmetricKeyAlgorithmProvider.OpenAlgorithm(SymmetricAlgorithmNames.AesEcb).BlockLength);
	}

	[Fact]
	public void Aes_cbc_matches_the_sp800_38a_vectors_with_and_without_padding()
	{
		const string key = "2b7e151628aed2a6abf7158809cf4f3c";
		var iv = Hex("000102030405060708090a0b0c0d0e0f");
		var plain = Hex("6bc1bee22e409f96e93d7e117393172aae2d8a571e03ac9c9eb76fac45af8e51");
		var raw = CryptographicEngine.Encrypt(AesKey(SymmetricAlgorithmNames.AesCbc, key), plain, iv);
		Assert.Equal("7649abac8119b246cee98e9b12e9197d5086cb9b507219ee95db113a917678b2", ToHex(raw));

		var padded = AesKey(SymmetricAlgorithmNames.AesCbcPkcs7, key);
		var cipher = CryptographicEngine.Encrypt(padded, plain, iv);
		Assert.Equal(48u, cipher.Length);
		Assert.StartsWith("7649abac8119b246cee98e9b12e9197d5086cb9b507219ee95db113a917678b2", ToHex(cipher));
		Assert.Equal(ToHex(plain), ToHex(CryptographicEngine.Decrypt(padded, cipher, iv)));
		Assert.Throws<CryptographicException>(() =>
			CryptographicEngine.Encrypt(AesKey(SymmetricAlgorithmNames.AesCbc, key), Hex("0102"), iv));
	}

	[Fact]
	public void A_null_cbc_iv_is_a_zero_iv_and_a_wrong_length_is_rejected()
	{
		var key = AesKey(SymmetricAlgorithmNames.AesCbc, "2b7e151628aed2a6abf7158809cf4f3c");
		var plain = Hex("6bc1bee22e409f96e93d7e117393172a");
		Assert.Equal(ToHex(CryptographicEngine.Encrypt(key, plain, Hex(new string('0', 32)))),
			ToHex(CryptographicEngine.Encrypt(key, plain, null)));
		Assert.Throws<ArgumentException>(() => CryptographicEngine.Encrypt(key, plain, Hex("0001")));
		Assert.Throws<ArgumentException>(() => SymmetricKeyAlgorithmProvider.OpenAlgorithm("AES_CBC").CreateSymmetricKey(Hex("0102")));
	}

	[Fact]
	public void Triple_des_and_des_round_trip()
	{
		var key = AesKey(SymmetricAlgorithmNames.TripleDesCbcPkcs7, "0123456789abcdeffedcba98765432100011223344556677");
		var iv = Hex("0001020304050607");
		var cipher = CryptographicEngine.Encrypt(key, Utf8("hello triple des"), iv);
		Assert.Equal(24u, cipher.Length);
		Assert.Equal("hello triple des", CryptographicBuffer.ConvertBinaryToString(
			BinaryStringEncoding.Utf8, CryptographicEngine.Decrypt(key, cipher, iv)));
		Assert.Equal(8u, SymmetricKeyAlgorithmProvider.OpenAlgorithm("3DES_CBC").BlockLength);
	}

	[Fact]
	public void Rc2_rc4_and_unknown_names_are_rejected()
	{
		Assert.Throws<NotSupportedException>(() => SymmetricKeyAlgorithmProvider.OpenAlgorithm(SymmetricAlgorithmNames.Rc4));
		Assert.Throws<NotSupportedException>(() => SymmetricKeyAlgorithmProvider.OpenAlgorithm(SymmetricAlgorithmNames.Rc2Cbc));
		Assert.Throws<ArgumentException>(() => SymmetricKeyAlgorithmProvider.OpenAlgorithm("AES_XTS"));
	}

	[Fact]
	public void Aes_gcm_matches_the_gcm_spec_test_cases()
	{
		var key = AesKey(SymmetricAlgorithmNames.AesGcm, new string('0', 32));
		var nonce = Hex(new string('0', 24));
		var empty = CryptographicEngine.EncryptAndAuthenticate(key, Hex(""), nonce, null);
		Assert.Equal(0u, empty.EncryptedData.Length);
		Assert.Equal("58e2fccefa7e3061367f1d57a4e7455a", ToHex(empty.AuthenticationTag));

		var one = CryptographicEngine.EncryptAndAuthenticate(key, Hex(new string('0', 32)), nonce, null);
		Assert.Equal("0388dace60b6a392f328c2b971b2fe78", ToHex(one.EncryptedData));
		Assert.Equal("ab6e47d42cec13bdf53a67b21257bddf", ToHex(one.AuthenticationTag));
		Assert.Equal(new string('0', 32),
			ToHex(CryptographicEngine.DecryptAndAuthenticate(key, one.EncryptedData, nonce, one.AuthenticationTag, null)));
	}

	[Fact]
	public void Aes_gcm_authenticates_the_additional_data()
	{
		var key = AesKey(SymmetricAlgorithmNames.AesGcm, "000102030405060708090a0b0c0d0e0f");
		var nonce = Hex("a0a1a2a3a4a5a6a7a8a9aaab");
		var aad = Utf8("header");
		var sealedData = CryptographicEngine.EncryptAndAuthenticate(key, Utf8("payload"), nonce, aad);
		Assert.Equal("payload", CryptographicBuffer.ConvertBinaryToString(BinaryStringEncoding.Utf8,
			CryptographicEngine.DecryptAndAuthenticate(key, sealedData.EncryptedData, nonce, sealedData.AuthenticationTag, aad)));
		Assert.ThrowsAny<CryptographicException>(() => CryptographicEngine.DecryptAndAuthenticate(
			key, sealedData.EncryptedData, nonce, sealedData.AuthenticationTag, Utf8("other")));
		Assert.Throws<NotSupportedException>(() => CryptographicEngine.Encrypt(key, Utf8("x"), nonce));
	}

	[Fact]
	public void Aes_ccm_round_trips_where_the_platform_has_it()
	{
		if (!AesCcm.IsSupported)
			return;
		var key = AesKey(SymmetricAlgorithmNames.AesCcm, "404142434445464748494a4b4c4d4e4f");
		var nonce = Hex("10111213141516");
		var sealedData = CryptographicEngine.EncryptAndAuthenticate(key, Utf8("ccm"), nonce, Utf8("aad"));
		Assert.Equal(16u, sealedData.AuthenticationTag.Length);
		Assert.Equal("ccm", CryptographicBuffer.ConvertBinaryToString(BinaryStringEncoding.Utf8,
			CryptographicEngine.DecryptAndAuthenticate(key, sealedData.EncryptedData, nonce, sealedData.AuthenticationTag, Utf8("aad"))));
	}

	[Theory]
	[InlineData("PBKDF2_SHA1", "password", "salt", 1u, 20u, "0c60c80f961f0e71f3a9b524af6012062fe037a6")]
	[InlineData("PBKDF2_SHA1", "password", "salt", 2u, 20u, "ea6c014dc72d6f8ccd1ed92ace1d41f0d8de8957")]
	[InlineData("PBKDF2_SHA1", "password", "salt", 4096u, 20u, "4b007901b765489abead49d926f721d065a429c1")]
	[InlineData("PBKDF2_SHA1", "passwordPASSWORDpassword", "saltSALTsaltSALTsaltSALTsaltSALTsalt", 4096u, 25u,
		"3d2eec4fe41c849b80c8d83662c0e44a8b291a964cf2f07038")]
	[InlineData("PBKDF2_SHA256", "password", "salt", 1u, 32u, "120fb6cffcf8b32c43e7225256c4f837a86548c92ccc35480805987cb70be17b")]
	[InlineData("PBKDF2_SHA256", "password", "salt", 2u, 32u, "ae4d0c95af6b46d32d0adff928f06dd02a303f8ef3c251dfd6e2d85a95474c43")]
	[InlineData("PBKDF2_SHA256", "password", "salt", 4096u, 32u, "c5e478d59288c841aa530db6845c4c8d962893a001ce4e11a4963873aa98134a")]
	public void Pbkdf2_matches_the_rfc_vectors(string algorithm, string password, string salt, uint iterations, uint length, string expected)
	{
		var key = KeyDerivationAlgorithmProvider.OpenAlgorithm(algorithm).CreateKey(Utf8(password));
		var derived = CryptographicEngine.DeriveKeyMaterial(key, KeyDerivationParameters.BuildForPbkdf2(Utf8(salt), iterations), length);
		Assert.Equal(expected, ToHex(derived));
	}

	[Fact]
	public void Key_derivation_rejects_the_unimplemented_functions_and_bad_input()
	{
		Assert.Throws<NotSupportedException>(() => KeyDerivationAlgorithmProvider.OpenAlgorithm(KeyDerivationAlgorithmNames.Sp800108CtrHmacSha256));
		Assert.Throws<ArgumentException>(() => KeyDerivationAlgorithmProvider.OpenAlgorithm("NOPE"));
		var key = KeyDerivationAlgorithmProvider.OpenAlgorithm(KeyDerivationAlgorithmNames.Pbkdf2Sha1).CreateKey(Utf8("p"));
		Assert.Throws<ArgumentException>(() => CryptographicEngine.DeriveKeyMaterial(
			key, KeyDerivationParameters.BuildForPbkdf2(Utf8("s"), 0), 8));
		Assert.Throws<ArgumentException>(() => CryptographicEngine.DeriveKeyMaterial(
			AesKey(SymmetricAlgorithmNames.AesEcb, new string('0', 32)), KeyDerivationParameters.BuildForPbkdf2(Utf8("s"), 1), 8));
	}

	[Fact]
	public void Rsa_signatures_verify_for_pkcs1_and_pss()
	{
		var data = Utf8("message");
		var key = _rsa.Value;
		Assert.Equal(2048u, key.KeySize);
		var signature = CryptographicEngine.Sign(key, data);
		Assert.Equal(256u, signature.Length);
		Assert.True(CryptographicEngine.VerifySignature(key, data, signature));
		Assert.False(CryptographicEngine.VerifySignature(key, Utf8("other"), signature));

		// The signature is a plain PKCS#1 v1.5 SHA-256 signature: the BCL verifies it with the same key.
		using (var bcl = RSA.Create())
		{
			bcl.ImportParameters(((RSA)key.Asymmetric!).ExportParameters(false));
			Assert.True(bcl.VerifyData(data.ToArray(), signature.ToArray(), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
		}

		var hash = HashAlgorithmProvider.OpenAlgorithm(HashAlgorithmNames.Sha256).HashData(data);
		var hashed = CryptographicEngine.SignHashedData(key, hash);
		Assert.True(CryptographicEngine.VerifySignatureWithHashInput(key, hash, hashed));
		Assert.True(CryptographicEngine.VerifySignature(key, data, hashed));

		var pss = AsymmetricKeyAlgorithmProvider.OpenAlgorithm(AsymmetricAlgorithmNames.RsaSignPssSha256)
			.ImportKeyPair(key.Export());
		var pssSignature = CryptographicEngine.Sign(pss, data);
		Assert.True(CryptographicEngine.VerifySignature(pss, data, pssSignature));
		Assert.False(CryptographicEngine.VerifySignature(key, data, pssSignature));
	}

	[Theory]
	[InlineData("RSA_OAEP_SHA1")]
	[InlineData("RSA_OAEP_SHA256")]
	[InlineData("RSA_PKCS1")]
	public void Rsa_encrypts_and_decrypts(string algorithm)
	{
		var provider = AsymmetricKeyAlgorithmProvider.OpenAlgorithm(algorithm);
		var pair = provider.ImportKeyPair(_rsa.Value.Export());
		var publicKey = provider.ImportPublicKey(pair.ExportPublicKey());
		var cipher = CryptographicEngine.Encrypt(publicKey, Utf8("secret"), null);
		Assert.Equal(256u, cipher.Length);
		Assert.Equal("secret", CryptographicBuffer.ConvertBinaryToString(
			BinaryStringEncoding.Utf8, CryptographicEngine.Decrypt(pair, cipher, null)));
		Assert.Throws<ArgumentException>(() => CryptographicEngine.Encrypt(_rsa.Value, Utf8("x"), null));
	}

	[Fact]
	public void Rsa_blobs_equal_the_bcl_encodings()
	{
		var key = _rsa.Value;
		var rsa = (RSA)key.Asymmetric!;
		Assert.Equal(rsa.ExportPkcs8PrivateKey(), key.Export().ToArray());
		Assert.Equal(rsa.ExportRSAPrivateKey(), key.Export(CryptographicPrivateKeyBlobType.Pkcs1RsaPrivateKey).ToArray());
		Assert.Equal(rsa.ExportSubjectPublicKeyInfo(), key.ExportPublicKey().ToArray());
		Assert.Equal(rsa.ExportRSAPublicKey(), key.ExportPublicKey(CryptographicPublicKeyBlobType.Pkcs1RsaPublicKey).ToArray());
	}

	[Fact]
	public void Rsa_keys_import_from_bcl_blobs_and_bcrypt_blobs()
	{
		var provider = AsymmetricKeyAlgorithmProvider.OpenAlgorithm(AsymmetricAlgorithmNames.RsaSignPkcs1Sha256);
		using (var bcl = RSA.Create(2048))
		{
			var imported = provider.ImportKeyPair(bcl.ExportPkcs8PrivateKey().AsBuffer());
			var data = Utf8("interop");
			Assert.True(bcl.VerifyData(data.ToArray(), CryptographicEngine.Sign(imported, data).ToArray(),
				HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
			var viaPkcs1 = provider.ImportKeyPair(bcl.ExportRSAPrivateKey().AsBuffer(), CryptographicPrivateKeyBlobType.Pkcs1RsaPrivateKey);
			Assert.Equal(imported.ExportPublicKey().ToArray(), viaPkcs1.ExportPublicKey().ToArray());
		}

		var key = _rsa.Value;
		var publicBlob = key.ExportPublicKey(CryptographicPublicKeyBlobType.BCryptPublicKey).ToArray();
		Assert.Equal("RSA1", System.Text.Encoding.ASCII.GetString(publicBlob, 0, 4));
		Assert.Equal(2048u, BitConverter.ToUInt32(publicBlob, 4));
		var again = provider.ImportPublicKey(publicBlob.AsBuffer(), CryptographicPublicKeyBlobType.BCryptPublicKey);
		Assert.Equal(key.ExportPublicKey().ToArray(), again.ExportPublicKey().ToArray());

		var privateBlob = key.Export(CryptographicPrivateKeyBlobType.BCryptPrivateKey).ToArray();
		Assert.Equal("RSA2", System.Text.Encoding.ASCII.GetString(privateBlob, 0, 4));
		var restored = provider.ImportKeyPair(privateBlob.AsBuffer(), CryptographicPrivateKeyBlobType.BCryptPrivateKey);
		var message = Utf8("bcrypt");
		Assert.True(CryptographicEngine.VerifySignature(key, message, CryptographicEngine.Sign(restored, message)));
	}

	[Fact]
	public void Unimplemented_blob_types_and_algorithms_are_reported()
	{
		var key = _rsa.Value;
		Assert.Throws<NotSupportedException>(() => key.Export(CryptographicPrivateKeyBlobType.Capi1PrivateKey));
		Assert.Throws<NotSupportedException>(() => key.ExportPublicKey(CryptographicPublicKeyBlobType.BCryptEccFullPublicKey));
		Assert.Throws<NotSupportedException>(() => AsymmetricKeyAlgorithmProvider.OpenAlgorithm(AsymmetricAlgorithmNames.DsaSha1));
		Assert.Throws<NotSupportedException>(() =>
			SymmetricKeyAlgorithmProvider.OpenAlgorithm("AES_CBC").CreateSymmetricKey(Hex(new string('0', 32))).Export());
	}

	[Theory]
	[InlineData("ECDSA_P256_SHA256", 256u, 64)]
	[InlineData("ECDSA_P384_SHA384", 384u, 96)]
	[InlineData("ECDSA_P521_SHA512", 521u, 132)]
	public void Ecdsa_signs_verifies_and_exports(string algorithm, uint size, int signatureLength)
	{
		var provider = AsymmetricKeyAlgorithmProvider.OpenAlgorithm(algorithm);
		var key = provider.CreateKeyPair(size);
		Assert.Equal(size, key.KeySize);
		var data = Utf8("ecdsa");
		var signature = CryptographicEngine.Sign(key, data);
		Assert.Equal(signatureLength, (int)signature.Length);
		Assert.True(CryptographicEngine.VerifySignature(key, data, signature));
		Assert.False(CryptographicEngine.VerifySignature(key, Utf8("x"), signature));

		var publicKey = provider.ImportPublicKey(key.ExportPublicKey());
		Assert.True(CryptographicEngine.VerifySignature(publicKey, data, signature));
		var restored = provider.ImportKeyPair(key.Export());
		Assert.True(CryptographicEngine.VerifySignature(key, data, CryptographicEngine.Sign(restored, data)));

		var bclKey = (ECDsa)key.Asymmetric!;
		Assert.Equal(bclKey.ExportSubjectPublicKeyInfo(), key.ExportPublicKey().ToArray());
		using (var bcl = ECDsa.Create())
		{
			bcl.ImportPkcs8PrivateKey(key.Export().ToArray(), out _);
			Assert.True(bcl.VerifyData(data.ToArray(), signature.ToArray(),
				algorithm.EndsWith("256") ? HashAlgorithmName.SHA256 : algorithm.EndsWith("384") ? HashAlgorithmName.SHA384 : HashAlgorithmName.SHA512));
		}

		var bcrypt = key.ExportPublicKey(CryptographicPublicKeyBlobType.BCryptPublicKey).ToArray();
		Assert.Equal("ECS" + (size == 256 ? "1" : size == 384 ? "3" : "5"), System.Text.Encoding.ASCII.GetString(bcrypt, 0, 4));
		var viaBcrypt = provider.ImportPublicKey(bcrypt.AsBuffer(), CryptographicPublicKeyBlobType.BCryptPublicKey);
		Assert.True(CryptographicEngine.VerifySignature(viaBcrypt, data, signature));
		var privateBcrypt = provider.ImportKeyPair(
			key.Export(CryptographicPrivateKeyBlobType.BCryptPrivateKey), CryptographicPrivateKeyBlobType.BCryptPrivateKey);
		Assert.True(CryptographicEngine.VerifySignature(key, data, CryptographicEngine.Sign(privateBcrypt, data)));
	}

	[Fact]
	public void Ecdsa_keys_with_a_named_curve_and_hashed_signing()
	{
		var provider = AsymmetricKeyAlgorithmProvider.OpenAlgorithm(AsymmetricAlgorithmNames.EcdsaSha256);
		var key = provider.CreateKeyPairWithCurveName(EccCurveNames.NistP256);
		Assert.Equal(256u, key.KeySize);
		var data = Utf8("hashed");
		var hash = HashAlgorithmProvider.OpenAlgorithm(HashAlgorithmNames.Sha256).HashData(data);
		var signature = CryptographicEngine.SignHashedData(key, hash);
		Assert.True(CryptographicEngine.VerifySignatureWithHashInput(key, hash, signature));
		Assert.True(CryptographicEngine.VerifySignature(key, data, signature));
		Assert.Throws<NotSupportedException>(() => provider.CreateKeyPairWithCurveName("curve25519"));
		Assert.Throws<ArgumentException>(() =>
			AsymmetricKeyAlgorithmProvider.OpenAlgorithm(AsymmetricAlgorithmNames.EcdsaP256Sha256).CreateKeyPair(384));
	}

	[Fact]
	public async System.Threading.Tasks.Task The_async_engine_members_match_the_synchronous_ones()
	{
		var key = AesKey(SymmetricAlgorithmNames.AesEcbPkcs7, new string('1', 32));
		var cipher = CryptographicEngine.Encrypt(key, Utf8("async"), null);
		Assert.Equal("async", CryptographicBuffer.ConvertBinaryToString(
			BinaryStringEncoding.Utf8, await CryptographicEngine.DecryptAsync(key, cipher, null)));
		var signature = await CryptographicEngine.SignAsync(_rsa.Value, Utf8("m"));
		Assert.True(CryptographicEngine.VerifySignature(_rsa.Value, Utf8("m"), signature));
		var hash = HashAlgorithmProvider.OpenAlgorithm(HashAlgorithmNames.Sha256).HashData(Utf8("m"));
		Assert.True(CryptographicEngine.VerifySignatureWithHashInput(
			_rsa.Value, hash, await CryptographicEngine.SignHashedDataAsync(_rsa.Value, hash)));
	}

	[Theory]
	[InlineData("RsaPkcs1", "RSA_PKCS1")]
	[InlineData("RsaOaepSha1", "RSA_OAEP_SHA1")]
	[InlineData("RsaOaepSha256", "RSA_OAEP_SHA256")]
	[InlineData("RsaOaepSha384", "RSA_OAEP_SHA384")]
	[InlineData("RsaOaepSha512", "RSA_OAEP_SHA512")]
	[InlineData("RsaSignPkcs1Sha1", "RSASIGN_PKCS1_SHA1")]
	[InlineData("RsaSignPkcs1Sha256", "RSASIGN_PKCS1_SHA256")]
	[InlineData("RsaSignPkcs1Sha384", "RSASIGN_PKCS1_SHA384")]
	[InlineData("RsaSignPkcs1Sha512", "RSASIGN_PKCS1_SHA512")]
	[InlineData("RsaSignPssSha1", "RSASIGN_PSS_SHA1")]
	[InlineData("RsaSignPssSha256", "RSASIGN_PSS_SHA256")]
	[InlineData("RsaSignPssSha384", "RSASIGN_PSS_SHA384")]
	[InlineData("RsaSignPssSha512", "RSASIGN_PSS_SHA512")]
	public void Rsa_algorithm_names_are_the_winrt_strings(string property, string expected)
	{
		var actual = (string)typeof(AsymmetricAlgorithmNames).GetProperty(property)!.GetValue(null)!;
		Assert.Equal(expected, actual);
		Assert.Equal(expected, AsymmetricKeyAlgorithmProvider.OpenAlgorithm(expected).AlgorithmName);
	}

	[Fact]
	public void Ecdsa_private_key_with_curve_parameters_imports()
	{
		var provider = AsymmetricKeyAlgorithmProvider.OpenAlgorithm(AsymmetricAlgorithmNames.EcdsaP256Sha256);
		using (var ec = ECDsa.Create(ECCurve.NamedCurves.nistP256))
		{
			var p = ec.ExportParameters(true);
			// ECPrivateKey { 1, d, [0] prime256v1, [1] public point } inside a PKCS#8 wrapper, as Windows writes it.
			var oid = "06082a8648ce3d030107";
			var point = "03420004" + BitConverter.ToString(p.Q.X!).Replace("-", "") + BitConverter.ToString(p.Q.Y!).Replace("-", "");
			var inner = "020101" + "0420" + BitConverter.ToString(p.D!).Replace("-", "")
				+ "a00a" + oid + "a144" + point;
			var ecPrivate = "3077" + inner;
			var info = "020100" + "301306072a8648ce3d0201" + oid + "0479" + ecPrivate;
			var blob = Hex("3081" + (info.Length / 2).ToString("x2") + info);
			var key = provider.ImportKeyPair(blob);
			var signature = CryptographicEngine.Sign(key, Utf8("msg"));
			Assert.True(ec.VerifyData(Utf8("msg").ToArray(), signature.ToArray(), HashAlgorithmName.SHA256,
				DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
		}
	}

	[Fact]
	public void Ecb_rejects_an_initialization_vector()
	{
		var key = AesKey(SymmetricAlgorithmNames.AesEcbPkcs7, "000102030405060708090a0b0c0d0e0f");
		Assert.Throws<ArgumentException>(() => CryptographicEngine.Encrypt(key, Utf8("x"), Hex("00112233445566778899aabbccddeeff")));
	}
}
