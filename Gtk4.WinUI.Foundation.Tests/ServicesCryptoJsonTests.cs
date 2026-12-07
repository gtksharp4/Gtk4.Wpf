using System;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Data.Json;
using Windows.Security.Cryptography;
using Windows.Security.Cryptography.Core;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>Hash and MAC providers, and Windows.Data.Json.</summary>
public sealed class ServicesCryptoJsonTests
{
	static Windows.Storage.Streams.IBuffer Utf8(string s) =>
		CryptographicBuffer.ConvertStringToBinary(s, BinaryStringEncoding.Utf8);

	[Fact]
	public void Hashes_match_the_known_digests()
	{
		var sha256 = HashAlgorithmProvider.OpenAlgorithm(HashAlgorithmNames.Sha256);
		Assert.Equal(32u, sha256.HashLength);
		Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",
			CryptographicBuffer.EncodeToHexString(sha256.HashData(Utf8("abc"))));
		Assert.Equal("a9993e364706816aba3e25717850c26c9cd0d89d",
			CryptographicBuffer.EncodeToHexString(
				HashAlgorithmProvider.OpenAlgorithm(HashAlgorithmNames.Sha1).HashData(Utf8("abc"))));
		Assert.Equal(16u, HashAlgorithmProvider.OpenAlgorithm(HashAlgorithmNames.Md5).HashLength);
		Assert.Throws<ArgumentException>(() => HashAlgorithmProvider.OpenAlgorithm("NOPE"));
	}

	[Fact]
	public void An_incremental_hash_equals_the_one_shot_hash_and_resets()
	{
		var provider = HashAlgorithmProvider.OpenAlgorithm(HashAlgorithmNames.Sha256);
		var hash = provider.CreateHash();
		hash.Append(Utf8("a"));
		hash.Append(Utf8("bc"));
		Assert.True(CryptographicBuffer.Compare(provider.HashData(Utf8("abc")), hash.GetValueAndReset()));
		Assert.True(CryptographicBuffer.Compare(provider.HashData(Utf8("")), hash.GetValueAndReset()));
	}

	[Fact]
	public void Hmac_signs_and_verifies()
	{
		var provider = MacAlgorithmProvider.OpenAlgorithm(MacAlgorithmNames.HmacSha256);
		var key = provider.CreateKey(Utf8("key"));
		Assert.Equal(24u, key.KeySize);
		var signature = CryptographicEngine.Sign(key, Utf8("The quick brown fox jumps over the lazy dog"));
		Assert.Equal("f7bc83f430538424b13298e6aa6fb143ef4d59a14946175997479dbc2d1a3cd8",
			CryptographicBuffer.EncodeToHexString(signature));
		Assert.True(CryptographicEngine.VerifySignature(key, Utf8("The quick brown fox jumps over the lazy dog"), signature));
		Assert.False(CryptographicEngine.VerifySignature(key, Utf8("other"), signature));
		var viaHash = provider.CreateHash(Utf8("key"));
		viaHash.Append(Utf8("The quick brown fox jumps over the lazy dog"));
		Assert.True(CryptographicBuffer.Compare(signature, viaHash.GetValueAndReset()));
		Assert.Equal(32u, provider.MacLength);
	}


	[Fact]
	public void A_JsonValue_can_hold_an_object_or_an_array()
	{
		var v = JsonValue.Parse("{\"a\":1}");
		Assert.Equal(JsonValueType.Object, v.ValueType);
		Assert.Equal(1, v.GetObject().GetNamedNumber("a"));
		Assert.Equal("{\"a\":1}", v.Stringify());
		var a = JsonValue.Parse("[1,2]");
		Assert.Equal(2, a.GetArray().Count);
		Assert.True(JsonValue.TryParse("[]", out _));
		var o = JsonObject.Parse("{\"data\":[true],\"o\":{\"k\":2}}");
		Assert.Equal(JsonValueType.Array, o.GetNamedValue("data").ValueType);
		Assert.True(o.GetNamedValue("data").GetArray().GetBooleanAt(0));
		Assert.Equal(2, o.GetNamedValue("o").GetObject().GetNamedNumber("k"));
		Assert.Equal(JsonValueType.Object, o.GetNamedValue("o", JsonValue.CreateNullValue()).ValueType);
	}
	[Fact]
	public void Json_parses_and_reads_typed_members()
	{
		var o = JsonObject.Parse(Q.J("{'name':'a`u00e9`n','n':2.5,'ok':true,'none':null,'list':[1,'x',{'k':false}],'o':{}}"));
		Assert.Equal(JsonValueType.Object, o.ValueType);
		Assert.Equal("a\u00e9\n", o.GetNamedString("name"));
		Assert.Equal(2.5, o.GetNamedNumber("n"));
		Assert.True(o.GetNamedBoolean("ok"));
		Assert.Equal(JsonValueType.Null, o.GetNamedValue("none").ValueType);
		var list = o.GetNamedArray("list");
		Assert.Equal(3, list.Count);
		Assert.Equal(1, list.GetNumberAt(0));
		Assert.Equal("x", list.GetStringAt(1));
		Assert.False(list.GetObjectAt(2).GetNamedBoolean("k"));
		Assert.Equal("fallback", o.GetNamedString("missing", "fallback"));
		Assert.Equal(7, o.GetNamedNumber("name", 7));
		Assert.True(o.ContainsKey("o"));
		Assert.ThrowsAny<System.Collections.Generic.KeyNotFoundException>(() => o.GetNamedString("missing"));
		Assert.Throws<InvalidOperationException>(() => o.GetNamedNumber("name"));
	}

	[Fact]
	public void Json_is_written_with_ordered_names_and_escapes_and_round_trips()
	{
		var o = new JsonObject();
		o.SetNamedValue("b", JsonValue.CreateNumberValue(2));
		o.SetNamedValue("a", JsonValue.CreateStringValue("q\"\\" + (char)1));
		var array = new JsonArray { JsonValue.CreateNullValue(), JsonValue.CreateBooleanValue(true), JsonValue.CreateNumberValue(1.5) };
		o.Add("c", array);
		var text = o.Stringify();
		Assert.Equal(Q.J("{'a':'q`'```u0001','b':2,'c':[null,true,1.5]}"), text);
		Assert.Equal(text, JsonObject.Parse(text).Stringify());
		Assert.Equal(text, o.ToString());
	}

	[Theory]
	[InlineData("")]
	[InlineData("{")]
	[InlineData("{\"a\":}")]
	[InlineData("{\"a\":1,}")]
	[InlineData("[1 2]")]
	[InlineData("{\"a\":01}")]
	[InlineData("{} x")]
	[InlineData("[\"\\q\"]")]
	public void Invalid_json_does_not_parse(string text)
	{
		Assert.False(JsonObject.TryParse(text, out _) && JsonArray.TryParse(text, out _));
		Assert.ThrowsAny<ArgumentException>(() => JsonValue.Parse(text));
	}

	[Fact]
	public void Json_kinds_are_not_interchangeable()
	{
		Assert.False(JsonObject.TryParse("[1]", out _));
		Assert.False(JsonArray.TryParse("{}", out _));
		Assert.True(JsonValue.TryParse("\"s\"", out var v));
		Assert.Equal("s", v.GetString());
		Assert.Throws<InvalidOperationException>(() => v.GetNumber());
		Assert.Throws<ArgumentException>(() => JsonValue.CreateNumberValue(double.NaN));
		Assert.Equal(5, JsonValue.Parse("5").GetNumber());
	}
}
