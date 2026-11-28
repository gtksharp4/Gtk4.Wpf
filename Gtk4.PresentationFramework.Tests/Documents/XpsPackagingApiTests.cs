using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Documents;
using System.Windows.Xps.Packaging;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>The part-by-part XPS package API: sequence, document and page writers and readers, resources.</summary>
public class XpsPackagingApiTests : WpfGtkTestBase
{
	const string Page = "<FixedPage xmlns=\"http://schemas.microsoft.com/xps/2005/06\" Width=\"816\" Height=\"1056\">"
		+ "<Glyphs OriginX=\"10\" OriginY=\"20\" FontRenderingEmSize=\"12\" UnicodeString=\"Hello\" "
		+ "Fill=\"#FF000000\" /></FixedPage>";

	static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 1, 2, 3 };
	static readonly byte[] Fragment =
		Encoding.UTF8.GetBytes("<StoryFragments xmlns=\"x\"><StoryFragment/></StoryFragments>");

	/// <summary>Writes a one-page document with an image and a story fragment, then closes the package.</summary>
	static string Write()
	{
		string path = XpsTestPackage.TempPath();
		using (var xps = new XpsDocument(path, FileAccess.ReadWrite))
		{
			var sequence = xps.AddFixedDocumentSequence();
			var document = sequence.AddFixedDocument();
			var page = document.AddFixedPage();
			page.XmlWriter.WriteRaw(Page);
			using (var image = page.AddImage("image/png").GetStream())
				image.Write(Png, 0, Png.Length);
			using (var fragment = page.AddStoryFragment().GetStream())
				fragment.Write(Fragment, 0, Fragment.Length);
			page.Commit();
			document.Commit();
			sequence.Commit();
		}
		return path;
	}

	static byte[] Read(XpsResource resource)
	{
		using (var s = resource.GetStream())
		using (var ms = new MemoryStream())
		{
			s.CopyTo(ms);
			return ms.ToArray();
		}
	}

	[Fact]
	public void A_written_document_reads_back_page_resource_and_story_fragment() => Run(() =>
	{
		string path = Write();
		try
		{
			using var xps = new XpsDocument(path, FileAccess.Read);
			var page = Assert.Single(Assert.Single(xps.FixedDocumentSequenceReader!.FixedDocuments).FixedPages);

			Assert.Equal(1, page.PageNumber);
			Assert.Equal(Png, Read(Assert.Single(page.Images)));
			Assert.Equal(Fragment, Read(page.StoryFragment!));
			using (var reader = page.XmlReader)
			{
				reader.MoveToContent();
				Assert.Equal("FixedPage", reader.LocalName);
			}
		}
		finally
		{
			File.Delete(path);
		}
	});

	[Fact]
	public void A_written_package_loads_as_a_fixed_document_sequence() => Run(() =>
	{
		string path = Write();
		try
		{
			using var xps = new XpsDocument(path, FileAccess.Read);
			var root = xps.GetFixedDocumentSequence()!.References[0].GetDocument(false)!.Pages[0].GetPageRoot(false)!;

			Assert.Equal(816, root.Width);
			Assert.Equal("Hello", Assert.IsType<Glyphs>(root.Children[0]).UnicodeString);
		}
		finally
		{
			File.Delete(path);
		}
	});

	[Fact]
	public void A_story_fragment_is_added_to_an_existing_package_once() => Run(() =>
	{
		string path = Write();
		try
		{
			// Same as the DocumentStructure sample: reopen read-write, add a fragment to a page that has none.
			using (var xps = new XpsDocument(path, FileAccess.ReadWrite))
			{
				var page = xps.FixedDocumentSequenceReader!.FixedDocuments.Single().FixedPages.Single();
				Assert.Throws<InvalidOperationException>(() => page.AddStoryFragment());
			}
			var extra = XpsTestPackage.TempPath();
			try
			{
				XpsTestPackage.Create(extra, 2);
				using (var xps = new XpsDocument(extra, FileAccess.ReadWrite))
				{
					var pages = xps.FixedDocumentSequenceReader!.FixedDocuments.Single().FixedPages;
					Assert.All(pages, p => Assert.Null(p.StoryFragment));
					var stream = pages[0].AddStoryFragment().GetStream();
					stream.Write(Fragment, 0, Fragment.Length);
					// Not disposed: closing the document stores it, as the sample relies on.
				}
				using (var xps = new XpsDocument(extra, FileAccess.Read))
				{
					var pages = xps.FixedDocumentSequenceReader!.FixedDocuments.Single().FixedPages;
					Assert.Equal(Fragment, Read(pages[0].StoryFragment!));
					Assert.Null(pages[1].StoryFragment);
				}
			}
			finally
			{
				File.Delete(extra);
			}
		}
		finally
		{
			File.Delete(path);
		}
	});

	[Fact]
	public void A_part_stream_of_a_read_write_package_starts_at_zero_and_keeps_unchanged_content() => Run(() =>
	{
		string path = Write();
		try
		{
			using (var xps = new XpsDocument(path, FileAccess.ReadWrite))
			{
				var page = xps.FixedDocumentSequenceReader!.FixedDocuments.Single().FixedPages.Single();
				using var stream = page.StoryFragment!.GetStream();
				Assert.Equal(0, stream.Position);
				var buffer = new byte[Fragment.Length];
				Assert.Equal(Fragment.Length, stream.Read(buffer, 0, buffer.Length));
				Assert.Equal(Fragment, buffer);
			}
			using (var xps = new XpsDocument(path, FileAccess.Read))
			{
				var page = xps.FixedDocumentSequenceReader!.FixedDocuments.Single().FixedPages.Single();
				Assert.Equal(Fragment, Read(page.StoryFragment!));
			}
		}
		finally
		{
			File.Delete(path);
		}
	});

	[Fact]
	public void A_read_only_package_cannot_be_edited() => Run(() =>
	{
		string path = Write();
		try
		{
			using var xps = new XpsDocument(path, FileAccess.Read);
			var page = xps.FixedDocumentSequenceReader!.FixedDocuments.Single().FixedPages.Single();

			Assert.Throws<InvalidOperationException>(() => page.AddStoryFragment());
			Assert.Throws<InvalidOperationException>(() => xps.AddFixedDocumentSequence());
		}
		finally
		{
			File.Delete(path);
		}
	});

	[Fact]
	public void A_file_that_is_not_a_package_throws_FileFormatException() => Run(() =>
	{
		string path = XpsTestPackage.TempPath();
		File.WriteAllText(path, "not a zip");
		try
		{
			Assert.Throws<FileFormatException>(() => new XpsDocument(path, FileAccess.Read));
		}
		finally
		{
			File.Delete(path);
		}
	});

	[Fact]
	public void A_package_without_a_sequence_has_no_reader() => Run(() =>
	{
		string path = XpsTestPackage.TempPath();
		try
		{
			using var xps = new XpsDocument(path, FileAccess.ReadWrite);
			Assert.Null(xps.FixedDocumentSequenceReader);
		}
		finally
		{
			File.Delete(path);
		}
	});
}
