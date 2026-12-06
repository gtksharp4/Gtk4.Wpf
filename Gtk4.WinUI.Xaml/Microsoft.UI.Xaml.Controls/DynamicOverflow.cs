namespace Microsoft.UI.Xaml.Controls;

/// <summary>Which way the primary commands of a command bar are moving.</summary>
public enum CommandBarDynamicOverflowAction
{
	AddingToOverflow = 0,
	RemovingFromOverflow = 1,
}

/// <summary>Arguments of DynamicOverflowItemsChanging: raised before commands move to or from the overflow menu.</summary>
public sealed class DynamicOverflowItemsChangingEventArgs
{
	public DynamicOverflowItemsChangingEventArgs()
	{
	}

	internal DynamicOverflowItemsChangingEventArgs(CommandBarDynamicOverflowAction action)
	{
		Action = action;
	}

	public CommandBarDynamicOverflowAction Action { get; }
}
