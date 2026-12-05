using System;
using System.Collections.Generic;
using System.Linq;
using global::Windows.Graphics.Printing;
using global::Windows.Graphics.Printing.OptionDetails;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Printing;
using WpfControls = System.Windows.Controls;

namespace Gtk4.WinUI.Platform;

/// <summary>What the print dialog returned.</summary>
readonly struct PrintChoice
{
	public PrintChoice(Gtk.PageSetup pageSetup, Gtk.PrintSettings settings)
	{
		PageSetup = pageSetup;
		Settings = settings;
	}

	public Gtk.PageSetup PageSetup { get; }

	public Gtk.PrintSettings Settings { get; }
}

/// <summary>One print job: the task request, the dialog, the pagination and the <c>Gtk.PrintOperation</c>.</summary>
static class PrintJob
{
	const double PointsPerDip = 72.0 / 96.0;

	/// <summary>Shows the setup dialog (null: cancelled). Tests replace it; the default is the engine's own dialog.</summary>
	public static Func<Gtk.Window?, PrintChoice?> Presenter { get; set; } = ShowDialog;

	/// <summary>A PDF to write instead of printing; tests set it, which also keeps the job off any printer.</summary>
	public static string? ExportFilename { get; set; }

	/// <summary>Restores the real dialog and drops the export file name.</summary>
	public static void Reset()
	{
		Presenter = ShowDialog;
		ExportFilename = null;
	}

	public static bool Run(PrintManager manager, ulong window, Action<PrintTaskRequestedEventArgs> raise)
	{
		var options = new PrintTaskOptions();
		var wait = new DeferralWait();
		var request = new PrintTaskRequest(options, wait.Complete);
		raise(new PrintTaskRequestedEventArgs(request));
		if (request.Deferred)
			wait.Wait();
		var task = request.Task;
		if (task == null)
			return false;

		var sourceWait = new DeferralWait();
		var sourceArgs = new PrintTaskSourceRequestedArgs(sourceWait.Complete);
		request.SourceRequested!(sourceArgs);
		if (sourceArgs.Deferred)
			sourceWait.Wait();
		task.Source = sourceArgs.Source;
		if (!(sourceArgs.Source is PrintDocumentSource source))
		{
			task.RaiseCompleted(PrintTaskCompletion.Failed);
			return true;
		}

		var choice = Presenter(OwnerOf(window));
		if (choice == null)
		{
			task.RaiseCompleted(PrintTaskCompletion.Canceled);
			return true;
		}
		Apply(choice.Value, options);
		PrintTaskOptionDetails.GetFromPrintTaskOptions(options).RaiseBeginValidation();

		IReadOnlyList<UIElement> pages;
		try
		{
			pages = source.Document.BuildPages(options);
		}
		catch (Exception)
		{
			task.RaiseCompleted(PrintTaskCompletion.Failed);
			throw;
		}
		task.RaiseProgressing((uint)pages.Count);
		var selected = Select(pages.Count, options.CustomPageRanges);
		if (selected.Length == 0)
		{
			task.RaiseCompleted(PrintTaskCompletion.Abandoned);
			return true;
		}
		task.RaiseSubmitting();
		try
		{
			Print(task.Title, pages, selected, choice.Value);
		}
		catch (Exception)
		{
			task.RaiseCompleted(PrintTaskCompletion.Failed);
			throw;
		}
		task.RaiseCompleted(PrintTaskCompletion.Submitted);
		return true;
	}

	/// <summary>The one-based pages to print: the ranges clipped to the page count, or every page without ranges.</summary>
	public static int[] Select(int pageCount, IEnumerable<PrintPageRange> ranges)
	{
		var list = ranges.ToList();
		if (list.Count == 0)
			return Enumerable.Range(1, pageCount).ToArray();
		return list.SelectMany(r => Enumerable.Range(r.FirstPageNumber, r.LastPageNumber - r.FirstPageNumber + 1))
			.Where(p => p <= pageCount).Distinct().OrderBy(p => p).ToArray();
	}

