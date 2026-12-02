namespace WinUICensus.Tests;

public class ReportTests
{
	[Fact]
	public void Markdown_lists_ranked_rows_and_the_out_of_scope_namespaces()
	{
		var api = new ApiCensus();
		api.Types.Add("Microsoft.UI.Xaml.Window", "p1", "class", "Microsoft.UI.Xaml", "Microsoft.WinUI");
		api.Types.Add("Windows.Storage.StorageFile", "p1", "class", "Windows.Storage", "Microsoft.Windows.SDK.NET");
		var projects = new List<ProjectRecord>
		{
			new() { Name = "p1", CompilationLoaded = true, SourceFiles = 2, CompileErrors = 1,
				CompileErrorIds = { ["CS0246"] = 1 } },
		};
		var dir = FakeSdk.WriteWinUIDirectory();
		try
		{
			using var index = WinUITypeIndex.Create(new[] { dir });
			var result = Report.Build("2.7.0", projects, api, new XamlCensus(index));

			var markdown = Report.ToMarkdown(result);

			Assert.Contains("Windows App SDK 2.7.0", markdown);
			Assert.Contains("`Microsoft.UI.Xaml.Window`", markdown);
			Assert.Contains("CS0246 x1", markdown);
			Assert.Contains("| Windows.Storage | 1 | 1 |", markdown);
			Assert.Contains("\"SdkVersion\": \"2.7.0\"", Report.ToJson(result));
		}
		finally
		{
			Directory.Delete(dir, recursive: true);
		}
	}
}
