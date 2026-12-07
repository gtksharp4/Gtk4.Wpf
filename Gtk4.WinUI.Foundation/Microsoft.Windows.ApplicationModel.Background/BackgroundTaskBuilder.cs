using System;
using System.Collections.Generic;
using Gtk4.WinUI.Internal;
using global::Windows.ApplicationModel.Background;

namespace Microsoft.Windows.ApplicationModel.Background;

/// <summary>
/// Describes a background task to register. The layer has no background task host (that is a service of Windows with
/// a package identity), so <see cref="Register()"/> fails with a <see cref="global::System.Runtime.InteropServices.COMException"/>
/// ERROR_NOT_SUPPORTED, as the real call does for a process the system cannot host a task for. The setters keep what
/// they are given (the trigger, the entry point class and the conditions), validated as the real ones are.
/// </summary>
public sealed class BackgroundTaskBuilder
{
	readonly List<IBackgroundCondition> _conditions = new List<IBackgroundCondition>();

	public BackgroundTaskBuilder()
	{
	}

	public string Name { get; set; } = string.Empty;

	public BackgroundTaskRegistrationGroup TaskGroup { get; set; } = null!;

	internal IBackgroundTrigger? Trigger { get; private set; }

	internal Guid EntryPointClsid { get; private set; }

	internal IReadOnlyList<IBackgroundCondition> Conditions => _conditions;

	public void SetTrigger(IBackgroundTrigger trigger) =>
		Trigger = trigger ?? throw new ArgumentNullException(nameof(trigger));

	public void SetTaskEntryPointClsid(Guid clsId) => EntryPointClsid = clsId;

	public void AddCondition(IBackgroundCondition condition) =>
		_conditions.Add(condition ?? throw new ArgumentNullException(nameof(condition)));

	public BackgroundTaskRegistration Register() => Register(Name);

	public BackgroundTaskRegistration Register(string name)
	{
		if (name == null)
			throw new ArgumentNullException(nameof(name));
		throw PlatformErrors.NotSupported("Background tasks", "there is no background task host");
	}
}
