using System;
using System.IO;
using System.Linq;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Media;
using System.Windows.Xps.Packaging;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>The SerializerWriter plug-in model and the built-in XPS serializer.</summary>
public class SerializerWriterTests : WpfGtkTestBase
{
	static FixedDocument Document(string text)
	{
		var canvas = new Canvas();
		canvas.Children.Add(new Glyphs { UnicodeString = text, OriginX = 10, OriginY = 20, FontRenderingEmSize = 12,
			Fill = Brushes.Black });
		var page = new FixedPage { Width = 300, Height = 200 };
		page.Children.Add(canvas);
		var content = new PageContent();
		((System.Windows.Markup.IAddChild)content).AddChild(page);
		var document = new FixedDocument();
		document.Pages.Add(content);
		return document;
	}

	/// <summary>The text of every Glyphs element of the first document of an XPS file.</summary>
	static string[] TextOf(byte[] xps)
	{
		string path = XpsTestPackage.TempPath();
		File.WriteAllBytes(path, xps);
		try
		{
			using var doc = new XpsDocument(path, FileAccess.Read);
			var sequence = doc.GetFixedDocumentSequence()!;
			var pages = sequence.References[0].GetDocument(false)!.Pages;
			return pages.Select(p => p.GetPageRoot(false)!)
				.SelectMany(p => p.Children.OfType<Canvas>().SelectMany(c => c.Children.OfType<Glyphs>()))
				.Select(g => g.UnicodeString).ToArray();
		}
		finally
		{
			File.Delete(path);
		}
	}

	[Fact]
	public void The_provider_lists_the_built_in_xps_serializer() => Run(() =>
	{
		var xps = new SerializerProvider().InstalledSerializers.Single(s => s.DefaultFileExtension == ".xps");

		Assert.Equal("XPS Document", xps.DisplayName);
		Assert.True(xps.IsLoadable);
	});

	[Fact]
	public void The_xps_writer_stores_a_fixed_document_as_a_readable_package() => Run(() =>
	{
		var provider = new SerializerProvider();
		var descriptor = provider.InstalledSerializers.Single(s => s.DefaultFileExtension == ".xps");
		var stream = new MemoryStream();

		provider.CreateSerializerWriter(descriptor, stream).Write(Document("Serialized"));

		Assert.Equal(new[] { "Serialized" }, TextOf(stream.ToArray()));
	});

	[Fact]
	public void The_xps_writer_stores_the_text_of_a_flow_document_paginator() => Run(() =>
	{
		var flow = new FlowDocument(new Paragraph(new Run("Flowing text")));
		var provider = new SerializerProvider();
		var stream = new MemoryStream();

		provider.CreateSerializerWriter(provider.InstalledSerializers.Single(s => s.DefaultFileExtension == ".xps"),
			stream).Write(((IDocumentPaginatorSource)flow).DocumentPaginator, null!);

		Assert.Contains("Flowing", string.Concat(TextOf(stream.ToArray())));
	});

	[Fact]
	public void Async_writing_completes_and_raises_WritingCompleted() => Run(() =>
	{
		var stream = new MemoryStream();
		var writer = new System.Windows.Xps.Serialization.XpsSerializerFactory().CreateSerializerWriter(stream);
		WritingCompletedEventArgs? done = null;
		writer.WritingCompleted += (s, e) => done = e;

		writer.WriteAsync(Document("Later"), "token");

		Assert.NotNull(done);
		Assert.False(done!.Cancelled);
		Assert.Equal("token", done.UserState);
		Assert.Equal(new[] { "Later" }, TextOf(stream.ToArray()));
	});

	sealed class TextFactory : ISerializerFactory
	{
		public SerializerWriter CreateSerializerWriter(Stream stream) => throw new NotSupportedException();

		public string DisplayName => "Plain";

		public string ManufacturerName => "Tests";

		public Uri ManufacturerWebsite => new Uri("https://example.org/");

		public string DefaultFileExtension => ".plain";
	}

	[Fact]
	public void A_registered_plug_in_is_listed_and_cannot_be_registered_twice() => Run(() =>
	{
		var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new TextFactory());
		SerializerProvider.RegisterSerializer(descriptor, false);
		try
		{
			var listed = new SerializerProvider().InstalledSerializers.Single(s => s.DefaultFileExtension == ".plain");
			Assert.Equal("Plain", listed.DisplayName);
			Assert.Equal(typeof(TextFactory).FullName, listed.FactoryInterfaceName);
			Assert.Throws<ArgumentException>(() => SerializerProvider.RegisterSerializer(descriptor, false));
			SerializerProvider.RegisterSerializer(descriptor, true);
		}
		finally
		{
			SerializerProvider.UnregisterSerializer(descriptor);
		}

		Assert.DoesNotContain(new SerializerProvider().InstalledSerializers, s => s.DefaultFileExtension == ".plain");
		Assert.Throws<ArgumentException>(() => SerializerProvider.UnregisterSerializer(descriptor));
	});

	[Fact]
	public void The_visuals_collator_writes_one_page_per_visual() => Run(() =>
	{
		var stream = new MemoryStream();
		var writer = new System.Windows.Xps.Serialization.XpsSerializerFactory().CreateSerializerWriter(stream);
		var collator = writer.CreateVisualsCollator();

		collator.BeginBatchWrite();
		collator.Write(new Glyphs { UnicodeString = "One", FontRenderingEmSize = 12, OriginY = 12 });
		collator.Write(new Glyphs { UnicodeString = "Two", FontRenderingEmSize = 12, OriginY = 12 });
		collator.EndBatchWrite();

		Assert.Equal(new[] { "One", "Two" }, TextOf(stream.ToArray()));
	});
}
