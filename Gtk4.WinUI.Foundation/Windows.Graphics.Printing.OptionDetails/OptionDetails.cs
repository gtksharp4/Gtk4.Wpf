using System;
using System.Collections.Generic;
using System.Linq;

namespace Windows.Graphics.Printing.OptionDetails;

public interface IPrintOptionDetails
{
	string ErrorText { get; set; }

	string OptionId { get; }

	PrintOptionType OptionType { get; }

	PrintOptionStates State { get; set; }

	object Value { get; }

	bool TrySetValue(object value);
}

public interface IPrintCustomOptionDetails : IPrintOptionDetails
{
	string DisplayName { get; set; }
}

public interface IPrintItemListOptionDetails : IPrintOptionDetails
{
	IReadOnlyList<object> Items { get; }
}

public interface IPrintTextOptionDetails : IPrintOptionDetails
{
	uint MaxCharacters { get; }
}

/// <summary>What every option of a print dialog has in common; accepting a value reports it to the details.</summary>
sealed class OptionCore
{
	readonly PrintTaskOptionDetails _owner;
	string _errorText = string.Empty;

	public OptionCore(PrintTaskOptionDetails owner, string optionId, PrintOptionType type)
	{
		_owner = owner;
		OptionId = optionId;
		OptionType = type;
	}

	public string OptionId { get; }

	public PrintOptionType OptionType { get; }

	public PrintOptionStates State { get; set; } = PrintOptionStates.Enabled;

	public string Description { get; set; } = string.Empty;

	public string WarningText { get; set; } = string.Empty;

	public string ErrorText
	{
		get => _errorText;
		set => _errorText = value ?? throw new ArgumentNullException(nameof(value));
	}

	public void Changed() => _owner.RaiseOptionChanged(OptionId);
}

public sealed class PrintCustomItemDetails
{
	internal PrintCustomItemDetails(string itemId, string displayName)
	{
		ItemId = itemId;
		ItemDisplayName = displayName;
	}

	public string ItemId { get; }

	public string ItemDisplayName { get; set; }

	internal string Description { get; set; } = string.Empty;
}

/// <summary>A choice among items the app names; the value is the id of the chosen one (the first until another is set).</summary>
public sealed class PrintCustomItemListOptionDetails : IPrintCustomOptionDetails, IPrintItemListOptionDetails
{
	readonly OptionCore _core;

	public string OptionId => _core.OptionId;

	public PrintOptionType OptionType => _core.OptionType;

	public PrintOptionStates State
	{
		get => _core.State;
		set => _core.State = value;
	}

	public string Description
	{
		get => _core.Description;
		set => _core.Description = value;
	}

	public string WarningText
	{
		get => _core.WarningText;
		set => _core.WarningText = value;
	}

	public string ErrorText
	{
		get => _core.ErrorText;
		set => _core.ErrorText = value;
	}
	readonly List<PrintCustomItemDetails> _items = new List<PrintCustomItemDetails>();
	string? _value;

	internal PrintCustomItemListOptionDetails(PrintTaskOptionDetails owner, string optionId, string displayName)
	{
		_core = new OptionCore(owner, optionId, PrintOptionType.ItemList);
		DisplayName = displayName;
	}

	public string DisplayName { get; set; }

	public IReadOnlyList<object> Items => _items.Cast<object>().ToList();

	public object Value => _value ?? (_items.Count > 0 ? _items[0].ItemId : string.Empty);

	public void AddItem(string itemId, string displayName)
	{
		if (string.IsNullOrEmpty(itemId))
			throw new ArgumentException("The item id is empty.", nameof(itemId));
		if (_items.Any(i => i.ItemId == itemId))
			throw new ArgumentException("An item with this id exists.", nameof(itemId));
		_items.Add(new PrintCustomItemDetails(itemId, displayName));
	}

	/// <summary>Accepts the id of an item; anything else is refused and <c>ErrorText</c> says why.</summary>
	public bool TrySetValue(object value)
	{
		if (!(value is string id) || _items.All(i => i.ItemId != id))
		{
			_core.ErrorText = "The value is not the id of an item.";
			return false;
		}
		_core.ErrorText = string.Empty;
		_value = id;
		_core.Changed();
		return true;
	}
}

/// <summary>An on/off choice; the value is a bool, false at first.</summary>
public sealed class PrintCustomToggleOptionDetails : IPrintCustomOptionDetails
{
	readonly OptionCore _core;

	public string OptionId => _core.OptionId;

	public PrintOptionType OptionType => _core.OptionType;

	public PrintOptionStates State
	{
		get => _core.State;
		set => _core.State = value;
	}

