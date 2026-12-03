namespace Microsoft.UI.Xaml.Controls;

public enum ComboBoxSelectionChangedTrigger
{
	Committed = 0,
	Always = 1,
}

/// <summary>The text an editable ComboBox submits (Enter, or leaving the box); set Handled to keep the text as is.</summary>
public sealed class ComboBoxTextSubmittedEventArgs
{
	internal ComboBoxTextSubmittedEventArgs(string text)
	{
		Text = text;
	}

	public bool Handled { get; set; }

	public string Text { get; }
}
