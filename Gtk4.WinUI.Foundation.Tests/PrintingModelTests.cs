using System;
using System.Linq;
using Windows.Graphics.Printing;
using Windows.Graphics.Printing.OptionDetails;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>The model of a print job: options, page descriptions, page ranges and custom options.</summary>
public sealed class PrintingModelTests
{
	[Fact]
	public void PrintPageRange_checks_its_ends()
	{
		var range = new PrintPageRange(2, 4);
		Assert.Equal(2, range.FirstPageNumber);
		Assert.Equal(4, range.LastPageNumber);
		var single = new PrintPageRange(7);
		Assert.Equal(7, single.FirstPageNumber);
		Assert.Equal(7, single.LastPageNumber);
		Assert.Throws<ArgumentOutOfRangeException>(() => new PrintPageRange(0, 1));
		Assert.Throws<ArgumentOutOfRangeException>(() => new PrintPageRange(3, 2));
	}

	[Theory]
	[InlineData(PrintMediaSize.IsoA4, PrintOrientation.Portrait, 793.7, 1122.5)]
	[InlineData(PrintMediaSize.IsoA4, PrintOrientation.Landscape, 1122.5, 793.7)]
	[InlineData(PrintMediaSize.NorthAmericaLetter, PrintOrientation.Default, 816, 1056)]
	[InlineData(PrintMediaSize.NorthAmericaLegal, PrintOrientation.LandscapeFlipped, 1344, 816)]
	[InlineData(PrintMediaSize.Default, PrintOrientation.Portrait, 816, 1056)]
	public void GetPageDescription_follows_the_media_size_and_orientation(
		PrintMediaSize size, PrintOrientation orientation, double width, double height)
	{
		var options = NewOptions();
		options.MediaSize = size;
		options.Orientation = orientation;
		var page = options.GetPageDescription(1);
		Assert.Equal(width, page.PageSize.Width, 1);
		Assert.Equal(height, page.PageSize.Height, 1);
		Assert.Equal(24, page.ImageableRect.X);
		Assert.Equal(width - 48, page.ImageableRect.Width, 1);
		Assert.Equal(300u, page.DpiX);
	}

	[Fact]
	public void The_options_have_the_documented_defaults_and_a_page_range_selection()
	{
		var options = NewOptions();
		Assert.Equal(1u, options.NumberOfCopies);
		Assert.Equal(1u, options.MinCopies);
		Assert.Equal(999u, options.MaxCopies);
		Assert.Contains(StandardPrintTaskOptions.Copies, options.DisplayedOptions);
		Assert.False(options.PageRangeOptions.AllowCustomSetOfPages);
		options.PageRangeOptions.AllowCustomSetOfPages = true;
		Assert.True(options.PageRangeOptions.AllowCustomSetOfPages);
		Assert.Throws<NotSupportedException>(() => options.GetPagePrintTicket(new PrintPageInfo()));
	}

	[Fact]
	public void The_standard_option_ids_are_distinct_strings()
	{
		var ids = new[]
		{
			StandardPrintTaskOptions.Binding, StandardPrintTaskOptions.Bordering, StandardPrintTaskOptions.Collation,
			StandardPrintTaskOptions.ColorMode, StandardPrintTaskOptions.Copies, StandardPrintTaskOptions.CustomPageRanges,
			StandardPrintTaskOptions.Duplex, StandardPrintTaskOptions.HolePunch, StandardPrintTaskOptions.InputBin,
			StandardPrintTaskOptions.MediaSize, StandardPrintTaskOptions.MediaType, StandardPrintTaskOptions.NUp,
			StandardPrintTaskOptions.Orientation, StandardPrintTaskOptions.PrintQuality, StandardPrintTaskOptions.Staple,
		};
		Assert.All(ids, id => Assert.False(string.IsNullOrEmpty(id)));
		Assert.Equal(ids.Length, ids.Distinct().Count());
	}

