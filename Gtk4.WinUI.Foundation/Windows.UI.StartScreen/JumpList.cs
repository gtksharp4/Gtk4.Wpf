using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;

namespace Windows.UI.StartScreen;

public enum JumpListItemKind
{
	Arguments = 0,
	Separator = 1,
}

public enum JumpListSystemGroupKind
{
	None = 0,
	Frequent = 1,
	Recent = 2,
}

/// <summary>
/// One entry of a <see cref="JumpList"/>: a task that starts the app with arguments, or a separator.
/// </summary>
public sealed class JumpListItem
{
	string _displayName = string.Empty;
	string _description = string.Empty;
	string _groupName = string.Empty;

	JumpListItem(JumpListItemKind kind, string arguments)
	{
		Kind = kind;
		Arguments = arguments;
	}

	public string Arguments { get; }

	public JumpListItemKind Kind { get; }

	public string DisplayName
	{
		get => _displayName;
		set => _displayName = value ?? throw new ArgumentNullException(nameof(value));
	}

	public string Description
	{
		get => _description;
		set => _description = value ?? throw new ArgumentNullException(nameof(value));
	}

	public string GroupName
	{
		get => _groupName;
		set => _groupName = value ?? throw new ArgumentNullException(nameof(value));
	}

	public Uri? Logo { get; set; }

	/// <summary>Always false: the layer has no shell list the user could remove an item from.</summary>
	public bool RemovedByUser => false;

	public static JumpListItem CreateWithArguments(string arguments, string displayName)
	{
		if (arguments == null)
			throw new ArgumentNullException(nameof(arguments));
		return new JumpListItem(JumpListItemKind.Arguments, arguments) { DisplayName = displayName };
	}

	public static JumpListItem CreateSeparator() => new JumpListItem(JumpListItemKind.Separator, string.Empty);

	internal JumpListItem Copy() => new JumpListItem(Kind, Arguments)
	{
		DisplayName = DisplayName,
		Description = Description,
		GroupName = GroupName,
		Logo = Logo,
	};
}

/// <summary>
/// The tasks of the app's taskbar jump list. No desktop shows this list on GTK, so <see cref="IsSupported"/> is false.
/// <see cref="SaveAsync"/> and <see cref="LoadCurrentAsync"/> keep the saved list in memory for the life of the process:
/// code written against the API runs, but nothing reaches a shell.
/// </summary>
public sealed class JumpList
{
	static readonly object _gate = new object();
	static JumpListItem[] _saved = new JumpListItem[0];
	static JumpListSystemGroupKind _savedKind;

	JumpList(IEnumerable<JumpListItem> items, JumpListSystemGroupKind kind)
	{
		foreach (var item in items)
			Items.Add(item.Copy());
		SystemGroupKind = kind;
	}

	public IList<JumpListItem> Items { get; } = new List<JumpListItem>();

	public JumpListSystemGroupKind SystemGroupKind { get; set; }

	public static bool IsSupported() => false;

	public static IAsyncOperation<JumpList> LoadCurrentAsync()
	{
		JumpListItem[] saved;
		JumpListSystemGroupKind kind;
		lock (_gate)
		{
			saved = _saved;
			kind = _savedKind;
		}
		return Async.Run(() => new JumpList(saved, kind));
	}

	public IAsyncAction SaveAsync()
	{
		var copy = Items.Select(i => i.Copy()).ToArray();
		var kind = SystemGroupKind;
		return Async.Run(() =>
		{
			lock (_gate)
			{
				_saved = copy;
				_savedKind = kind;
			}
		});
	}

	/// <summary>Forgets the saved list.</summary>
	internal static void Reset()
	{
		lock (_gate)
		{
			_saved = new JumpListItem[0];
			_savedKind = JumpListSystemGroupKind.None;
		}
	}
}
