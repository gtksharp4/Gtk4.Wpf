using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>Public surface added with the XPS and serialization work, and the review fixes to it.</summary>
public class ReviewFixApiTests : WpfGtkTestBase
{
	static SerializerWriter NewWriter() => new XpsSerializerFactory().CreateSerializerWriter(new MemoryStream());

	[Fact]
	public void A_resource_is_a_part_with_a_settable_Uri_a_relative_Uri_and_an_explicit_Dispose() => Run(() =>
	{
		string path = XpsTestPackage.TempPath();
		try
		{
			using (var xps = new XpsDocument(path, FileAccess.ReadWrite))
			{
				var page = xps.AddFixedDocumentSequence().AddFixedDocument().AddFixedPage();
				XpsResource image = page.AddImage("image/png");

				Assert.IsAssignableFrom<XpsPartBase>(image);
				Assert.IsAssignableFrom<IDisposable>(image);
				Assert.Null(typeof(XpsResource).GetMethod("Dispose", Type.EmptyTypes));
				Assert.StartsWith("/Resources/Images/", image.Uri.OriginalString);
				var relative = image.RelativeUri(new Uri("/Resources/Images/other.png", UriKind.Relative));
				Assert.Equal("other.png", relative.OriginalString);
				image.Uri = new Uri("/x.png", UriKind.Relative);
				Assert.Equal("/x.png", image.Uri.OriginalString);
				((IDisposable)image).Dispose();
			}
		}
		finally
		{
			File.Delete(path);
		}
	});

	[Fact]
	public void The_readers_return_null_print_tickets_and_a_document_number() => Run(() =>
	{
		string path = XpsTestPackage.TempPath();
		try
		{
			XpsTestPackage.Create(path, 1, 1);
			using var xps = new XpsDocument(path, FileAccess.Read);
			var sequence = xps.FixedDocumentSequenceReader!;
			var documents = sequence.FixedDocuments;

			Assert.Null(sequence.PrintTicket);
			Assert.Null(documents[0].PrintTicket);
			Assert.Null(documents[0].FixedPages[0].PrintTicket);
			Assert.Equal(1, documents[0].DocumentNumber);
			Assert.Equal(2, documents[1].DocumentNumber);
		}
		finally
		{
			File.Delete(path);
		}
	});

	[Fact]
	public void An_obfuscated_font_is_named_after_a_guid_and_obfuscation_is_its_own_inverse() => Run(() =>
	{
		string path = XpsTestPackage.TempPath();
		try
		{
			using (var xps = new XpsDocument(path, FileAccess.ReadWrite))
			{
				var page = xps.AddFixedDocumentSequence().AddFixedDocument().AddFixedPage();
				var font = page.AddFont();
				Assert.Matches("^/Resources/[0-9A-F]{8}(-[0-9A-F]{4}){3}-[0-9A-F]{12}\\.odttf$", font.Uri.OriginalString);
				Assert.True(font.IsObfuscated);
			}

			var guid = Guid.NewGuid();
			var original = Enumerable.Range(0, 64).Select(i => (byte)i).ToArray();
			var data = (byte[])original.Clone();
			XpsFont.ObfuscateFontData(data, guid);
			Assert.NotEqual(original, data);
			Assert.Equal(original.Skip(32), data.Skip(32));
			XpsFont.ObfuscateFontData(data, guid);
			Assert.Equal(original, data);
		}
		finally
		{
			File.Delete(path);
		}
	});

	[Fact]
	public void ColorConverter_ConvertFromString_returns_null_for_null_and_parses_a_colour() => Run(() =>
	{
		Assert.Null(ColorConverter.ConvertFromString(null!));
		Assert.Equal(Color.FromRgb(255, 0, 0), ColorConverter.ConvertFromString("#FF0000"));
		Assert.Equal(Colors.Blue, ColorConverter.ConvertFromString("Blue"));
		Assert.Throws<FormatException>(() => ColorConverter.ConvertFromString("not a colour"));
	});

	[Fact]
	public void A_second_Write_on_a_serializer_writer_throws() => Run(() =>
	{
		var writer = NewWriter();
		var document = new FixedDocument();
		writer.Write(document);

		Assert.Throws<InvalidOperationException>(() => writer.Write(document));
	});

