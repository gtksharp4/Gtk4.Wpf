using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Foundation;

namespace Windows.ApplicationModel.DataTransfer;

[Flags]
public enum DataPackageOperation : uint
{
	None = 0,
	Copy = 1,
	Move = 2,
	Link = 4,
}

public static class StandardDataFormats
{
	public static string Text => "Text";

	public static string Html => "HTML Format";

	public static string Rtf => "Rich Text Format";

	public static string Bitmap => "Bitmap";

	public static string StorageItems => "Shell IDList Array";

	public static string Uri => "UniformResourceLocatorW";

	public static string WebLink => "UniformResourceLocatorW";

	public static string ApplicationLink => "ApplicationLink";
}

public sealed class DataPackagePropertySet
{
	internal DataPackagePropertySet()
	{
	}

	public string Title { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	public string ApplicationName { get; set; } = string.Empty;
}

/// <summary>The data one app puts on the clipboard or offers to drag and drop.</summary>
public sealed partial class DataPackage
{
	readonly Dictionary<string, object> _data = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
	readonly List<string> _order = new List<string>();

	public DataPackagePropertySet Properties { get; } = new DataPackagePropertySet();

	public DataPackageOperation RequestedOperation { get; set; } = DataPackageOperation.Copy;

	public void SetText(string value) => Set(StandardDataFormats.Text, Require(value));

	public void SetHtmlFormat(string value) => Set(StandardDataFormats.Html, Require(value));

	public void SetRtf(string value) => Set(StandardDataFormats.Rtf, Require(value));

	public void SetUri(Uri value) => Set(StandardDataFormats.Uri, Require(value));

	public void SetWebLink(Uri value) => Set(StandardDataFormats.WebLink, Require(value));

	public void SetApplicationLink(Uri value) => Set(StandardDataFormats.ApplicationLink, Require(value));

	public void SetData(string formatId, object value)
	{
		if (string.IsNullOrEmpty(formatId)) throw new ArgumentException("The format id is empty.", nameof(formatId));
		Set(formatId, Require(value));
	}

	public DataPackageView GetView() =>
		new DataPackageView(Snapshot(), RequestedOperation) { Properties = new DataPackagePropertySetView(Properties) };

	/// <summary>The formats in the order they were set.</summary>
	internal IReadOnlyList<KeyValuePair<string, object>> Snapshot() =>
		_order.Select(f => new KeyValuePair<string, object>(f, _data[f])).ToList();

	void Set(string format, object value)
	{
		if (!_data.ContainsKey(format))
			_order.Add(format);
		_data[format] = value;
	}

	static T Require<T>(T value) where T : class => value ?? throw new ArgumentNullException(nameof(value));
}

/// <summary>A read-only view of a <see cref="DataPackage"/>.</summary>
public sealed partial class DataPackageView
{
	readonly IReadOnlyList<KeyValuePair<string, object>> _items;

	internal DataPackageView(IReadOnlyList<KeyValuePair<string, object>> items, DataPackageOperation operation)
	{
		_items = items;
		RequestedOperation = operation;
	}

	public IReadOnlyList<string> AvailableFormats => _items.Select(i => i.Key).ToList();

	public DataPackageOperation RequestedOperation { get; }

	public bool Contains(string formatId) =>
		_items.Any(i => string.Equals(i.Key, formatId, StringComparison.OrdinalIgnoreCase));

	public IAsyncOperation<object> GetDataAsync(string formatId) => Result<object>(formatId, v => v);

	public IAsyncOperation<string> GetTextAsync() => GetTextAsync(StandardDataFormats.Text);

	public IAsyncOperation<string> GetTextAsync(string formatId) => Result(formatId, v => (string)v);

	public IAsyncOperation<string> GetHtmlFormatAsync() => Result(StandardDataFormats.Html, v => (string)v);

	public IAsyncOperation<string> GetRtfAsync() => Result(StandardDataFormats.Rtf, v => (string)v);

	public IAsyncOperation<Uri> GetUriAsync() => Result(StandardDataFormats.Uri, v => (Uri)v);

	public IAsyncOperation<Uri> GetWebLinkAsync() => Result(StandardDataFormats.WebLink, v => (Uri)v);

	public IAsyncOperation<Uri> GetApplicationLinkAsync() => Result(StandardDataFormats.ApplicationLink, v => (Uri)v);

	IAsyncOperation<T> Result<T>(string formatId, Func<object, T> convert)
	{
		var item = _items.FirstOrDefault(i => string.Equals(i.Key, formatId, StringComparison.OrdinalIgnoreCase));
		if (item.Key == null)
			return Task.FromException<T>(new InvalidOperationException(
				$"The data package does not contain the format \"{formatId}\".")).AsAsyncOperation();
		try { return Task.FromResult(convert(item.Value)).AsAsyncOperation(); }
		catch (InvalidCastException e) { return Task.FromException<T>(e).AsAsyncOperation(); }
	}
}
