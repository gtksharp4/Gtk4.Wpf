using System;
using System.Reflection;

namespace Microsoft.UI.Xaml.Data;

/// <summary>Builds the <see cref="BindingFailedEventArgs"/> text for a binding path that does not resolve.</summary>
static class BindingFailures
{
	/// <summary>
	/// Reports that <paramref name="segment"/> could not be read from <paramref name="owner"/>. A null link in the
	/// middle of a path is not a failure (the binding just has no value yet), so the caller only reports a link that
	/// exists and has no such member or whose read threw.
	/// </summary>
	public static void Report(DependencyObject target, DependencyProperty property, Binding binding,
		BindingPath.Segment segment, object owner)
	{
		var settings = DebugSettings.Instance;
		if (!settings.HasBindingFailedHandlers)
			return;
		string member = segment.IsIndexer ? "[" + segment.Index + "]" : segment.Name!;
		string kind = segment.IsIndexer ? "indexer" : "property";
		string ownerType = owner.GetType().FullName ?? owner.GetType().Name;
		string name = target is FrameworkElement { Name.Length: > 0 } fe ? fe.Name : "";
		settings.RaiseBindingFailed(
			$"BindingExpression path error: '{member}' {kind} not found on '{ownerType}'. "
			+ $"BindingExpression: Path='{binding.Path?.Path}' DataItem='{ownerType}'; "
			+ $"target element is '{target.GetType().FullName}' (Name='{name}'); "
			+ $"target property is '{property.Name}' (type '{property.PropertyType.Name}')");
	}
}
