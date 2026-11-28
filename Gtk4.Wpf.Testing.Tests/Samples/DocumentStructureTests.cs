using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Xps.Packaging;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Samples;

/// <summary>
/// WPF-Samples "Documents/Fixed Documents/DocumentStructure", unmodified: opens its own XPS documents and adds the
/// story fragments of its structure files to a copy.
/// </summary>
public class DocumentStructureTests : WpfUiWindowTest<global::DocumentStructure.MainWindow>
{
	static string ContentFolder => Path.Combine(AppContext.BaseDirectory, "DocumentStructure", "content");

	static string Unstructured => Path.Combine(ContentFolder, "Spec_withoutStructure.xps");

	global::DocumentStructure.MainWindow Window => (global::DocumentStructure.MainWindow)App.Window;

	static MethodInfo Method(string name) => typeof(global::DocumentStructure.MainWindow)
		.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!;

	bool Open(string path) => App.Invoke(() => (bool)Method("OpenDocument").Invoke(Window, new object[] { path })!);

	int PageCount => App.Invoke(() => Window.DocViewer.Document!.DocumentPaginator.PageCount);

	[WpfUiFact]
	public void The_window_starts_with_the_prompt_to_open_the_unstructured_document()
	{
		Assert.NotNull(App.TryFind(By.Name("Click 'File | Open...' and select the file 'Spec_withoutStructure.xps'.")));
		Assert.Null(App.Invoke(() => Window.DocViewer.Document));
	}

	[WpfUiFact]
	public void Opening_the_sample_document_shows_its_two_pages()
	{
		Assert.True(Open(Unstructured));

		Assert.IsType<FixedDocumentSequence>(App.Invoke(() => Window.DocViewer.Document));
		Assert.Equal(2, PageCount);
		Assert.Contains("Spec_withoutStructure.xps", App.Invoke(() => Window.Title));
	}

	[WpfUiFact]
	public void Add_structure_stores_the_two_structure_files_as_story_fragments_of_the_copy()
	{
		string target = Path.Combine(Path.GetTempPath(), "structured-" + Guid.NewGuid().ToString("N") + ".xps");
		string previous = Directory.GetCurrentDirectory();
		try
		{
			// The sample reads FixedPage1_structure.xaml and FixedPage2_structure.xaml from the working directory.
			Directory.SetCurrentDirectory(ContentFolder);
			App.Invoke(() => Method("AddDocumentStructure").Invoke(Window,
				new object[] { Unstructured, new string[0], target }));
		}
		catch
		{
			File.Delete(target);
			throw;
		}
		finally
		{
			Directory.SetCurrentDirectory(previous);
		}

		try
		{
			// The sample reopens the new file and shows it.
			Assert.Equal(2, PageCount);

			using (var xps = new XpsDocument(target, FileAccess.Read))
			{
				var pages = xps.FixedDocumentSequenceReader!.FixedDocuments.First().FixedPages;
				Assert.Equal(2, pages.Count);
				for (int i = 0; i < pages.Count; i++)
				{
					var fragment = pages[i].StoryFragment;
					Assert.NotNull(fragment);
					using var stream = fragment!.GetStream();
					using var bytes = new MemoryStream();
					stream.CopyTo(bytes);
					string expected = Path.Combine(ContentFolder, "FixedPage" + (i + 1) + "_structure.xaml");
					Assert.Equal(File.ReadAllBytes(expected), bytes.ToArray());
				}
			}
		}
		finally
		{
			App.Invoke(() => Method("CloseDocument").Invoke(Window, null));
			File.Delete(target);
		}
	}
}
