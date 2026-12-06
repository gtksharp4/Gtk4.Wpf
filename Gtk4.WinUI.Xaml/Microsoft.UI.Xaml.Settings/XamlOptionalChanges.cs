using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Settings;

/// <summary>The optional behaviour changes of the XAML engine, by id.</summary>
public enum XamlChangeId
{
	_Reserved = 0,
	IconNoGridOptimization = 61276805,
	OptimizeApplyStyles = 61697456,
	DefaultStyleOptimizations = 60995620,
	DeferContextFlyoutInit = 61098986,
}

/// <summary>
/// Switches the optional changes of the XAML engine on or off. The layer keeps the state and enforces the locking
/// rule (no change after <see cref="Lock"/>). The changes are optimizations of the Windows engine: the layer has no
/// behaviour that depends on them, so enabling one only records it.
/// </summary>
public sealed class XamlOptionalChanges
{
	static readonly HashSet<XamlChangeId> _enabled = new HashSet<XamlChangeId>();
	static readonly object _lock = new object();
	static bool _locked;

	XamlOptionalChanges()
	{
	}

	public static bool EnableChange(XamlChangeId changeId) => Change(changeId, true);

	public static bool DisableChange(XamlChangeId changeId) => Change(changeId, false);

	public static bool IsChangeEnabled(XamlChangeId changeId)
	{
		lock (_lock)
			return _enabled.Contains(changeId);
	}

	/// <summary>Freezes the changes; returns false when they were already locked.</summary>
	public static bool Lock()
	{
		lock (_lock)
		{
			bool was = _locked;
			_locked = true;
			return !was;
		}
	}

	/// <summary>Restores the initial state; for tests.</summary>
	internal static void ResetForTesting()
	{
		lock (_lock)
		{
			_enabled.Clear();
			_locked = false;
		}
	}

	public static bool IsLocked()
	{
		lock (_lock)
			return _locked;
	}

	static bool Change(XamlChangeId id, bool enable)
	{
		if (!Enum.IsDefined(typeof(XamlChangeId), id) || id == XamlChangeId._Reserved)
			return false;
		lock (_lock)
		{
			if (_locked)
				return false;
			if (enable)
				_enabled.Add(id);
			else
				_enabled.Remove(id);
			return true;
		}
	}
}
