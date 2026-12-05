using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Gtk4.WinUI.Platform;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Printing;
using Windows.Foundation;
using Windows.Graphics.Printing;
using Windows.Graphics.Printing.OptionDetails;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The print job, from PrintManager to a PDF written by Gtk.PrintOperation (the export action, so no dialog opens and
/// no printer is used). The setup dialog is replaced by a function that answers with prepared GTK settings.
/// </summary>
public class PrintingTests : GtkTestBase, IDisposable
{
	readonly string _directory = Path.Combine(Path.GetTempPath(), "gtk4winui-print-" + Guid.NewGuid().ToString("N"));
	readonly PrintManager _manager = PrintManager.GetForCurrentView();
	readonly List<PrintTask> _tasks = new List<PrintTask>();

	public PrintingTests()
	{
		Directory.CreateDirectory(_directory);
		PrintJob.ExportFilename = Path.Combine(_directory, "job.pdf");
	}

	string Pdf => PrintJob.ExportFilename!;

	public void Dispose()
	{
		PrintJob.Reset();
		if (Directory.Exists(_directory))
			Directory.Delete(_directory, true);
	}

	static PrintChoice A4(Action<Gtk.PrintSettings>? configure = null, Gtk.PageOrientation? orientation = null)
	{
		var setup = new Gtk.PageSetup { PaperSize = Gtk.PaperSize.A4 };
		if (orientation != null)
			setup.Orientation = orientation.Value;
		var settings = new Gtk.PrintSettings();
		configure?.Invoke(settings);
		return new PrintChoice(setup, settings);
	}

	static Border Page(string text, double width = 300, double height = 200) => new Border
	{
		Width = width,
		Height = height,
		Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 200, 40, 40)),
		Child = new TextBlock { Text = text },
	};

	PrintDocument Document(int pages, List<string>? log = null)
	{
		var document = new PrintDocument();
		document.Paginate += (s, e) =>
		{
			log?.Add("paginate");
			document.SetPreviewPageCount(pages, PreviewPageCountType.Final);
		};
		document.AddPages += (s, e) =>
		{
			log?.Add("addpages");
			for (int i = 1; i <= pages; i++)
				document.AddPage(Page("Page " + i));
			document.AddPagesComplete();
		};
		return document;
	}

	/// <summary>Runs a job for <paramref name="document"/> and returns what ShowPrintUIAsync answered.</summary>
	bool Print(PrintDocument document, Action<PrintTask>? configure = null)
	{
		TypedEventHandler<PrintManager, PrintTaskRequestedEventArgs> handler = (m, a) =>
		{
			var task = a.Request.CreatePrintTask("Test job", args => args.SetSource(document.DocumentSource));
			_tasks.Add(task);
			configure?.Invoke(task);
		};
		_manager.PrintTaskRequested += handler;
		try
		{
			return PrintManager.ShowPrintUIAsync().AsTask().Result;
		}
		finally
		{
			_manager.PrintTaskRequested -= handler;
		}
	}

	/// <summary>The PDF as text: the file itself and every stream that inflates (cairo keeps its page objects in object streams).</summary>
	static string PdfText(string path)
	{
		var bytes = File.ReadAllBytes(path);
		var text = new StringBuilder(Encoding.Latin1.GetString(bytes));
		int at = 0;
		while ((at = IndexOf(bytes, "stream", at)) >= 0)
		{
			int start = at + "stream".Length;
			while (start < bytes.Length && (bytes[start] == 13 || bytes[start] == 10))
				start++;
			int end = IndexOf(bytes, "endstream", start);
			if (end < 0)
				break;
			try
			{
				using var inflater = new System.IO.Compression.ZLibStream(
					new MemoryStream(bytes, start, end - start), System.IO.Compression.CompressionMode.Decompress);
				using var output = new MemoryStream();
				inflater.CopyTo(output);
				text.Append('\n').Append(Encoding.Latin1.GetString(output.ToArray()));
			}
			catch (Exception)
			{
				// Not a deflate stream (an image or a font): nothing to read.
			}
			at = end + "endstream".Length;
		}
		return text.ToString();
	}

	static int IndexOf(byte[] data, string word, int from)
	{
		var pattern = Encoding.ASCII.GetBytes(word);
		for (int i = from; i <= data.Length - pattern.Length; i++)
		{
			int j = 0;
			while (j < pattern.Length && data[i + j] == pattern[j])
				j++;
			if (j == pattern.Length)
				return i;
		}
		return -1;
	}

	static int PageCount(string path) => Regex.Matches(PdfText(path), @"/Type\s*/Page(?![s\w])").Count;

	static int ImageCount(string path) => Regex.Matches(PdfText(path), @"/Subtype\s*/Image").Count;

	[Fact]
	public void The_job_paginates_then_adds_pages_and_writes_one_pdf_page_per_element()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			PrintJob.Presenter = _ => A4();
			var log = new List<string>();
			var completed = new List<PrintTaskCompletion>();
			var steps = new List<string>();
			bool shown = Print(Document(3, log), task =>
			{
				task.Submitting += (s, e) => steps.Add("submitting");
				task.Progressing += (s, e) => steps.Add("pages:" + e.DocumentPageCount);
				task.Completed += (s, e) => completed.Add(e.Completion);
			});
			Assert.True(shown);
			Assert.Equal(new[] { "paginate", "addpages" }, log);
			Assert.Equal(new[] { "pages:3", "submitting" }, steps);
			Assert.Equal(new[] { PrintTaskCompletion.Submitted }, completed);
			Assert.True(File.Exists(Pdf));
			Assert.Equal(3, PageCount(Pdf));
			Assert.True(ImageCount(Pdf) >= 3, "Each page should have been painted as an image.");
			var pdf = PdfText(Pdf);
			var box = Regex.Match(pdf, @"/MediaBox\s*\[\s*0\s+0\s+([\d.]+)\s+([\d.]+)\s*\]");
			Assert.True(box.Success);
			Assert.Equal(595.3, double.Parse(box.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 0);
			Assert.Equal(841.9, double.Parse(box.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture), 0);
		});
	}

	[Fact]
	public void A_cancelled_dialog_completes_the_task_as_canceled_and_prints_nothing()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			PrintJob.Presenter = _ => null;
			var log = new List<string>();
			var completed = new List<PrintTaskCompletion>();
			Assert.True(Print(Document(2, log), t => t.Completed += (s, e) => completed.Add(e.Completion)));
			Assert.Equal(new[] { PrintTaskCompletion.Canceled }, completed);
			Assert.Empty(log);
			Assert.False(File.Exists(Pdf));
		});
	}

	[Fact]
	public void A_request_that_creates_no_task_shows_nothing()
	{
		Run(() =>
		{
			bool presented = false;
			PrintJob.Presenter = _ =>
			{
				presented = true;
				return A4();
			};
			_manager.PrintTaskRequested += NoTask;
			try
			{
				Assert.False(PrintManager.ShowPrintUIAsync().AsTask().Result);
			}
			finally
			{
				_manager.PrintTaskRequested -= NoTask;
			}
			Assert.False(presented);
			static void NoTask(PrintManager m, PrintTaskRequestedEventArgs a)
			{
			}
		});
	}

	[Fact]
	public void A_source_that_is_not_a_PrintDocument_fails_the_task()
	{
		Run(() =>
		{
			PrintJob.Presenter = _ => A4();
			var completed = new List<PrintTaskCompletion>();
			TypedEventHandler<PrintManager, PrintTaskRequestedEventArgs> handler = (m, a) =>
			{
				var task = a.Request.CreatePrintTask("x", args => args.SetSource(new ForeignSource()));
				task.Completed += (s, e) => completed.Add(e.Completion);
			};
			_manager.PrintTaskRequested += handler;
			try
			{
				Assert.True(PrintManager.ShowPrintUIAsync().AsTask().Result);
			}
			finally
			{
				_manager.PrintTaskRequested -= handler;
			}
			Assert.Equal(new[] { PrintTaskCompletion.Failed }, completed);
			Assert.False(File.Exists(Pdf));
		});
	}

	sealed class ForeignSource : IPrintDocumentSource
	{
	}

	[Fact]
	public void The_page_ranges_of_the_dialog_choose_the_printed_pages()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			PrintTaskOptions? seen = null;
			PrintJob.Presenter = _ => A4(s =>
			{
				s.PrintPages = Gtk.PrintPages.Ranges;
				s.SetPageRanges(new[] { new Gtk.PageRange { Start = 1, End = 2 } });
			});
			var document = Document(4);
			document.AddPages += (s, e) => seen = e.PrintTaskOptions;
			Assert.True(Print(document));
			Assert.Equal(2, PageCount(Pdf));
			var range = Assert.Single(seen!.CustomPageRanges);
			Assert.Equal((2, 3), (range.FirstPageNumber, range.LastPageNumber));
		});
	}

	[Fact]
	public void The_dialog_choices_reach_the_task_options_before_pagination()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			PrintJob.Presenter = _ => A4(s =>
			{
				s.NCopies = 3;
				s.Collate = true;
				s.UseColor = false;
			}, Gtk.PageOrientation.Landscape);
			PrintPageDescription? description = null;
			PrintTaskOptions? options = null;
			var document = Document(1);
			document.Paginate += (s, e) =>
			{
				options = e.PrintTaskOptions;
				description = e.PrintTaskOptions.GetPageDescription(1);
			};
			Assert.True(Print(document));
			Assert.Equal(3u, options!.NumberOfCopies);
			Assert.Equal(PrintCollation.Collated, options.Collation);
			Assert.Equal(PrintColorMode.Monochrome, options.ColorMode);
			Assert.Equal(PrintOrientation.Landscape, options.Orientation);
			Assert.Equal(PrintMediaSize.IsoA4, options.MediaSize);
			Assert.True(description!.Value.PageSize.Width > description.Value.PageSize.Height);
			Assert.Equal(1122.5, description.Value.PageSize.Width, 1);
			Assert.Equal(793.7, description.Value.PageSize.Height, 1);
		});
	}

	[Fact]
	public void Custom_options_are_reachable_from_the_task_options()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			PrintJob.Presenter = _ => A4();
			string? changed = null;
			PrintCustomItemListOptionDetails? list = null;
			Assert.True(Print(Document(1), task =>
			{
				var details = PrintTaskOptionDetails.GetFromPrintTaskOptions(task.Options);
				details.DisplayedOptions.Clear();
				details.DisplayedOptions.Add(StandardPrintTaskOptions.Copies);
				list = details.CreateItemListOption("Content", "Content");
				list.AddItem("a", "A");
				list.AddItem("b", "B");
				details.OptionChanged += (s, e) => changed = (string)e.OptionId;
				list.TrySetValue("b");
			}));
			Assert.Equal("Content", changed);
			Assert.Equal("b", list!.Value);
		});
	}

	/// <summary>Runs <paramref name="action"/> on the GLib loop after <paramref name="milliseconds"/>.</summary>
	static void Later(uint milliseconds, Action action) =>
		GLib.Timeout.Add(milliseconds, new GLib.TimeoutHandler(() =>
		{
			action();
			return false;
		}));

	[Fact]
	public void Deferrals_in_the_request_and_source_handlers_are_waited_for()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			PrintJob.Presenter = _ => A4();
			var document = Document(1);
			bool taskCreatedAfterHandler = false;
			TypedEventHandler<PrintManager, PrintTaskRequestedEventArgs> handler = (m, a) =>
			{
				var deferral = a.Request.GetDeferral();
				Later(30, () =>
				{
					a.Request.CreatePrintTask("deferred", args =>
					{
						var inner = args.GetDeferral();
						Later(30, () =>
						{
							args.SetSource(document.DocumentSource);
							inner.Complete();
						});
					});
					taskCreatedAfterHandler = true;
					deferral.Complete();
				});
			};
			_manager.PrintTaskRequested += handler;
			try
			{
				Assert.True(PrintManager.ShowPrintUIAsync().AsTask().Result);
			}
			finally
			{
				_manager.PrintTaskRequested -= handler;
			}
			Assert.True(taskCreatedAfterHandler);
			Assert.Equal(1, PageCount(Pdf));
		});
	}

	[Fact]
	public void Pages_added_after_the_handler_returned_are_printed_once_AddPagesComplete_is_called()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			PrintJob.Presenter = _ => A4();
			var document = new PrintDocument();
			document.AddPages += (s, e) => Later(40, () =>
			{
				document.AddPage(Page("late 1"));
				document.AddPage(Page("late 2"));
				document.AddPagesComplete();
			});
			Assert.True(Print(document));
			Assert.Equal(2, PageCount(Pdf));
		});
	}

	[Fact]
	public void A_job_that_never_completes_its_pages_is_abandoned_after_the_timeout()
	{
		Run(() =>
		{
			PrintJob.Presenter = _ => A4();
			var timeout = PrintDocument.AddPagesTimeout;
			PrintDocument.AddPagesTimeout = TimeSpan.FromMilliseconds(100);
			try
			{
				var completed = new List<PrintTaskCompletion>();
				Assert.True(Print(new PrintDocument(), t => t.Completed += (s, e) => completed.Add(e.Completion)));
				Assert.Equal(new[] { PrintTaskCompletion.Abandoned }, completed);
			}
			finally
			{
				PrintDocument.AddPagesTimeout = timeout;
			}
		});
	}

	[Fact]
	public void BeginValidation_is_raised_before_pagination()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			PrintJob.Presenter = _ => A4();
			var log = new List<string>();
			Assert.True(Print(Document(1, log), task =>
				PrintTaskOptionDetails.GetFromPrintTaskOptions(task.Options).BeginValidation +=
					(s, e) => log.Add("validate")));
			Assert.Equal(new[] { "validate", "paginate", "addpages" }, log);
		});
	}

	[Fact]
	public void A_second_task_for_one_request_is_refused_and_the_interop_entry_points_return_managers()
	{
		Run(() =>
		{
			PrintJob.Presenter = _ => A4();
			TypedEventHandler<PrintManager, PrintTaskRequestedEventArgs> handler = (m, a) =>
			{
				a.Request.CreatePrintTask("one", args => { });
				Assert.Throws<InvalidOperationException>(() => a.Request.CreatePrintTask("two", args => { }));
			};
			_manager.PrintTaskRequested += handler;
			try
			{
				PrintManager.ShowPrintUIAsync().AsTask().Wait();
			}
			finally
			{
				_manager.PrintTaskRequested -= handler;
			}
			Assert.True(PrintManager.IsSupported());
			var window = new IntPtr(0x4242);
			Assert.Same(PrintManagerInterop.GetForWindow(window), PrintManagerInterop.GetForWindow(window));
			Assert.NotSame(PrintManagerInterop.GetForWindow(window), _manager);
		});
	}

	[Fact]
	public void PrintDocument_exposes_its_source_and_checks_its_arguments()
	{
		Run(() =>
		{
			var document = new PrintDocument();
			Assert.NotNull(document.DocumentSource);
			Assert.Same(document.DocumentSource, document.DocumentSource);
			Assert.Throws<ArgumentNullException>(() => document.AddPage(null!));
			Assert.Throws<ArgumentOutOfRangeException>(() => document.SetPreviewPageCount(-1, PreviewPageCountType.Final));
			Assert.Throws<ArgumentOutOfRangeException>(() => document.SetPreviewPage(0, new Border()));
			document.InvalidatePreview();
			Assert.Equal(new[] { 1, 3 }, PrintJob.Select(4, new[] { new PrintPageRange(1), new PrintPageRange(3, 9) })
				.Where(p => p != 2 && p != 4));
			Assert.Equal(new[] { 1, 2, 3 }, PrintJob.Select(3, Array.Empty<PrintPageRange>()));
		});
	}
}
