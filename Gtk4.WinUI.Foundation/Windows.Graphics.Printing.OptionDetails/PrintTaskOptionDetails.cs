using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Windows.Foundation;

namespace Windows.Graphics.Printing.OptionDetails;

public sealed class PrintTaskOptionChangedEventArgs
{
	internal PrintTaskOptionChangedEventArgs(string optionId)
	{
		OptionId = optionId;
	}

	/// <summary>The id of the option whose value changed (a string).</summary>
	public object OptionId { get; }
}

/// <summary>
/// The options of a print dialog beyond the standard ones. The layer keeps custom options and raises
/// <see cref="OptionChanged"/> when a value is set from code; the GTK print dialog has no place for them and never shows
/// them. <see cref="Options"/> holds the custom options and the page range (<c>StandardPrintTaskOptions.CustomPageRanges</c>);
/// the standard ones are read and set on <see cref="PrintTaskOptions"/>.
/// </summary>
public sealed class PrintTaskOptionDetails : IPrintTaskOptionsCore, IPrintTaskOptionsCoreUIConfiguration
{
	static readonly ConditionalWeakTable<PrintTaskOptions, PrintTaskOptionDetails> _byOptions =
		new ConditionalWeakTable<PrintTaskOptions, PrintTaskOptionDetails>();

	readonly PrintTaskOptions _options;
	readonly Dictionary<string, IPrintOptionDetails> _map = new Dictionary<string, IPrintOptionDetails>();

	PrintTaskOptionDetails(PrintTaskOptions options)
	{
		_options = options;
		_map[StandardPrintTaskOptions.CustomPageRanges] = new PrintPageRangeOptionDetails(this, options);
	}

	public IList<string> DisplayedOptions => _options.DisplayedOptions;

	public IReadOnlyDictionary<string, IPrintOptionDetails> Options => _map;

	public event TypedEventHandler<PrintTaskOptionDetails, object>? BeginValidation;

	public event TypedEventHandler<PrintTaskOptionDetails, PrintTaskOptionChangedEventArgs>? OptionChanged;

	public static PrintTaskOptionDetails GetFromPrintTaskOptions(PrintTaskOptions printTaskOptions)
	{
		if (printTaskOptions == null)
			throw new ArgumentNullException(nameof(printTaskOptions));
		return _byOptions.GetValue(printTaskOptions, o => new PrintTaskOptionDetails(o));
	}

	public PrintCustomItemListOptionDetails CreateItemListOption(string optionId, string displayName) =>
		Add(new PrintCustomItemListOptionDetails(this, Id(optionId), displayName));

	public PrintCustomToggleOptionDetails CreateToggleOption(string optionId, string displayName) =>
		Add(new PrintCustomToggleOptionDetails(this, Id(optionId), displayName));

	public PrintCustomTextOptionDetails CreateTextOption(string optionId, string displayName) =>
		Add(new PrintCustomTextOptionDetails(this, Id(optionId), displayName));

	public PrintPageDescription GetPageDescription(uint jobPageNumber) => _options.GetPageDescription(jobPageNumber);

	internal void RaiseOptionChanged(string optionId) =>
		OptionChanged?.Invoke(this, new PrintTaskOptionChangedEventArgs(optionId));

	/// <summary>Lets the app validate the options before the job runs.</summary>
	internal void RaiseBeginValidation() => BeginValidation?.Invoke(this, new object());

	static string Id(string optionId)
	{
		if (string.IsNullOrEmpty(optionId))
			throw new ArgumentException("The option id is empty.", nameof(optionId));
		return optionId;
	}

	T Add<T>(T option) where T : IPrintOptionDetails
	{
		_map[option.OptionId] = option;
		return option;
	}
}
