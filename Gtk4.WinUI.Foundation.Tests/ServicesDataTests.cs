using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Data.Xml.Dom;
using Windows.Security.Cryptography;
using Windows.Storage;
using Windows.Storage.Streams;
using Xunit;
using UnicodeEncoding = Windows.Storage.Streams.UnicodeEncoding;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>DataWriter, CryptographicBuffer, the XML DOM and the storage libraries.</summary>
public sealed class ServicesDataTests
{
	static async Task<byte[]> Store(Action<DataWriter> write, Action<DataWriter>? configure = null)
	{
		var stream = new InMemoryRandomAccessStream();
		var writer = new DataWriter(stream.GetOutputStreamAt(0));
		configure?.Invoke(writer);
		write(writer);
		Assert.True(writer.UnstoredBufferLength > 0);
		var stored = await writer.StoreAsync();
		Assert.Equal(stored, (uint)stream.Size);
		Assert.Equal(0u, writer.UnstoredBufferLength);
		var reader = new DataReader(stream.GetInputStreamAt(0));
		await reader.LoadAsync((uint)stream.Size);
		return reader.ReadBuffer(reader.UnconsumedBufferLength).ToArray();
	}

	[Fact]
	public async Task Values_are_written_little_endian_by_default()
	{
		var bytes = await Store(w =>
		{
			w.WriteByte(1);
			w.WriteUInt16(0x0203);
			w.WriteInt32(0x04050607);
			w.WriteBoolean(true);
		});
		Assert.Equal(new byte[] { 1, 3, 2, 7, 6, 5, 4, 1 }, bytes);
	}

	[Fact]
	public async Task The_byte_order_applies_to_the_numbers_and_the_guid_fields()
	{
		var guid = new Guid("00112233-4455-6677-8899-aabbccddeeff");
		var bytes = await Store(w =>
		{
			w.WriteUInt32(0x01020304);
			w.WriteGuid(guid);
		}, w => w.ByteOrder = ByteOrder.BigEndian);
		Assert.Equal(new byte[] { 1, 2, 3, 4 }, bytes.Take(4));
		Assert.Equal(new byte[] { 0x00, 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77, 0x88, 0x99, 0xaa, 0xbb, 0xcc, 0xdd, 0xee, 0xff },
			bytes.Skip(4).ToArray());
	}

