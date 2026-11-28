using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Xps.Packaging;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Samples;

/// <summary>
/// WPF-Samples "Documents/Fixed Documents/DocumentSerialization", unmodified: the thumbnail viewer opens its own
/// FlowDocument and saves it through the registered serializer plug-ins.
/// </summary>
public class DocumentSerializationTests : WpfUiTest<global::DocumentSerialization.ThumbViewerApp>
{
	static string Chocolate => Path.Combine(AppContext.BaseDirectory, "DocumentSerialization", "content",
		"chocolate", "chocolate.xaml");

	global::DocumentSerialization.ThumbViewer Viewer => (global::DocumentSerialization.ThumbViewer)App.Window;

	bool Open(string path) => App.Invoke(() => (bool)typeof(global::DocumentSerialization.ThumbViewer)
		.GetMethod("OpenFile", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(Viewer, new object[] { path })!);

	[WpfUiFact]
	public void The_viewer_starts_with_the_xaml_xps_text_and_html_serializers_installed()
	{
		var names = App.Invoke(() => new SerializerProvider().InstalledSerializers.Select(s => s.DisplayName).ToList());

		Assert.Contains("XPS Document", names);
		Assert.Equal(5, names.Count);
		Assert.IsType<global::DocumentSerialization.ThumbViewer>(App.Window);
	}

	[WpfUiFact]
	public void Opening_the_chocolate_document_shows_it_as_a_flow_document()
	{
		Assert.True(Open(Chocolate));

		Assert.IsType<FlowDocument>(App.Invoke(() => Viewer.Document));
	}

	[WpfUiFact]
	public void Saving_to_xps_writes_a_package_that_reads_back_with_the_document_text()
	{
		Assert.True(Open(Chocolate));
		string target = Path.Combine(Path.GetTempPath(), "serialized-" + Guid.NewGuid().ToString("N") + ".xps");
		try
		{
			Assert.True(App.Invoke(() => Viewer.SaveDocumentAsFile(target)));

			using var xps = new XpsDocument(target, FileAccess.Read);
			var pages = xps.FixedDocumentSequenceReader!.FixedDocuments.Single().FixedPages;
			Assert.NotEmpty(pages);
			string text = string.Concat(pages.Select(p => p.XmlReader).Select(r =>
			{
				using (r)
				{
					r.MoveToContent();
					return r.ReadOuterXml();
				}
			}));
			Assert.Contains("UnicodeString=", text);
			Assert.Contains("Chocolate", text, StringComparison.OrdinalIgnoreCase);
		}
		finally
		{
			File.Delete(target);
		}
	}

	[WpfUiFact]
	public void Saving_to_text_writes_the_text_of_the_document()
	{
		Assert.True(Open(Chocolate));
		string target = Path.Combine(Path.GetTempPath(), "serialized-" + Guid.NewGuid().ToString("N") + ".txt");
		try
		{
			Assert.True(App.Invoke(() => Viewer.SaveDocumentAsFile(target)));

			Assert.Contains("chocolate", File.ReadAllText(target), StringComparison.OrdinalIgnoreCase);
		}
		finally
		{
			File.Delete(target);
		}
	}
}
