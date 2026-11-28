using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>
/// The header of a <see cref="GridViewColumn"/>: a <see cref="ButtonBase"/> whose content is the column header.
/// Clicking it raises <see cref="ButtonBase.ClickEvent"/> (also reachable as <c>GridViewColumnHeader.ClickEvent</c>),
/// which bubbles to the <see cref="ListView"/>. A gripper at its right edge resizes the column.
/// </summary>
/// <remarks>
/// Backed by a <see cref="Gtk.Overlay"/> holding a <see cref="Gtk.Button"/> and the gripper <see cref="Thumb"/>.
/// Reordering the columns by drag is not implemented.
/// </remarks>
public class GridViewColumnHeader : ButtonBase
{
	const int GripperWidth = 6;

	static readonly DependencyPropertyKey _roleKey =
		DependencyProperty.RegisterReadOnly(nameof(Role), typeof(GridViewColumnHeaderRole),
			typeof(GridViewColumnHeader), new PropertyMetadata(GridViewColumnHeaderRole.Normal));

	/// <summary>Identifies the <see cref="Role"/> property.</summary>
	public static readonly DependencyProperty RoleProperty = _roleKey.DependencyProperty;

	static GridViewColumnHeader()
	{
		// The header keeps the look of the button theme.
		DefaultStyleKeyProperty.OverrideMetadata(typeof(GridViewColumnHeader),
			new PropertyMetadata(typeof(Button)));
	}

	Gtk.Button _button = null!;
	Thumb? _gripper;

	/// <summary>Creates a header with no column.</summary>
	public GridViewColumnHeader()
	{
	}

	/// <summary>Gets the column this header belongs to.</summary>
	public GridViewColumn? Column { get; internal set; }

	/// <summary>Gets the role of this header.</summary>
	public GridViewColumnHeaderRole Role
	{
		get => (GridViewColumnHeaderRole)GetValue(RoleProperty)!;
		internal set => SetValue(_roleKey, value);
	}

	/// <summary>The resize gripper, or null for a header that has no column to resize.</summary>
	internal Thumb? Gripper => _gripper;

	/// <inheritdoc/>
	protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() =>
		new Automation.Peers.GridViewColumnHeaderAutomationPeer(this);

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_button = new Gtk.Button { UseUnderline = true };
		_button.Label = AccessLabel(Content);
		_button.Clicked += (s, e) => OnClick();
		PresentAtCreation();
		if (Role != GridViewColumnHeaderRole.Normal) return _button;

		_gripper = new Thumb
		{
			Width = GripperWidth,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Stretch,
			Cursor = Input.Cursors.SizeWE,
		};
		_gripper.DragStarted += (s, e) => OnGripperDragStarted();
		_gripper.DragDelta += (s, e) => OnGripperDragDelta(e.HorizontalChange);
		_gripper.LogicalParent = this;
		var overlay = new Gtk.Overlay { Child = _button };
		overlay.AddOverlay(_gripper.Widget);
		return overlay;
	}

	// The gripper moves right as the column widens, and the Thumb reports deltas in its own, moving frame: each
	// delta lacks the distance the gripper has moved since the drag began. The pointer's travel is the sum of the
	// deltas plus that distance, which is the width change applied so far.
	double _dragSum;
	double _dragStartWidth;

	internal void OnGripperDragStarted()
	{
		_dragSum = 0;
		_dragStartWidth = Column?.ActualWidth ?? 0;
	}

	internal void OnGripperDragDelta(double delta)
	{
		var column = Column;
		if (column == null) return;
		_dragSum += delta;
		var moved = column.ActualWidth - _dragStartWidth;
		column.Width = Math.Max(0, _dragStartWidth + _dragSum + moved);
	}

	/// <summary>Widens (or narrows) the column by <paramref name="delta"/>, as a drag of the gripper does.</summary>
	internal void ResizeBy(double delta)
	{
		var column = Column;
		if (column == null || delta == 0) return;
		column.Width = Math.Max(0, column.ActualWidth + delta);
	}

	internal override bool GtkWidgetReady => _button != null;

	internal override void SetGtkLabel(string mnemonic)
	{
		if (_button != null) _button.Label = mnemonic;
	}

	internal override void SetGtkChild(Gtk.Widget? child)
	{
		if (_button != null) _button.Child = child!;
	}
}
