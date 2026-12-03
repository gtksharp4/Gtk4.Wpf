namespace Microsoft.UI.Xaml.Controls;

/// <summary>A theme change reaches the default style and the template of a control through theme references.</summary>
public partial class Control
{
	/// <summary>The name of the state in the common group for the tracked <paramref name="common"/> state (a toggle adds its check state).</summary>
	internal virtual string CommonStateName(string common) => common;

	/// <summary>Moves the state groups a derived control adds to the common and focus ones (a radio button's check states).</summary>
	internal virtual void UpdateExtraStates(bool useTransitions)
	{
	}

	/// <summary>Resolves the theme references of the applied style and of the active visual states again.</summary>
	void ReapplyGenericTheme()
	{
		ReapplyThemedStyleValues();
		if (_templateRoot == null || VisualStateManager.GroupsOf(_templateRoot) is not { } groups)
			return;
		foreach (var group in groups)
			if (group.CurrentState is { } state && group.RunningTransition == null)
				state.Activate(_templateRoot, startStoryboard: false);
	}
}
