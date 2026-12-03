using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace ReferenceApp;

/// <summary>
/// Shows one reference page: <c>ReferenceApp.exe --page button --theme Dark [--rtb page.png]</c>. With --rtb the app also
/// renders the page root itself to a PNG (RenderTargetBitmap), which works while the Windows session is locked and the
/// window cannot be captured from the screen.
/// </summary>
public sealed class MainWindow : Window
{
	public MainWindow()
	{
		var args = Environment.GetCommandLineArgs();
		string? Arg(string name)
		{
			var i = Array.IndexOf(args, name);
			return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
		}

		var name = Arg("--page") ?? "button";
		var theme = Enum.Parse<ElementTheme>(Arg("--theme") ?? "Light");
		Title = "ReferenceApp " + name + " " + theme;
		var root = ReferencePage.Build(name, theme).Root;
		Content = root;
		var rtb = Arg("--rtb");
		if (rtb != null)
		{
			root.Loaded += async (s, e) =>
			{
				await Task.Delay(1500);
				await Save(root, rtb);
			};
		}
	}

	static async Task Save(FrameworkElement root, string path)
	{
		var bitmap = new RenderTargetBitmap();
		await bitmap.RenderAsync(root);
		var pixels = await bitmap.GetPixelsAsync();
		var bytes = new byte[pixels.Length];
		using (var reader = DataReader.FromBuffer(pixels))
		{
			reader.ReadBytes(bytes);
		}

		using var stream = new InMemoryRandomAccessStream();
		var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
		encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, (uint)bitmap.PixelWidth,
			(uint)bitmap.PixelHeight, 96, 96, bytes);
		await encoder.FlushAsync();
		stream.Seek(0);
		var png = new byte[stream.Size];
		using (var reader = new DataReader(stream))
		{
			await reader.LoadAsync((uint)stream.Size);
			reader.ReadBytes(png);
		}

		File.WriteAllBytes(path, png);
	}
}