	public string Description
	{
		get => _core.Description;
		set => _core.Description = value;
	}

	public string WarningText
	{
		get => _core.WarningText;
		set => _core.WarningText = value;
	}

	public string ErrorText
	{
		get => _core.ErrorText;
		set => _core.ErrorText = value;
	}
	bool _value;

	internal PrintCustomToggleOptionDetails(PrintTaskOptionDetails owner, string optionId, string displayName)
	{
		_core = new OptionCore(owner, optionId, PrintOptionType.Toggle);
		DisplayName = displayName;
	}

	public string DisplayName { get; set; }

	public object Value => _value;

	public bool TrySetValue(object value)
	{
		if (!(value is bool flag))
		{
			_core.ErrorText = "The value is not a bool.";
			return false;
		}
		_core.ErrorText = string.Empty;
		_value = flag;
		_core.Changed();
		return true;
	}
}

/// <summary>A line of text; the value is a string, empty at first, of at most <see cref="MaxCharacters"/> characters.</summary>
public sealed class PrintCustomTextOptionDetails : IPrintCustomOptionDetails
{
	readonly OptionCore _core;

	public string OptionId => _core.OptionId;

	public PrintOptionType OptionType => _core.OptionType;

	public PrintOptionStates State
	{
		get => _core.State;
		set => _core.State = value;
	}

	public string Description
	{
		get => _core.Description;
		set => _core.Description = value;
	}

	public string WarningText
	{
		get => _core.WarningText;
		set => _core.WarningText = value;
	}

	public string ErrorText
	{
		get => _core.ErrorText;
		set => _core.ErrorText = value;
	}
	string _value = string.Empty;

	internal PrintCustomTextOptionDetails(PrintTaskOptionDetails owner, string optionId, string displayName)
	{
		_core = new OptionCore(owner, optionId, PrintOptionType.Text);
		DisplayName = displayName;
	}

	public string DisplayName { get; set; }

	public uint MaxCharacters { get; set; } = 255;

	public object Value => _value;

	public bool TrySetValue(object value)
	{
		if (!(value is string text) || text.Length > MaxCharacters)
		{
			_core.ErrorText = "The value is not a string of at most " + MaxCharacters + " characters.";
			return false;
		}
		_core.ErrorText = string.Empty;
		_value = text;
		_core.Changed();
		return true;
	}
}

/// <summary>
/// The page range of the job as text such as <c>1-3, 5</c>; setting it fills <c>PrintTaskOptions.CustomPageRanges</c>.
/// </summary>
public sealed class PrintPageRangeOptionDetails : IPrintOptionDetails
{
	readonly OptionCore _core;

	public string OptionId => _core.OptionId;

	public PrintOptionType OptionType => _core.OptionType;

	public PrintOptionStates State
	{
		get => _core.State;
		set => _core.State = value;
	}

	public string Description
	{
		get => _core.Description;
		set => _core.Description = value;
	}

	public string WarningText
	{
		get => _core.WarningText;
		set => _core.WarningText = value;
	}

	public string ErrorText
	{
		get => _core.ErrorText;
		set => _core.ErrorText = value;
	}
	readonly PrintTaskOptions _options;
	string _value = string.Empty;

	internal PrintPageRangeOptionDetails(PrintTaskOptionDetails owner, PrintTaskOptions options)
	{
		_core = new OptionCore(owner, StandardPrintTaskOptions.CustomPageRanges, PrintOptionType.Text);
		_options = options;
	}

	public object Value => _value;

	public bool TrySetValue(object value)
	{
		if (!(value is string text) || !TryParse(text, out var ranges))
		{
			_core.ErrorText = "The pages are not a list of numbers and ranges such as 1-3, 5.";
			return false;
		}
		_core.ErrorText = string.Empty;
		_value = text;
		_options.CustomPageRanges.Clear();
		foreach (var range in ranges)
			_options.CustomPageRanges.Add(range);
		_core.Changed();
		return true;
	}

	/// <summary>Reads <c>1-3, 5</c> into ranges; an empty text is no ranges.</summary>
	internal static bool TryParse(string text, out List<PrintPageRange> ranges)
	{
		ranges = new List<PrintPageRange>();
		foreach (var part in text.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
		{
			var ends = part.Trim().Split('-');
			if (ends.Length > 2 || !int.TryParse(ends[0].Trim(), out int first))
				return false;
			int last = first;
			if (ends.Length == 2 && !int.TryParse(ends[1].Trim(), out last))
				return false;
			if (first < 1 || last < first)
				return false;
			ranges.Add(new PrintPageRange(first, last));
		}
		return true;
	}
}
