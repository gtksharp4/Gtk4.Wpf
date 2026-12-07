namespace Windows.Security.Cryptography.Core;

public static class SymmetricAlgorithmNames
{
	public static string AesCbc => "AES_CBC";

	public static string AesCbcPkcs7 => "AES_CBC_PKCS7";

	public static string AesCcm => "AES_CCM";

	public static string AesEcb => "AES_ECB";

	public static string AesEcbPkcs7 => "AES_ECB_PKCS7";

	public static string AesGcm => "AES_GCM";

	public static string DesCbc => "DES_CBC";

	public static string DesCbcPkcs7 => "DES_CBC_PKCS7";

	public static string DesEcb => "DES_ECB";

	public static string DesEcbPkcs7 => "DES_ECB_PKCS7";

	public static string Rc2Cbc => "RC2_CBC";

	public static string Rc2CbcPkcs7 => "RC2_CBC_PKCS7";

	public static string Rc2Ecb => "RC2_ECB";

	public static string Rc2EcbPkcs7 => "RC2_ECB_PKCS7";

	public static string Rc4 => "RC4";

	public static string TripleDesCbc => "3DES_CBC";

	public static string TripleDesCbcPkcs7 => "3DES_CBC_PKCS7";

	public static string TripleDesEcb => "3DES_ECB";

	public static string TripleDesEcbPkcs7 => "3DES_ECB_PKCS7";
}

public static class AsymmetricAlgorithmNames
{
	public static string DsaSha1 => "DSA_SHA1";

	public static string DsaSha256 => "DSA_SHA256";

	public static string EcdsaP256Sha256 => "ECDSA_P256_SHA256";

	public static string EcdsaP384Sha384 => "ECDSA_P384_SHA384";

	public static string EcdsaP521Sha512 => "ECDSA_P521_SHA512";

	public static string EcdsaSha256 => "ECDSA_SHA256";

	public static string EcdsaSha384 => "ECDSA_SHA384";

	public static string EcdsaSha512 => "ECDSA_SHA512";

	public static string RsaOaepSha1 => "RSAES_OAEP_SHA1";

	public static string RsaOaepSha256 => "RSAES_OAEP_SHA256";

	public static string RsaOaepSha384 => "RSAES_OAEP_SHA384";

	public static string RsaOaepSha512 => "RSAES_OAEP_SHA512";

	public static string RsaPkcs1 => "RSAES_PKCS1_V1_5";

	public static string RsaSignPkcs1Sha1 => "RSASSA_PKCS1_V1_5_SHA1";

	public static string RsaSignPkcs1Sha256 => "RSASSA_PKCS1_V1_5_SHA256";

	public static string RsaSignPkcs1Sha384 => "RSASSA_PKCS1_V1_5_SHA384";

	public static string RsaSignPkcs1Sha512 => "RSASSA_PKCS1_V1_5_SHA512";

	public static string RsaSignPssSha1 => "RSASSA_PSS_SHA1";

	public static string RsaSignPssSha256 => "RSASSA_PSS_SHA256";

	public static string RsaSignPssSha384 => "RSASSA_PSS_SHA384";

	public static string RsaSignPssSha512 => "RSASSA_PSS_SHA512";
}

/// <summary>The curve names the layer can create ECDSA keys for (the NIST curves).</summary>
public static class EccCurveNames
{
	public static string NistP256 => "nistP256";

	public static string NistP384 => "nistP384";

	public static string NistP521 => "nistP521";

	public static string SecP256r1 => "secP256r1";

	public static string SecP384r1 => "secP384r1";

	public static string SecP521r1 => "secP521r1";
}

public static class KeyDerivationAlgorithmNames
{
	public static string CapiKdfMd5 => "CAPI_KDF_MD5";

	public static string CapiKdfSha1 => "CAPI_KDF_SHA1";

	public static string CapiKdfSha256 => "CAPI_KDF_SHA256";

	public static string CapiKdfSha384 => "CAPI_KDF_SHA384";

	public static string CapiKdfSha512 => "CAPI_KDF_SHA512";

	public static string Pbkdf2Md5 => "PBKDF2_MD5";

	public static string Pbkdf2Sha1 => "PBKDF2_SHA1";

	public static string Pbkdf2Sha256 => "PBKDF2_SHA256";

	public static string Pbkdf2Sha384 => "PBKDF2_SHA384";

	public static string Pbkdf2Sha512 => "PBKDF2_SHA512";

	public static string Sp800108CtrHmacMd5 => "SP800_108_CTR_HMAC_MD5";

	public static string Sp800108CtrHmacSha1 => "SP800_108_CTR_HMAC_SHA1";

	public static string Sp800108CtrHmacSha256 => "SP800_108_CTR_HMAC_SHA256";

	public static string Sp800108CtrHmacSha384 => "SP800_108_CTR_HMAC_SHA384";

	public static string Sp800108CtrHmacSha512 => "SP800_108_CTR_HMAC_SHA512";

	public static string Sp80056aConcatMd5 => "SP800_56A_CONCAT_MD5";

	public static string Sp80056aConcatSha1 => "SP800_56A_CONCAT_SHA1";

	public static string Sp80056aConcatSha256 => "SP800_56A_CONCAT_SHA256";

	public static string Sp80056aConcatSha384 => "SP800_56A_CONCAT_SHA384";

	public static string Sp80056aConcatSha512 => "SP800_56A_CONCAT_SHA512";
}

public enum CryptographicPadding
{
	None = 0,
	RsaOaep = 1,
	RsaPkcs1V15 = 2,
	RsaPss = 3,
}

public enum CryptographicPrivateKeyBlobType
{
	Pkcs8RawPrivateKeyInfo = 0,
	Pkcs1RsaPrivateKey = 1,
	BCryptPrivateKey = 2,
	Capi1PrivateKey = 3,
	BCryptEccFullPrivateKey = 4,
}

public enum CryptographicPublicKeyBlobType
{
	X509SubjectPublicKeyInfo = 0,
	Pkcs1RsaPublicKey = 1,
	BCryptPublicKey = 2,
	Capi1PublicKey = 3,
	BCryptEccFullPublicKey = 4,
}
