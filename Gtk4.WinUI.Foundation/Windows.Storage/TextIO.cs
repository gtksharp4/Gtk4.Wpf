using System;
using SysUnicodeEncoding = System.Text.UnicodeEncoding;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnicodeEncoding = Windows.Storage.Streams.UnicodeEncoding;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace Windows.Storage;

/// <summary>Reads and writes text and bytes by path; <see cref="FileIO"/> and <see cref="PathIO"/> delegate here.</summary>
static class TextIO
{
	public static IAsyncOperation<string> ReadText(string path, UnicodeEncoding encoding) =>
		Async.Run(() => File.ReadAllText(path, Encoding(encoding)));

	public static IAsyncAction WriteText(string path, string contents, UnicodeEncoding encoding)
	{
		if (contents == null) throw new ArgumentNullException(nameof(contents));
		return Async.Run(() => File.WriteAllText(path, contents, Encoding(encoding)));
	}

	public static IAsyncAction AppendText(string path, string contents, UnicodeEncoding encoding)
	{
		if (contents == null) throw new ArgumentNullException(nameof(contents));
		return Async.Run(() => File.AppendAllText(path, contents, Encoding(encoding)));
	}

	public static IAsyncOperation<IList<string>> ReadLines(string path, UnicodeEncoding encoding) =>
		Async.Run(() =>
		{
			var lines = new List<string>();
			using (var reader = new StringReader(File.ReadAllText(path, Encoding(encoding))))
				for (var line = reader.ReadLine(); line != null; line = reader.ReadLine())
					lines.Add(line);
			return (IList<string>)lines;
		});

	public static IAsyncAction WriteLines(string path, IEnumerable<string> lines, UnicodeEncoding encoding)
	{
		var text = Join(lines);
		return Async.Run(() => File.WriteAllText(path, text, Encoding(encoding)));
	}

	public static IAsyncAction AppendLines(string path, IEnumerable<string> lines, UnicodeEncoding encoding)
	{
		var text = Join(lines);
		return Async.Run(() => File.AppendAllText(path, text, Encoding(encoding)));
	}

	public static IAsyncAction WriteBytes(string path, byte[] buffer)
	{
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		return Async.Run(() => File.WriteAllBytes(path, buffer));
	}

	public static string PathOf(IStorageFile file)
	{
		if (file == null) throw new ArgumentNullException(nameof(file));
		return file.Path;
	}

	static string Join(IEnumerable<string> lines)
	{
		if (lines == null) throw new ArgumentNullException(nameof(lines));
		return string.Concat(lines.Select(l => l + "\r\n"));
	}

	static Encoding Encoding(UnicodeEncoding encoding) => encoding switch
	{
		UnicodeEncoding.Utf8 => new UTF8Encoding(false),
		UnicodeEncoding.Utf16LE => new SysUnicodeEncoding(false, true),
		UnicodeEncoding.Utf16BE => new SysUnicodeEncoding(true, true),
		_ => throw new ArgumentOutOfRangeException(nameof(encoding)),
	};
}

/// <summary>Text and byte access to <see cref="IStorageFile"/> files.</summary>
public static partial class FileIO
{
	public static IAsyncOperation<string> ReadTextAsync(IStorageFile file) =>
		TextIO.ReadText(TextIO.PathOf(file), UnicodeEncoding.Utf8);

	public static IAsyncOperation<string> ReadTextAsync(IStorageFile file, UnicodeEncoding encoding) =>
		TextIO.ReadText(TextIO.PathOf(file), encoding);

	public static IAsyncAction WriteTextAsync(IStorageFile file, string contents) =>
		TextIO.WriteText(TextIO.PathOf(file), contents, UnicodeEncoding.Utf8);

	public static IAsyncAction WriteTextAsync(IStorageFile file, string contents, UnicodeEncoding encoding) =>
		TextIO.WriteText(TextIO.PathOf(file), contents, encoding);

	public static IAsyncAction AppendTextAsync(IStorageFile file, string contents) =>
		TextIO.AppendText(TextIO.PathOf(file), contents, UnicodeEncoding.Utf8);

	public static IAsyncAction AppendTextAsync(IStorageFile file, string contents, UnicodeEncoding encoding) =>
		TextIO.AppendText(TextIO.PathOf(file), contents, encoding);

