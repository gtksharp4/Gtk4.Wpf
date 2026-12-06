using System;
using global::Windows.Foundation;

namespace Microsoft.UI.Content;

public sealed partial class ChildSiteLink
{
	ContentLayoutDirection? _directionOverride;
	ContentIslandEnvironment? _environmentOverride;
	ContentAutomationOptions _automationOption;

	/// <summary>True once <c>Hide</c> of the owning bridge was called: the site is not visible to its content.</summary>
	internal bool Hidden { get; private set; }

	/// <summary>True once <c>Disable</c> of the owning bridge was called.</summary>
	internal bool Disabled { get; private set; }

	/// <summary>The scale a bridge forces on its content (0: the parent's scale).</summary>
	internal float ScaleOverride { get; private set; }

	internal ContentLayoutDirection EffectiveDirection => _directionOverride ?? _parent.LayoutDirection;

	/// <summary>The environment the child island sees: the one a site set, else the parent's.</summary>
	internal ContentIslandEnvironment EnvironmentSource => _environmentOverride ?? _parent.Environment;

	internal void SetEnvironmentOverride(ContentIslandEnvironment? environment)
	{
		_environmentOverride = environment;
		_child?.Refresh();
	}

	internal void SetSiteState(bool? hidden = null, bool? disabled = null)
	{
		if (hidden != null)
			Hidden = hidden.Value;
		if (disabled != null)
			Disabled = disabled.Value;
		_child?.Refresh(false);
	}

	internal void SetScaleOverride(float scale)
	{
		ScaleOverride = scale;
		_child?.Refresh(false);
	}

	internal void SetDirectionOverride(ContentLayoutDirection? direction)
	{
		_directionOverride = direction;
		_child?.Refresh(false);
	}

	internal event Action? RequestedSizeChanged;

	internal void NotifyRequestedSize() => RequestedSizeChanged?.Invoke();


	public ContentAutomationOptions AutomationOption
	{
		get => _automationOption;
		set => _automationOption = value;
	}

	/// <summary>
	/// The automation provider the hosted island offers: the island's <c>AutomationProviderRequested</c> handlers
	/// supply it. Null when nothing is hosted or no handler answers; there is no UI Automation host to ask the
	/// providers of the layer's windows, so they are never read by a native client.
	/// </summary>
	public object AutomationProvider => _child?.RequestOwnAutomationProvider()!;

	public event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>?
		FragmentRootAutomationProviderRequested;

	public event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>?
		NextSiblingAutomationProviderRequested;

	public event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>?
		ParentAutomationProviderRequested;

	public event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>?
		PreviousSiblingAutomationProviderRequested;

	/// <summary>Asks the handlers of one kind of provider; the first to set <c>Handled</c> answers.</summary>
	internal object? RequestProvider(AutomationProviderKind kind)
	{
		var handlers = kind switch
		{
			AutomationProviderKind.FragmentRoot => FragmentRootAutomationProviderRequested,
			AutomationProviderKind.NextSibling => NextSiblingAutomationProviderRequested,
			AutomationProviderKind.Parent => ParentAutomationProviderRequested,
			_ => PreviousSiblingAutomationProviderRequested,
		};
		if (handlers == null)
			return null;
		var args = new ContentSiteAutomationProviderRequestedEventArgs();
		foreach (var handler in handlers.GetInvocationList())
		{
			((TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>)handler)(this, args);
			if (args.Handled)
				return args.AutomationProvider;
		}
		return null;
	}
}

enum AutomationProviderKind
{
	FragmentRoot,
	NextSibling,
	Parent,
	PreviousSibling,
}