	/// <summary>Copies what the dialog chose into the task options.</summary>
	public static void Apply(PrintChoice choice, PrintTaskOptions options)
	{
		var settings = choice.Settings;
		options.NumberOfCopies = (uint)Math.Max(1, settings.NCopies);
		options.Collation = settings.Collate ? PrintCollation.Collated : PrintCollation.Uncollated;
		options.ColorMode = settings.UseColor ? PrintColorMode.Color : PrintColorMode.Monochrome;
		options.Orientation = choice.PageSetup.Orientation switch
		{
			Gtk.PageOrientation.Landscape => PrintOrientation.Landscape,
			Gtk.PageOrientation.ReverseLandscape => PrintOrientation.LandscapeFlipped,
			Gtk.PageOrientation.ReversePortrait => PrintOrientation.PortraitFlipped,
			_ => PrintOrientation.Portrait,
		};
		options.MediaSize = choice.PageSetup.PaperSize?.Name switch
		{
			"iso_a3" => PrintMediaSize.IsoA3,
			"iso_a4" => PrintMediaSize.IsoA4,
			"iso_a5" => PrintMediaSize.IsoA5,
			"iso_a6" => PrintMediaSize.IsoA6,
			"na_letter" => PrintMediaSize.NorthAmericaLetter,
			"na_legal" => PrintMediaSize.NorthAmericaLegal,
			"na_executive" => PrintMediaSize.NorthAmericaExecutive,
			_ => PrintMediaSize.Default,
		};
		options.CustomPageRanges.Clear();
		if (settings.PrintPages == Gtk.PrintPages.Ranges)
			foreach (var range in settings.GetPageRanges())
				options.CustomPageRanges.Add(new PrintPageRange(range.Start + 1, Math.Max(range.Start, range.End) + 1));
	}

	static void Print(string title, IReadOnlyList<UIElement> pages, int[] selected, PrintChoice choice)
	{
		var settings = choice.Settings.Copy();
		// The pages are already chosen: GTK must not apply the dialog's ranges to the reduced list again.
		settings.PrintPages = Gtk.PrintPages.All;
		var op = new Gtk.PrintOperation
		{
			JobName = title,
			NPages = selected.Length,
			Unit = Gtk.Unit.Points,
			UseFullPage = true,
			PrintSettings = settings,
			DefaultPageSetup = choice.PageSetup,
		};
		string? export = ExportFilename;
		if (export != null)
			op.ExportFilename = export;
		Exception? failure = null;
		op.DrawPage += (o, args) =>
		{
			try
			{
				Draw(pages[selected[args.PageNr] - 1], args.Context);
			}
			catch (Exception ex)
			{
				failure = ex;
			}
		};
		var result = op.Run(export != null ? Gtk.PrintOperationAction.Export : Gtk.PrintOperationAction.Print, null!);
		if (failure != null)
			throw failure;
		if (result == Gtk.PrintOperationResult.Error)
			throw new InvalidOperationException("The print job failed.");
	}

	static void Draw(UIElement page, Gtk.PrintContext context)
	{
		page.Measure(new global::Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
		if (page.Peer.VisualParent == null)
			page.Arrange(new global::Windows.Foundation.Rect(new global::Windows.Foundation.Point(0, 0), page.DesiredSize));
		using var surface = PagePainter.Capture(page.Peer);
		if (surface == null)
			return;
		var cr = context.CairoContext;
		cr.Save();
		cr.Scale(PointsPerDip, PointsPerDip);
		cr.SetSourceSurface(surface, 0, 0);
		cr.Paint();
		cr.Restore();
	}

	static Gtk.Window? OwnerOf(ulong window)
	{
		var owner = window == 0 ? null : WindowRegistry.Find(window);
		return owner?.Peer.Widget as Gtk.Window;
	}

	static PrintChoice? ShowDialog(Gtk.Window? parent)
	{
		var setup = WpfControls.PrintDialog.Presenter(parent);
		return setup == null ? (PrintChoice?)null : new PrintChoice(setup.Value.PageSetup, setup.Value.Settings);
	}

	/// <summary>Lets a handler finish later: <see cref="Wait"/> runs the main loop until <see cref="Complete"/>.</summary>
	sealed class DeferralWait
	{
		volatile bool _done;
		GLib.MainLoop? _loop;

		public void Complete()
		{
			_done = true;
			_loop?.Quit();
		}

		public void Wait()
		{
			if (_done)
				return;
			_loop = new GLib.MainLoop();
			if (!_done)
				_loop.Run();
		}
	}
}
