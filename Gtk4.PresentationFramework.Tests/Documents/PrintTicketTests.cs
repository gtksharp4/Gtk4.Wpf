using System;
using System.IO;
using System.Printing;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>PrintTicket as a Print Schema XML data object.</summary>
public class PrintTicketTests
{
	[Fact]
	public void A_new_ticket_has_no_settings()
	{
		var ticket = new PrintTicket();

		Assert.Null(ticket.CopyCount);
		Assert.Null(ticket.PageOrientation);
		Assert.Null(ticket.PageMediaSize);
	}

	[Fact]
	public void Settings_round_trip_through_the_xml_stream()
	{
		var ticket = new PrintTicket
		{
			CopyCount = 3,
			Collation = Collation.Collated,
			Duplexing = Duplexing.TwoSidedLongEdge,
			OutputColor = OutputColor.Grayscale,
			PageOrientation = PageOrientation.Landscape,
			PageOrder = PageOrder.Reverse,
			Stapling = Stapling.StapleTopLeft,
			PagesPerSheet = 4,
			PageScalingFactor = 80,
			PageMediaSize = new PageMediaSize(PageMediaSizeName.ISOA4),
			PageResolution = new PageResolution(600, 300),
		};

		var read = new PrintTicket(ticket.GetXmlStream());

		Assert.Equal(3, read.CopyCount);
		Assert.Equal(Collation.Collated, read.Collation);
		Assert.Equal(Duplexing.TwoSidedLongEdge, read.Duplexing);
		Assert.Equal(OutputColor.Grayscale, read.OutputColor);
		Assert.Equal(PageOrientation.Landscape, read.PageOrientation);
		Assert.Equal(PageOrder.Reverse, read.PageOrder);
		Assert.Equal(Stapling.StapleTopLeft, read.Stapling);
		Assert.Equal(4, read.PagesPerSheet);
		Assert.Equal(80, read.PageScalingFactor);
		Assert.Equal(PageMediaSizeName.ISOA4, read.PageMediaSize!.PageMediaSizeName);
		Assert.Equal(600, read.PageResolution!.X);
		Assert.Equal(300, read.PageResolution.Y);
	}

	[Fact]
	public void A_custom_media_size_keeps_its_dimensions()
	{
		var ticket = new PrintTicket { PageMediaSize = new PageMediaSize(816, 1056) };

		var size = new PrintTicket(ticket.GetXmlStream()).PageMediaSize!;

		Assert.Equal(816, size.Width!.Value, 0);
		Assert.Equal(1056, size.Height!.Value, 0);
		Assert.Null(size.PageMediaSizeName);
	}

	[Fact]
	public void The_xml_is_a_print_schema_ticket()
	{
		var ticket = new PrintTicket { PageOrientation = PageOrientation.Portrait, CopyCount = 2 };

		string xml = new StreamReader(ticket.GetXmlStream()).ReadToEnd();

		Assert.Contains("printschemaframework", xml);
		Assert.Contains("psk:PageOrientation", xml);
		Assert.Contains("psk:Portrait", xml);
		Assert.Contains("psk:JobCopiesAllDocuments", xml);
	}

	[Fact]
	public void Clone_is_independent_of_the_original()
	{
		var ticket = new PrintTicket { CopyCount = 1 };

		var clone = ticket.Clone();
		ticket.CopyCount = 9;

		Assert.Equal(1, clone.CopyCount);
	}

	[Fact]
	public void SaveTo_writes_the_same_document_as_GetXmlStream()
	{
		var ticket = new PrintTicket { Duplexing = Duplexing.OneSided };
		var saved = new MemoryStream();

		ticket.SaveTo(saved);

		Assert.Equal(((MemoryStream)ticket.GetXmlStream()).ToArray(), saved.ToArray());
	}

	[Fact]
	public void A_stream_that_is_not_a_ticket_is_rejected()
	{
		Assert.Throws<FormatException>(() => new PrintTicket(new MemoryStream(new byte[] { 1, 2, 3 })));
		Assert.Throws<FormatException>(() => new PrintTicket(
			new MemoryStream(System.Text.Encoding.UTF8.GetBytes("<other/>"))));
		Assert.Throws<ArgumentNullException>(() => new PrintTicket(null!));
	}

	[Fact]
	public void The_enum_values_match_WPF()
	{
		Assert.Equal(2, (int)Duplexing.TwoSidedShortEdge);
		Assert.Equal(3, (int)Duplexing.TwoSidedLongEdge);
		Assert.Equal(1, (int)Stapling.SaddleStitch);
		Assert.Equal(2, (int)Stapling.StapleBottomLeft);
		Assert.Equal(8, (int)Stapling.StapleTopLeft);
		Assert.Equal(9, (int)Stapling.StapleTopRight);
		Assert.Equal(10, (int)Stapling.None);
		Assert.Equal(5, (int)PageMediaSizeName.ISOA3);
		Assert.Equal(8, (int)PageMediaSizeName.ISOA4);
		Assert.Equal(11, (int)PageMediaSizeName.ISOA5);
		Assert.Equal(88, (int)PageMediaSizeName.NorthAmericaExecutive);
		Assert.Equal(91, (int)PageMediaSizeName.NorthAmericaLegal);
		Assert.Equal(93, (int)PageMediaSizeName.NorthAmericaLetter);
		Assert.Equal(110, (int)PageMediaSizeName.NorthAmericaTabloid);
	}

	[Fact]
	public void The_print_schema_option_names_survive_the_renumbering()
	{
		var ticket = new PrintTicket { Duplexing = Duplexing.TwoSidedShortEdge, Stapling = Stapling.StapleTopRight };
		var back = new PrintTicket(ticket.GetXmlStream());
		Assert.Equal(Duplexing.TwoSidedShortEdge, back.Duplexing);
		Assert.Equal(Stapling.StapleTopRight, back.Stapling);
		Assert.Contains("psk:TwoSidedShortEdge", new StreamReader(ticket.GetXmlStream()).ReadToEnd());
	}

	[Fact]
	public void Changing_a_property_raises_PropertyChanged_once()
	{
		var ticket = new PrintTicket();
		var names = new System.Collections.Generic.List<string?>();
		((System.ComponentModel.INotifyPropertyChanged)ticket).PropertyChanged += (_, e) => names.Add(e.PropertyName);
		ticket.CopyCount = 3;
		ticket.CopyCount = 3;
		ticket.Duplexing = Duplexing.OneSided;
		Assert.Equal(new[] { "CopyCount", "Duplexing" }, names);
	}
}
