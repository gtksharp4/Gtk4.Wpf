using System;
using Microsoft.Windows.ApplicationModel.Resources;

namespace Windows.ApplicationModel.Resources;

/// <summary>
/// An app can supply the resource manager the XAML framework uses for x:Uid
/// (Application.ResourceManagerRequested): the first
/// x:Uid lookup after <see cref="ManagerRequest"/> is set asks for it once. Only x:Uid lookups see it: a ResourceLoader
/// keeps reading the .resw files, as an app's own loaders keep their own manager in WinUI.
/// </summary>
static partial class ResourceStore
{
	static readonly object _customLock = new object();
	static Func<IResourceManager?>? _managerRequest;
	static bool _requested;
	static IResourceManager? _custom;

	/// <summary>Asks the app for its manager; set by the application when a handler for the request exists.</summary>
	public static Func<IResourceManager?>? ManagerRequest
	{
		set
		{
			lock (_customLock)
			{
				_managerRequest = value;
				_requested = false;
				_custom = null;
			}
		}
	}

	public static bool TryCustom(string name, out string value)
	{
		value = string.Empty;
		IResourceManager? manager;
		lock (_customLock)
		{
			if (_managerRequest == null)
				return false;
			if (!_requested)
			{
				_requested = true;
				_custom = _managerRequest();
			}
			manager = _custom;
		}
		var found = manager?.MainResourceMap.TryGetValue("Resources/" + name.Replace('.', '/'));
		if (found == null)
			return false;
		value = found.ValueAsString;
		return true;
	}
}
