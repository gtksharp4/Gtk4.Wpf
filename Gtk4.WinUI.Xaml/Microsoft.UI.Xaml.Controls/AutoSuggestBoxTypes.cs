namespace Microsoft.UI.Xaml.Controls;

public enum AutoSuggestionBoxTextChangeReason
{
	UserInput = 0,
	ProgrammaticChange = 1,
	SuggestionChosen = 2,
}

public sealed class AutoSuggestBoxTextChangedEventArgs : DependencyObject
{
	public AutoSuggestBoxTextChangedEventArgs()
	{
	}

	public static DependencyProperty ReasonProperty { get; } = DependencyProperty.Register(
		nameof(Reason), typeof(AutoSuggestionBoxTextChangeReason), typeof(AutoSuggestBoxTextChangedEventArgs),
		new PropertyMetadata(AutoSuggestionBoxTextChangeReason.UserInput));

	public AutoSuggestionBoxTextChangeReason Reason
	{
		get => (AutoSuggestionBoxTextChangeReason)GetValue(ReasonProperty);
		set => SetValue(ReasonProperty, value);
	}

	internal AutoSuggestBox? Owner { get; set; }

	internal int Version { get; set; }

	/// <summary>True while the text of the box is still the one this event reports.</summary>
	public bool CheckCurrent() => Owner != null && Owner.TextVersion == Version;
}

public sealed class AutoSuggestBoxSuggestionChosenEventArgs : DependencyObject
{
	public AutoSuggestBoxSuggestionChosenEventArgs()
	{
	}

	public object SelectedItem { get; internal set; } = null!;
}

public sealed class AutoSuggestBoxQuerySubmittedEventArgs : DependencyObject
{
	public AutoSuggestBoxQuerySubmittedEventArgs()
	{
	}

	public object ChosenSuggestion { get; internal set; } = null!;

	public string QueryText { get; internal set; } = string.Empty;
}
