using Xunit;

namespace Gtk4.Wpf.ProjectConverter.Tests;

/// <summary>The UWP profile of the unsupported-API scan (GTK4UWP001).</summary>
public class UnsupportedWinRtScannerUwpTests
{
	static List<UnsupportedWinRtScanner.Finding> Scan(string source) =>
		UnsupportedWinRtScanner.ScanSource("Test.cs", source, UnsupportedWinRtScanner.UwpProfile).ToList();

	[Fact]
	public void The_xaml_namespaces_of_the_layer_are_not_reported()
	{
		Assert.Empty(Scan("using Windows.UI.Xaml;\nusing Windows.UI.Xaml.Controls;\nusing Windows.UI.Core;\n"
			+ "using Windows.ApplicationModel.Activation;\nusing Windows.Storage;\n"));
	}

	[Fact]
	public void An_unsupported_namespace_is_reported_with_the_uwp_code()
	{
		var finding = Assert.Single(Scan("using Windows.Devices.Sensors;\n"));
		Assert.Equal("Windows.Devices", finding.Rule);
		Assert.Equal("GTK4UWP001", UnsupportedWinRtScanner.UwpProfile.Code);
	}

	[Fact]
	public void A_uwp_only_rule_reports_maps_and_not_winui2()
	{
		Assert.Single(Scan("using Windows.UI.Xaml.Controls.Maps;\n"));
		Assert.Empty(Scan("using Microsoft.UI.Xaml.Controls;\n"));
	}

	[Fact]
	public void The_run_output_names_the_uwp_product_and_doc()
	{
		string dir = Path.Combine(Path.GetTempPath(), "gtk4-uwp-unsupported-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dir);
		try
		{
			File.WriteAllText(Path.Combine(dir, "A.cs"), "using Windows.Devices.Sensors;\n");
			File.WriteAllText(Path.Combine(dir, "A.csproj"), "<Project />");
			var output = new StringWriter();
			int rc = UnsupportedWinRtScanner.Run(Path.Combine(dir, "A.csproj"), "error", output, UnsupportedWinRtScanner.UwpProfile);
			Assert.Equal(1, rc);
			Assert.Contains("error GTK4UWP001", output.ToString());
			Assert.Contains("not supported by Gtk4.Uwp", output.ToString());
			Assert.Contains("docs/uwp/unsupported-apis.md", output.ToString());
		}
		finally
		{
			try { Directory.Delete(dir, true); } catch (IOException) { }
		}
	}
}
