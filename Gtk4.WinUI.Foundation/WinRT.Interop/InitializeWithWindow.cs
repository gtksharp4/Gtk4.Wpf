using System;
using System.Runtime.CompilerServices;

namespace WinRT.Interop;

/// <summary>Associates a picker or dialog with the window that owns it.</summary>
public static class InitializeWithWindow
{
	static readonly ConditionalWeakTable<object, object> _windows = new ConditionalWeakTable<object, object>();

	public static void Initialize(object target, IntPtr hwnd)
	{
		if (target == null) throw new ArgumentNullException(nameof(target));
		_windows.Remove(target);
		_windows.Add(target, hwnd);
	}

	/// <summary>The handle given to <see cref="Initialize"/> for <paramref name="target"/>, or zero.</summary>
	internal static IntPtr HandleOf(object target) =>
		_windows.TryGetValue(target, out var handle) ? (IntPtr)handle : IntPtr.Zero;
}
