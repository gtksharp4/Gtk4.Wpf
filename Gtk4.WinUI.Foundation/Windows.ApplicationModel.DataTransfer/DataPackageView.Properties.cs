using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Windows.ApplicationModel.DataTransfer;

/// <summary>A read-only view of the properties of a data package (title, description, application name).</summary>
public sealed class DataPackagePropertySetView : IReadOnlyDictionary<string, object>
{
	readonly Dictionary<string, object> _values;

	internal DataPackagePropertySetView(DataPackagePropertySet source)
	{
		_values = new Dictionary<string, object>();
		if (source != null)
		{
			_values["Title"] = source.Title;
			_values["Description"] = source.Description;
			_values["ApplicationName"] = source.ApplicationName;
		}
	}

	public string Title => Text("Title");

	public string Description => Text("Description");

	public string ApplicationName => Text("ApplicationName");

	/// <summary>The file types of the package; the layer does not track them.</summary>
	public IReadOnlyList<string> FileTypes { get; } = new List<string>();

	public IEnumerable<string> Keys => _values.Keys;

	public IEnumerable<object> Values => _values.Values;

	public int Count => _values.Count;

	public object this[string key] => _values[key];

	public bool ContainsKey(string key) => _values.ContainsKey(key);

	public bool TryGetValue(string key, out object value) => _values.TryGetValue(key, out value!);

	public IEnumerator<KeyValuePair<string, object>> GetEnumerator() => _values.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	string Text(string key) => _values.TryGetValue(key, out var v) && v is string s ? s : string.Empty;
}

public sealed partial class DataPackageView
{
	/// <summary>The properties the package had when the view was taken; empty for the clipboard's content.</summary>
	public DataPackagePropertySetView Properties { get; internal set; } = new DataPackagePropertySetView(null!);
}

/// <summary>
/// What to do with clipboard content besides placing it. History and roaming are not available in this layer, so the
/// options are kept and have no effect.
/// </summary>
public sealed class ClipboardContentOptions
{
	public IList<string> HistoryFormats { get; } = new List<string>();

	public bool IsAllowedInHistory { get; set; }

	public bool IsRoamable { get; set; }

	public IList<string> RoamingFormats { get; } = new List<string>();
}