	[Fact]
	public void GetFromPrintTaskOptions_returns_the_same_details_for_the_same_options()
	{
		var options = NewOptions();
		var details = PrintTaskOptionDetails.GetFromPrintTaskOptions(options);
		Assert.Same(details, PrintTaskOptionDetails.GetFromPrintTaskOptions(options));
		Assert.NotSame(details, PrintTaskOptionDetails.GetFromPrintTaskOptions(NewOptions()));
		Assert.Same(options.DisplayedOptions, details.DisplayedOptions);
		Assert.Equal(options.GetPageDescription(1).PageSize, details.GetPageDescription(1).PageSize);
		Assert.Throws<ArgumentNullException>(() => PrintTaskOptionDetails.GetFromPrintTaskOptions(null!));
	}

	[Fact]
	public void An_item_list_option_accepts_only_the_ids_it_has_and_reports_the_change()
	{
		var details = PrintTaskOptionDetails.GetFromPrintTaskOptions(NewOptions());
		string? changed = null;
		details.OptionChanged += (sender, args) => changed = (string)args.OptionId;
		var list = details.CreateItemListOption("Content", "Content");
		list.AddItem("all", "Everything");
		list.AddItem("sel", "Selection");
		Assert.Same(list, details.Options["Content"]);
		Assert.Equal(PrintOptionType.ItemList, list.OptionType);
		Assert.Equal("Content", list.OptionId);
		Assert.Equal("all", list.Value);
		Assert.Equal(2, list.Items.Count);
		Assert.Equal("Selection", ((PrintCustomItemDetails)list.Items[1]).ItemDisplayName);

		Assert.False(list.TrySetValue("nope"));
		Assert.NotEmpty(list.ErrorText);
		Assert.Null(changed);
		Assert.True(list.TrySetValue("sel"));
		Assert.Equal("sel", list.Value);
		Assert.Equal(string.Empty, list.ErrorText);
		Assert.Equal("Content", changed);
		Assert.Throws<ArgumentException>(() => list.AddItem("sel", "again"));
		Assert.Throws<ArgumentException>(() => details.CreateItemListOption("", "x"));
	}

	[Fact]
	public void Toggle_and_text_options_check_the_type_of_the_value()
	{
		var details = PrintTaskOptionDetails.GetFromPrintTaskOptions(NewOptions());
		int changes = 0;
		details.OptionChanged += (sender, args) => changes++;
		var toggle = details.CreateToggleOption("Header", "Print header");
		Assert.Equal(false, toggle.Value);
		Assert.False(toggle.TrySetValue("yes"));
		Assert.True(toggle.TrySetValue(true));
		Assert.Equal(true, toggle.Value);
		var text = details.CreateTextOption("Title", "Title");
		text.MaxCharacters = 4;
		Assert.False(text.TrySetValue("too long"));
		Assert.False(text.TrySetValue(5));
		Assert.True(text.TrySetValue("Memo"));
		Assert.Equal("Memo", text.Value);
		Assert.Equal(PrintOptionStates.Enabled, text.State);
		Assert.Equal(2, changes);
	}

	[Fact]
	public void The_page_range_option_parses_text_into_the_custom_page_ranges()
	{
		var options = NewOptions();
		var details = PrintTaskOptionDetails.GetFromPrintTaskOptions(options);
		var option = (PrintPageRangeOptionDetails)details.Options[StandardPrintTaskOptions.CustomPageRanges];
		Assert.True(option.TrySetValue("1-3, 5"));
		Assert.Equal("1-3, 5", option.Value);
		Assert.Equal(new[] { (1, 3), (5, 5) }, options.CustomPageRanges.Select(r => (r.FirstPageNumber, r.LastPageNumber)));
		Assert.False(option.TrySetValue("3-1"));
		Assert.False(option.TrySetValue("a-b"));
		Assert.False(option.TrySetValue("0"));
		Assert.NotEmpty(option.ErrorText);
		Assert.Equal(2, options.CustomPageRanges.Count);
		Assert.True(option.TrySetValue(string.Empty));
		Assert.Empty(options.CustomPageRanges);
	}

	// The constructor is internal on purpose (the app gets its options from the print request).
	static PrintTaskOptions NewOptions() =>
		(PrintTaskOptions)Activator.CreateInstance(typeof(PrintTaskOptions), true)!;
}
