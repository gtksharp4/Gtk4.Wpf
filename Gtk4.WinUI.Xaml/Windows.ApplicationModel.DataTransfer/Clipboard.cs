using System;
using System.Collections.Generic;
using System.Linq;
using Wpf = System.Windows;

namespace Windows.ApplicationModel.DataTransfer;

/// <summary>
/// The system clipboard, over the presentation layer's clipboard backend: text is pushed to the GTK clipboard,
/// and <see cref="GetContent"/> reads what this process stored. Content another application put on the
/// clipboard is not visible (GTK 4 offers only asynchronous reads) and <see cref="ContentChanged"/> reports only
/// this process's own changes.
/// </summary>
public static partial class Clipboard
{
	public static event EventHandler<object>? ContentChanged;

	public static void SetContent(DataPackage content)
	{
		if (content == null)
		{
			Clear();
			return;
		}
		var data = new Wpf.DataObject();
		foreach (var item in content.Snapshot())
			data.SetData(ToWpfFormat(item.Key), item.Value);
		Wpf.Clipboard.Backend.SetDataObject(data);
		ContentChanged?.Invoke(null, new object());
	}

	public static DataPackageView GetContent()
	{
		var items = new List<KeyValuePair<string, object>>();
		var data = Wpf.Clipboard.Backend.GetDataObject();
		if (data != null)
		{
			foreach (var format in data.GetFormats())
			{
				var name = FromWpfFormat(format);
				if (name == null || items.Any(i => string.Equals(i.Key, name, StringComparison.OrdinalIgnoreCase)))
					continue;
				if (data.GetData(format) is { } value)
					items.Add(new KeyValuePair<string, object>(name, value));
			}
		}
		else if (Wpf.Clipboard.Backend.GetText() is { } text)
		{
			items.Add(new KeyValuePair<string, object>(StandardDataFormats.Text, text));
		}
		return new DataPackageView(items, DataPackageOperation.Copy);
	}

	public static void Clear()
	{
		Wpf.Clipboard.Backend.Clear();
		ContentChanged?.Invoke(null, new object());
	}

	/// <summary>The content is already on the system clipboard when it is set.</summary>
	public static void Flush()
	{
	}

	static string ToWpfFormat(string format) =>
		format == StandardDataFormats.Text ? Wpf.DataFormats.UnicodeText
		: format == StandardDataFormats.Html ? Wpf.DataFormats.Html
		: format == StandardDataFormats.Rtf ? Wpf.DataFormats.Rtf
		: format;

	/// <summary>The WinRT name of a WPF format; null for the legacy text variants that duplicate "Text".</summary>
	static string? FromWpfFormat(string format) =>
		format == Wpf.DataFormats.UnicodeText ? StandardDataFormats.Text
		: format == Wpf.DataFormats.Html ? StandardDataFormats.Html
		: format == Wpf.DataFormats.Rtf ? StandardDataFormats.Rtf
		: format == Wpf.DataFormats.Text || format == Wpf.DataFormats.OemText ? null
		: format;
}