	public static IAsyncOperation<IList<string>> ReadLinesAsync(IStorageFile file) =>
		TextIO.ReadLines(TextIO.PathOf(file), UnicodeEncoding.Utf8);

	public static IAsyncOperation<IList<string>> ReadLinesAsync(IStorageFile file, UnicodeEncoding encoding) =>
		TextIO.ReadLines(TextIO.PathOf(file), encoding);

	public static IAsyncAction WriteLinesAsync(IStorageFile file, IEnumerable<string> lines) =>
		TextIO.WriteLines(TextIO.PathOf(file), lines, UnicodeEncoding.Utf8);

	public static IAsyncAction WriteLinesAsync(IStorageFile file, IEnumerable<string> lines, UnicodeEncoding encoding) =>
		TextIO.WriteLines(TextIO.PathOf(file), lines, encoding);

	public static IAsyncAction AppendLinesAsync(IStorageFile file, IEnumerable<string> lines) =>
		TextIO.AppendLines(TextIO.PathOf(file), lines, UnicodeEncoding.Utf8);

	public static IAsyncAction AppendLinesAsync(IStorageFile file, IEnumerable<string> lines, UnicodeEncoding encoding) =>
		TextIO.AppendLines(TextIO.PathOf(file), lines, encoding);

	public static IAsyncAction WriteBytesAsync(IStorageFile file, byte[] buffer) =>
		TextIO.WriteBytes(TextIO.PathOf(file), buffer);
}

/// <summary>Text and byte access to files by absolute path or <c>ms-appx</c> / <c>ms-appdata</c> URI.</summary>
public static class PathIO
{
	public static IAsyncOperation<string> ReadTextAsync(string absolutePath) =>
		TextIO.ReadText(StoragePaths.Resolve(absolutePath), UnicodeEncoding.Utf8);

	public static IAsyncOperation<string> ReadTextAsync(string absolutePath, UnicodeEncoding encoding) =>
		TextIO.ReadText(StoragePaths.Resolve(absolutePath), encoding);

	public static IAsyncAction WriteTextAsync(string absolutePath, string contents) =>
		TextIO.WriteText(StoragePaths.Resolve(absolutePath), contents, UnicodeEncoding.Utf8);

	public static IAsyncAction WriteTextAsync(string absolutePath, string contents, UnicodeEncoding encoding) =>
		TextIO.WriteText(StoragePaths.Resolve(absolutePath), contents, encoding);

	public static IAsyncAction AppendTextAsync(string absolutePath, string contents) =>
		TextIO.AppendText(StoragePaths.Resolve(absolutePath), contents, UnicodeEncoding.Utf8);

	public static IAsyncAction AppendTextAsync(string absolutePath, string contents, UnicodeEncoding encoding) =>
		TextIO.AppendText(StoragePaths.Resolve(absolutePath), contents, encoding);

	public static IAsyncOperation<IList<string>> ReadLinesAsync(string absolutePath) =>
		TextIO.ReadLines(StoragePaths.Resolve(absolutePath), UnicodeEncoding.Utf8);

	public static IAsyncOperation<IList<string>> ReadLinesAsync(string absolutePath, UnicodeEncoding encoding) =>
		TextIO.ReadLines(StoragePaths.Resolve(absolutePath), encoding);

	public static IAsyncAction WriteLinesAsync(string absolutePath, IEnumerable<string> lines) =>
		TextIO.WriteLines(StoragePaths.Resolve(absolutePath), lines, UnicodeEncoding.Utf8);

	public static IAsyncAction WriteLinesAsync(string absolutePath, IEnumerable<string> lines, UnicodeEncoding encoding) =>
		TextIO.WriteLines(StoragePaths.Resolve(absolutePath), lines, encoding);

	public static IAsyncAction AppendLinesAsync(string absolutePath, IEnumerable<string> lines) =>
		TextIO.AppendLines(StoragePaths.Resolve(absolutePath), lines, UnicodeEncoding.Utf8);

	public static IAsyncAction AppendLinesAsync(string absolutePath, IEnumerable<string> lines, UnicodeEncoding encoding) =>
		TextIO.AppendLines(StoragePaths.Resolve(absolutePath), lines, encoding);

	public static IAsyncAction WriteBytesAsync(string absolutePath, byte[] buffer) =>
		TextIO.WriteBytes(StoragePaths.Resolve(absolutePath), buffer);
}