	[Fact]
	public void A_failed_async_write_completes_with_the_error_and_is_not_cancelled() => Run(() =>
	{
		var writer = NewWriter();
		WritingCompletedEventArgs? completed = null;
		bool cancelled = false;
		writer.WritingCompleted += (_, e) => completed = e;
		writer.WritingCancelled += (_, _) => cancelled = true;
		var broken = new FixedDocument();
		broken.Pages.Add(new PageContent());

		writer.WriteAsync(broken);

		Assert.NotNull(completed);
		Assert.False(completed!.Cancelled);
		Assert.NotNull(completed.Error);
		Assert.False(cancelled);
	});

	[Fact]
	public void The_context_menu_placement_target_is_set_only_when_unset_and_cleared_on_close() => Run(() =>
	{
		var owner = new Border();
		var menu = new ContextMenu();
		menu.OpenFor(owner);
		Assert.Same(owner, menu.PlacementTarget);
		menu.IsOpen = false;
		Assert.Null(menu.PlacementTarget);

		var chosen = new Border();
		var preset = new ContextMenu { PlacementTarget = chosen };
		preset.OpenFor(owner);
		Assert.Same(chosen, preset.PlacementTarget);
		preset.IsOpen = false;
		Assert.Same(chosen, preset.PlacementTarget);
	});

	[Fact]
	public void A_toolbar_has_Band_and_BandIndex_dependency_properties() => Run(() =>
	{
		var tray = new ToolBarTray();
		var bar = new ToolBar { Band = 2, BandIndex = 3 };
		tray.ToolBars.Add(bar);

		Assert.Equal(2, (int)bar.GetValue(ToolBar.BandProperty)!);
		Assert.Equal(3, bar.BandIndex);
		Assert.Single(tray.ToolBars);
	});

	[Fact]
	public void Block_and_inline_collections_insert_around_a_sibling_and_add_a_range() => Run(() =>
	{
		var blocks = new FlowDocument().Blocks;
		var a = new Paragraph();
		var c = new Paragraph();
		blocks.Add(a);
		blocks.Add(c);
		var b = new Paragraph();
		blocks.InsertAfter(a, b);
		var z = new Paragraph();
		blocks.InsertBefore(a, z);
		Assert.Equal(new Block[] { z, a, b, c }, blocks.ToArray());
		Assert.Same(z, blocks.FirstBlock);
		Assert.Same(c, blocks.LastBlock);
		System.Collections.IEnumerable range = new List<Block> { new Paragraph(), new Paragraph() };
		blocks.AddRange(range);
		Assert.Equal(6, blocks.Count);
		Assert.Throws<ArgumentException>(() => blocks.AddRange(new object[] { "text" }));

		var inlines = new Paragraph().Inlines;
		var r1 = new Run("1");
		var r3 = new Run("3");
		inlines.Add(r1);
		inlines.Add(r3);
		var r2 = new Run("2");
		inlines.InsertAfter(r1, r2);
		Assert.Equal(new Inline[] { r1, r2, r3 }, inlines.ToArray());
		inlines.AddRange(new System.Collections.ArrayList { new Run("4") });
		Assert.Equal(4, inlines.Count);
	});

	[Fact]
	public void InsertParagraphBreak_splits_a_paragraph() => Run(() =>
	{
		var doc = new FlowDocument(new Paragraph(new Run("abcd")));

		var after = doc.ContentStart.GetPositionAtOffset(3)!.InsertParagraphBreak();

		Assert.Equal(2, doc.Blocks.Count);
		Assert.NotNull(after);
	});

	[Fact]
	public void A_LineBreak_made_at_a_position_is_inserted_there() => Run(() =>
	{
		var para = new Paragraph(new Run("xy"));
		var doc = new FlowDocument(para);

		var lineBreak = new LineBreak(doc.ContentStart.GetPositionAtOffset(3)!);

		Assert.NotNull(lineBreak.Parent);
	});

	[Fact]
	public void CommandBindingCollection_Add_returns_the_index() => Run(() =>
	{
		var bindings = new CommandBindingCollection();
		Assert.Equal(0, bindings.Add(new CommandBinding(ApplicationCommands.Copy)));
		Assert.Equal(1, bindings.Add(new CommandBinding(ApplicationCommands.Cut)));
	});
}
