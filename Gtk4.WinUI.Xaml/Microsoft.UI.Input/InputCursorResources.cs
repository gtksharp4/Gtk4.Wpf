using System;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input;

/// <summary>
/// A cursor named by a Windows cursor resource id. The standard ids (<c>IDC_ARROW</c> 32512 and the other system
/// cursors, up to <c>IDC_HELP</c> 32651) show the matching GTK cursor; any other id has no resource to load on GTK
/// and shows the arrow. <see cref="ModuleName"/> is kept as given.
/// </summary>
public sealed class InputDesktopResourceCursor : InputCursor
{
	InputDesktopResourceCursor(string? moduleName, uint resourceId)
	{
		ModuleName = moduleName!;
		ResourceId = resourceId;
		Shape = ShapeOf(resourceId);
	}

	public string ModuleName { get; }

	public uint ResourceId { get; }

	internal InputSystemCursorShape Shape { get; }

	public static InputDesktopResourceCursor Create(uint resourceId) => new InputDesktopResourceCursor(null, resourceId);

	public static InputDesktopResourceCursor CreateFromModule(string moduleName, uint resourceId)
	{
		if (moduleName == null)
			throw new ArgumentNullException(nameof(moduleName));
		return new InputDesktopResourceCursor(moduleName, resourceId);
	}

	internal override WpfInput.Cursor ToWpf() => InputSystemCursor.Create(Shape).ToWpf();

	internal static InputSystemCursorShape ShapeOf(uint resourceId) => resourceId switch
	{
		32513 => InputSystemCursorShape.IBeam,
		32514 => InputSystemCursorShape.Wait,
		32515 => InputSystemCursorShape.Cross,
		32516 => InputSystemCursorShape.UpArrow,
		32642 => InputSystemCursorShape.SizeNorthwestSoutheast,
		32643 => InputSystemCursorShape.SizeNortheastSouthwest,
		32644 => InputSystemCursorShape.SizeWestEast,
		32645 => InputSystemCursorShape.SizeNorthSouth,
		32646 => InputSystemCursorShape.SizeAll,
		32648 => InputSystemCursorShape.UniversalNo,
		32649 => InputSystemCursorShape.Hand,
		32650 => InputSystemCursorShape.AppStarting,
		32651 => InputSystemCursorShape.Help,
		_ => InputSystemCursorShape.Arrow,
	};
}

/// <summary>
/// A cursor named by a Windows cursor resource name. The names of the standard cursors (<c>IDC_ARROW</c>,
/// <c>IDC_IBEAM</c>, <c>IDC_WAIT</c>, <c>IDC_CROSS</c>, <c>IDC_UPARROW</c>, <c>IDC_SIZENWSE</c>, <c>IDC_SIZENESW</c>,
/// <c>IDC_SIZEWE</c>, <c>IDC_SIZENS</c>, <c>IDC_SIZEALL</c>, <c>IDC_NO</c>, <c>IDC_HAND</c>, <c>IDC_APPSTARTING</c>,
/// <c>IDC_HELP</c>) show the matching GTK cursor; any other name has no resource to load on GTK and shows the arrow.
/// </summary>
public sealed class InputDesktopNamedResourceCursor : InputCursor
{
	InputDesktopNamedResourceCursor(string? moduleName, string resourceName)
	{
		ModuleName = moduleName!;
		ResourceName = resourceName;
		Shape = ShapeOf(resourceName);
	}

	public string ModuleName { get; }

	public string ResourceName { get; }

	internal InputSystemCursorShape Shape { get; }

	public static InputDesktopNamedResourceCursor Create(string resourceName)
	{
		if (resourceName == null)
			throw new ArgumentNullException(nameof(resourceName));
		return new InputDesktopNamedResourceCursor(null, resourceName);
	}

	public static InputDesktopNamedResourceCursor CreateFromModule(string moduleName, string resourceName)
	{
		if (moduleName == null)
			throw new ArgumentNullException(nameof(moduleName));
		if (resourceName == null)
			throw new ArgumentNullException(nameof(resourceName));
		return new InputDesktopNamedResourceCursor(moduleName, resourceName);
	}

	internal override WpfInput.Cursor ToWpf() => InputSystemCursor.Create(Shape).ToWpf();

	static InputSystemCursorShape ShapeOf(string name) => name.ToUpperInvariant() switch
	{
		"IDC_IBEAM" => InputSystemCursorShape.IBeam,
		"IDC_WAIT" => InputSystemCursorShape.Wait,
		"IDC_CROSS" => InputSystemCursorShape.Cross,
		"IDC_UPARROW" => InputSystemCursorShape.UpArrow,
		"IDC_SIZENWSE" => InputSystemCursorShape.SizeNorthwestSoutheast,
		"IDC_SIZENESW" => InputSystemCursorShape.SizeNortheastSouthwest,
		"IDC_SIZEWE" => InputSystemCursorShape.SizeWestEast,
		"IDC_SIZENS" => InputSystemCursorShape.SizeNorthSouth,
		"IDC_SIZEALL" => InputSystemCursorShape.SizeAll,
		"IDC_NO" => InputSystemCursorShape.UniversalNo,
		"IDC_HAND" => InputSystemCursorShape.Hand,
		"IDC_APPSTARTING" => InputSystemCursorShape.AppStarting,
		"IDC_HELP" => InputSystemCursorShape.Help,
		_ => InputSystemCursorShape.Arrow,
	};
}
