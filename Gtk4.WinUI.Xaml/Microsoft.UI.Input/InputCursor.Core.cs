using System;
using global::Windows.UI.Core;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input;

public partial class InputCursor
{
	/// <summary>
	/// The cursor a <see cref="CoreCursor"/> names: an <see cref="InputSystemCursor"/> for a standard type and an
	/// <see cref="InputCustomCursor"/> for <see cref="CoreCursorType.Custom"/>.
	/// </summary>
	public static InputCursor CreateFromCoreCursor(CoreCursor cursor)
	{
		if (cursor == null)
			throw new ArgumentNullException(nameof(cursor));
		if (cursor.Type == CoreCursorType.Custom)
			return new InputCustomCursor(cursor.Id);
		if (!Enum.IsDefined(typeof(CoreCursorType), cursor.Type))
			throw new ArgumentException("The cursor type is not defined.", nameof(cursor));
		// The two enums share their values, except that CoreCursorType has Custom at 2.
		var shape = cursor.Type switch
		{
			CoreCursorType.Arrow => InputSystemCursorShape.Arrow,
			CoreCursorType.Cross => InputSystemCursorShape.Cross,
			CoreCursorType.Hand => InputSystemCursorShape.Hand,
			CoreCursorType.Help => InputSystemCursorShape.Help,
			CoreCursorType.IBeam => InputSystemCursorShape.IBeam,
			CoreCursorType.SizeAll => InputSystemCursorShape.SizeAll,
			CoreCursorType.SizeNortheastSouthwest => InputSystemCursorShape.SizeNortheastSouthwest,
			CoreCursorType.SizeNorthSouth => InputSystemCursorShape.SizeNorthSouth,
			CoreCursorType.SizeNorthwestSoutheast => InputSystemCursorShape.SizeNorthwestSoutheast,
			CoreCursorType.SizeWestEast => InputSystemCursorShape.SizeWestEast,
			CoreCursorType.UniversalNo => InputSystemCursorShape.UniversalNo,
			CoreCursorType.UpArrow => InputSystemCursorShape.UpArrow,
			CoreCursorType.Wait => InputSystemCursorShape.Wait,
			CoreCursorType.Pin => InputSystemCursorShape.Pin,
			_ => InputSystemCursorShape.Person,
		};
		return InputSystemCursor.Create(shape);
	}
}

/// <summary>
/// A cursor an app supplies (a <see cref="CoreCursorType.Custom"/> cursor of a <see cref="CoreCursor"/>). The real type has
/// no public member and no public way to make one except <see cref="InputCursor.CreateFromCoreCursor"/>; the resource
/// that id names lives in the app's native resources, which GTK cannot load, so the cursor shows the arrow.
/// </summary>
public class InputCustomCursor : InputCursor
{
	internal InputCustomCursor(uint resourceId)
	{
		ResourceId = resourceId;
	}

	/// <summary>The id of the resource the app named.</summary>
	internal uint ResourceId { get; }

	internal override WpfInput.Cursor ToWpf() => WpfInput.Cursors.Arrow;
}
