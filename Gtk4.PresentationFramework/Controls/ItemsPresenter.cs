using System.Collections.Generic;
using System.Linq;

namespace System.Windows.Controls;

/// <summary>
/// Marks where a <see cref="GroupItem"/> template shows the items of its group, in the panel of
/// <see cref="GroupStyle.Panel"/> (a vertical <see cref="StackPanel"/> by default).
/// </summary>
/// <remarks>
/// In this layer only a <see cref="GroupItem"/> fills an ItemsPresenter; the one in any other template stays empty.
/// </remarks>
public class ItemsPresenter : FrameworkElement
{
	/// <inheritdoc/>
	internal override bool HostsElements => true;

	Gtk.Box? _box;
	Panel? _panel;

	/// <summary>Creates a presenter.</summary>
	public ItemsPresenter()
	{
	}

	/// <summary>The template of the hosted panel; read when the first item arrives.</summary>
	internal ItemsPanelTemplate? PanelTemplate { get; set; }

	internal override bool IsWidgetCreated => _box != null;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_box = new Gtk.Box(Gtk.Orientation.Vertical, 0);
		return _box;
	}

	/// <inheritdoc/>
	internal override IEnumerable<UIElement> VisualChildren =>
		_panel != null ? new UIElement[] { _panel } : Enumerable.Empty<UIElement>();

	Panel EnsurePanel()
	{
		if (_panel != null) return _panel;
		_ = Widget;
		var created = PanelTemplate?.CreatePanel();
		// A single-instance template hands every group the same Panel: use a stack panel for the others.
		if (created == null || (created.LogicalParent != null && !ReferenceEquals(created.LogicalParent, this)))
			created = new StackPanel();
		_panel = created;
		_panel.LogicalParent = this;
		_box!.Add(_panel.Widget);
		return _panel;
	}

	internal void AddItem(UIElement container) => EnsurePanel().Children.Add(container);

	internal void RemoveItem(UIElement container) => _panel?.Children.Remove(container);
}