	[Fact]
	public async Task Numbers_and_strings_round_trip_through_a_reader()
	{
		var stream = new InMemoryRandomAccessStream();
		var writer = new DataWriter(stream.GetOutputStreamAt(0));
		var when = new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.Zero);
		writer.WriteInt64(-5);
		writer.WriteDouble(2.5);
		writer.WriteSingle(1.5f);
		writer.WriteDateTime(when);
		writer.WriteTimeSpan(TimeSpan.FromSeconds(3));
		var length = writer.WriteString("h\u00e9llo");
		Assert.Equal(6u, length);
		Assert.Equal(6u, writer.MeasureString("h\u00e9llo"));
		await writer.StoreAsync();
		var reader = new DataReader(stream.GetInputStreamAt(0));
		await reader.LoadAsync((uint)stream.Size);
		Assert.Equal(-5, reader.ReadInt64());
		Assert.Equal(2.5, reader.ReadDouble());
		Assert.Equal(1.5f, reader.ReadSingle());
		Assert.Equal(when, reader.ReadDateTime());
		Assert.Equal(TimeSpan.FromSeconds(3), reader.ReadTimeSpan());
		Assert.Equal("h\u00e9llo", reader.ReadString(length));
	}

	[Fact]
	public async Task Utf16_strings_count_two_bytes_per_unit_in_the_byte_order()
	{
		var le = await Store(w => w.WriteString("ab"), w => w.UnicodeEncoding = UnicodeEncoding.Utf16LE);
		var be = await Store(w => w.WriteString("ab"), w => w.UnicodeEncoding = UnicodeEncoding.Utf16BE);
		Assert.Equal(new byte[] { 0x61, 0, 0x62, 0 }, le);
		Assert.Equal(new byte[] { 0, 0x61, 0, 0x62 }, be);
	}

	[Fact]
	public void A_writer_without_a_stream_detaches_its_buffer()
	{
		var writer = new DataWriter();
		writer.WriteBytes(new byte[] { 9, 8, 7 });
		writer.WriteBuffer(new byte[] { 1, 2, 3, 4 }.AsBuffer(), 1, 2);
		var buffer = writer.DetachBuffer();
		Assert.Equal(new byte[] { 9, 8, 7, 2, 3 }, buffer.ToArray());
		Assert.Equal(0u, writer.UnstoredBufferLength);
		Assert.Throws<InvalidOperationException>(() => writer.StoreAsync());
		Assert.Throws<InvalidOperationException>(() => writer.DetachStream());
	}

	[Fact]
	public void A_detached_stream_stays_open_and_the_writer_is_unusable()
	{
		var stream = new InMemoryRandomAccessStream();
		var writer = new DataWriter(stream);
		var detached = writer.DetachStream();
		Assert.Same(stream, detached);
		Assert.Throws<InvalidOperationException>(() => writer.WriteByte(1));
		writer.Dispose();
		Assert.True(stream.CanWrite);
	}

	[Fact]
	public void Writing_to_a_disposed_writer_or_null_arguments_fail()
	{
		Assert.Throws<ArgumentNullException>(() => new DataWriter(null!));
		var writer = new DataWriter();
		Assert.Throws<ArgumentNullException>(() => writer.WriteBytes(null!));
		Assert.Throws<ArgumentNullException>(() => writer.WriteString(null!));
		writer.Dispose();
		Assert.Throws<ObjectDisposedException>(() => writer.WriteByte(1));
	}

	[Fact]
	public void Hex_and_base64_round_trip_and_hex_is_lower_case()
	{
		var buffer = CryptographicBuffer.DecodeFromHexString("00FfA1");
		Assert.Equal(new byte[] { 0, 255, 161 }, buffer.ToArray());
		Assert.Equal("00ffa1", CryptographicBuffer.EncodeToHexString(buffer));
		var base64 = CryptographicBuffer.EncodeToBase64String(buffer);
		Assert.Equal("AP+h", base64);
		Assert.True(CryptographicBuffer.Compare(buffer, CryptographicBuffer.DecodeFromBase64String(base64)));
		Assert.Throws<ArgumentException>(() => CryptographicBuffer.DecodeFromHexString("abc"));
	}

	[Theory]
	[InlineData(BinaryStringEncoding.Utf8, new byte[] { 0x68, 0xc3, 0xa9 })]
	[InlineData(BinaryStringEncoding.Utf16LE, new byte[] { 0x68, 0, 0xe9, 0 })]
	[InlineData(BinaryStringEncoding.Utf16BE, new byte[] { 0, 0x68, 0, 0xe9 })]
	public void Strings_convert_to_binary_and_back(BinaryStringEncoding encoding, byte[] expected)
	{
		var buffer = CryptographicBuffer.ConvertStringToBinary("h\u00e9", encoding);
		Assert.Equal(expected, buffer.ToArray());
		Assert.Equal("h\u00e9", CryptographicBuffer.ConvertBinaryToString(encoding, buffer));
	}

	[Fact]
	public void Random_buffers_have_the_length_and_byte_arrays_are_copied()
	{
		Assert.Equal(16u, CryptographicBuffer.GenerateRandom(16).Length);
		Assert.NotEqual(CryptographicBuffer.GenerateRandom(32).ToArray(), CryptographicBuffer.GenerateRandom(32).ToArray());
		var source = new byte[] { 1, 2, 3 };
		var buffer = CryptographicBuffer.CreateFromByteArray(source);
		source[0] = 9;
		CryptographicBuffer.CopyToByteArray(buffer, out var copy);
		Assert.Equal(new byte[] { 1, 2, 3 }, copy);
		CryptographicBuffer.CopyToByteArray(null!, out var empty);
		Assert.Empty(empty);
		Assert.False(CryptographicBuffer.Compare(buffer, new byte[] { 1, 2 }.AsBuffer()));
	}

	[Fact]
	public void A_document_loads_and_is_navigated_like_the_winrt_dom()
	{
		var doc = new XmlDocument();
		doc.LoadXml("<root a=\"1\"><item id=\"x\">one</item><item>two</item><!--c--></root>");
		var root = doc.DocumentElement;
		Assert.Equal("root", root.TagName);
		Assert.Equal(NodeType.DocumentNode, doc.NodeType);
		Assert.Equal(NodeType.ElementNode, root.NodeType);
		Assert.Equal("1", root.GetAttribute("a"));
		Assert.Equal(3u, root.ChildNodes.Length);
		Assert.Equal("one", root.FirstChild.InnerText);
		Assert.Equal(NodeType.CommentNode, root.LastChild.NodeType);
		Assert.Same(root.FirstChild, root.ChildNodes.Item(0));
		Assert.Same(doc, root.OwnerDocument);
		Assert.Null(doc.OwnerDocument);
		Assert.Same(root, root.FirstChild.ParentNode);
		Assert.Equal("x", ((XmlElement)root.FirstChild).GetAttribute("id"));
		Assert.Equal(2, doc.GetElementsByTagName("item").Count);
		Assert.Equal("two", root.SelectNodes("item[2]").Item(0).InnerText);
		Assert.Equal("one", ((IXmlNodeSelector)doc).SelectSingleNode("/root/item[@id='x']").InnerText);
		Assert.Null(doc.SelectSingleNode("/nothing"));
	}

	[Fact]
	public void A_document_is_built_and_serialized()
	{
		var doc = new XmlDocument();
		var root = doc.CreateElement("toast");
		doc.AppendChild(root);
		var text = doc.CreateElement("text");
		text.AppendChild(doc.CreateTextNode("a < b"));
		root.AppendChild(text);
		root.SetAttribute("launch", "go");
		var attribute = doc.CreateAttribute("x");
		attribute.Value = "y";
		text.SetAttributeNode(attribute);
		Assert.Equal("<toast launch=\"go\"><text x=\"y\">a &lt; b</text></toast>", doc.GetXml());
		Assert.Equal("a < b", root.InnerText);
		text.InnerText = "z";
		Assert.Equal("z", text.FirstChild.NodeValue);
		Assert.Equal("go", root.Attributes.GetNamedItem("launch").NodeValue);
		Assert.Equal(1u, root.Attributes.Length);
		root.RemoveChild(text);
		Assert.False(root.HasChildNodes());
		Assert.Null(text.ParentNode);
	}

	[Fact]
	public void Nodes_of_another_document_are_refused_until_imported()
	{
		var a = new XmlDocument();
		a.LoadXml("<a/>");
		var b = new XmlDocument();
		b.LoadXml("<b><x/><c/></b>");
		var foreign = b.DocumentElement.LastChild;
		Assert.ThrowsAny<ArgumentException>(() => a.DocumentElement.AppendChild(foreign));
		var imported = a.ImportNode(b.DocumentElement.FirstChild, true);
		a.DocumentElement.AppendChild(imported);
		Assert.Equal("a", a.DocumentElement.TagName);
		Assert.Equal("x", a.DocumentElement.FirstChild.NodeName);
	}

	[Fact]
	public void Malformed_xml_and_a_doctype_are_errors_and_namespaces_are_exposed()
	{
		var doc = new XmlDocument();
		Assert.ThrowsAny<Exception>(() => doc.LoadXml("<a>"));
		Assert.ThrowsAny<Exception>(() => doc.LoadXml("<!DOCTYPE a [<!ENTITY e \"x\">]><a>&e;</a>"));
		doc.LoadXml("<p:a xmlns:p=\"urn:x\" xmlns=\"urn:d\"><p:b/></p:a>");
		Assert.Equal("urn:x", doc.DocumentElement.NamespaceUri);
		Assert.Equal("a", doc.DocumentElement.LocalName);
		Assert.Equal("p", doc.DocumentElement.Prefix);
		Assert.Equal(1u, doc.SelectNodesNS("//q:b", "xmlns:q=\"urn:x\"").Length);
		Assert.Equal(0u, doc.SelectNodes("//b").Length);
	}


	[Fact]
	public void Whitespace_text_is_a_text_node_that_can_be_split()
	{
		var doc = new XmlDocument();
		doc.LoadXml("<a>  </a>");
		var text = (XmlText)doc.DocumentElement.FirstChild;
		Assert.Equal("#text", text.NodeName);
		var rest = text.SplitText(1);
		Assert.Equal(" ", text.Data);
		Assert.Equal(" ", rest.Data);
		Assert.Equal(2u, doc.DocumentElement.ChildNodes.Length);
	}

	[Fact]
	public async Task Stores_run_in_call_order_and_take_the_bytes_at_the_call()
	{
		var stream = new InMemoryRandomAccessStream();
		var writer = new DataWriter(stream.GetOutputStreamAt(0));
		writer.WriteByte(1);
		var first = writer.StoreAsync();
		writer.WriteByte(2);
		var second = writer.StoreAsync();
		Assert.Equal(1u, await first);
		Assert.Equal(1u, await second);
		var reader = new DataReader(stream.GetInputStreamAt(0));
		await reader.LoadAsync(2);
		Assert.Equal(1, reader.ReadByte());
		Assert.Equal(2, reader.ReadByte());
	}
	[Fact]
	public void Text_nodes_can_be_edited_and_split()
	{
		var doc = new XmlDocument();
		doc.LoadXml("<a>hello</a>");
		var text = (XmlText)doc.DocumentElement.FirstChild;
		Assert.Equal(5u, text.Length);
		Assert.Equal("ell", text.SubstringData(1, 3));
		text.AppendData("!");
		text.InsertData(0, ">");
		text.DeleteData(1, 1);
		Assert.Equal(">ello!", text.Data);
		var rest = text.SplitText(3);
		Assert.Equal(">el", text.Data);
		Assert.Equal("lo!", rest.Data);
		Assert.Equal(2u, doc.DocumentElement.ChildNodes.Length);
		var cdata = doc.CreateCDataSection("abcd");
		doc.DocumentElement.AppendChild(cdata);
		Assert.Equal(NodeType.DataSectionNode, cdata.NodeType);
		Assert.Equal("cd", cdata.SplitText(2).Data);
		Assert.Equal("ab", cdata.Data);
	}

	[Fact]
	public async Task A_document_loads_from_a_buffer_and_a_file_and_saves()
	{
		var doc = new XmlDocument();
		doc.LoadXmlFromBuffer(System.Text.Encoding.UTF8.GetBytes("<?xml version=\"1.0\"?><r/>").AsBuffer());
		Assert.Equal("r", doc.DocumentElement.TagName);
		var folder = Path.Combine(Path.GetTempPath(), "xmldom-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(folder);
		try
		{
			var path = Path.Combine(folder, "a.xml");
			File.WriteAllText(path, "<f><g/></f>");
			var file = await StorageFile.GetFileFromPathAsync(path);
			var loaded = await XmlDocument.LoadFromFileAsync(file);
			Assert.Equal("f", loaded.DocumentElement.TagName);
			var target = Path.Combine(folder, "b.xml");
			File.WriteAllText(target, "");
			await loaded.SaveToFileAsync(await StorageFile.GetFileFromPathAsync(target));
			Assert.Contains("<f><g", File.ReadAllText(target));
		}
		finally
		{
			Directory.Delete(folder, true);
		}
	}

	[Theory]
	[InlineData(KnownLibraryId.Pictures, Environment.SpecialFolder.MyPictures)]
	[InlineData(KnownLibraryId.Music, Environment.SpecialFolder.MyMusic)]
	[InlineData(KnownLibraryId.Videos, Environment.SpecialFolder.MyVideos)]
	[InlineData(KnownLibraryId.Documents, Environment.SpecialFolder.MyDocuments)]
	public async Task A_library_has_the_mapped_folder_as_its_only_folder(KnownLibraryId id, Environment.SpecialFolder folder)
	{
		var library = await StorageLibrary.GetLibraryAsync(id);
		var expected = Environment.GetFolderPath(folder);
		Assert.Single(library.Folders);
		Assert.Same(library.SaveFolder, library.Folders[0]);
		if (expected.Length > 0)
			Assert.Equal(expected.TrimEnd('\\', '/'), library.SaveFolder.Path);
		Assert.Throws<NotSupportedException>(() => library.Folders.Add(library.SaveFolder));
		await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () => await StorageLibrary.GetLibraryAsync((KnownLibraryId)9));
	}
}
