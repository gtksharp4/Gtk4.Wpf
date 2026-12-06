using WpfAutomation = System.Windows.Automation;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>
/// The UI Automation property identifiers WinUI exposes. The engine already registers the ones of the patterns it
/// implements; the others are registered here with their UI Automation ids, so one id is one identifier in the
/// whole process.
/// </summary>
static class UiaProperty
{
	internal static AutomationProperty Of(int id, string owner, string name) => new AutomationProperty(
		WpfAutomation.AutomationProperty.LookupById(id) ?? WpfAutomation.Ids.Property(id, owner, name));

	internal static AutomationProperty Of(WpfAutomation.AutomationProperty engine) => new AutomationProperty(engine);
}
