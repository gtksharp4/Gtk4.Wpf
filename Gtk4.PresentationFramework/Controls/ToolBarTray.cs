using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Markup;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>
/// Hosts <see cref="ToolBar"/> objects. The toolbars are laid out in bands (<see cref="ToolBar.Band"/>, then
/// <see cref="ToolBar.BandIndex"/>) in a wrapping panel; they cannot be dragged between bands, so
/// <see cref="IsLocked"/> is stored only.
/// </summary>
[ContentProperty("ToolBars")]
public class ToolBarTray : FrameworkElement
{
	/// <summary>Identifies <see cref="Background"/>.</summary>
	public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(
		nameof(Background), typeof(Brush), typeof(ToolBarTray), new PropertyMetadata(null));

	/// <summary>Identifies <see cref="Orientation"/>.</summary>
	public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(ToolBarTray),
		new PropertyMetadata(Orientation.Horizontal, OnOrientationChanged));

	/// <summary>Identifies the IsLocked attached property.</summary>
	public static readonly DependencyProperty IsLockedProperty = DependencyProperty.RegisterAttached(
		"IsLocked", typeof(bool), typeof(ToolBarTray), new PropertyMetadata(false));

	readonly WrapPanel _panel = new WrapPanel();
	Gtk.Box? _box;

	/// <summary>Creates an empty tray.</summary>
	public ToolBarTray()
	{
		ToolBars = new ToolBarCollection(this);
		_panel.LogicalParent = this;
	}

	/// <summary>The toolbars of the tray.</summary>
	public Collection<ToolBar> ToolBars { get; }

	/// <summary>The brush behind the toolbars.</summary>
	public Brush? Background
	{
		get => (Brush?)GetValue(BackgroundProperty);
		set => SetValue(BackgroundProperty, value);
	}

	/// <summary>Whether toolbars flow horizontally (default) or vertically.</summary>
	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty)!;
		set => SetValue(OrientationProperty, value);
	}

	/// <summary>Whether the toolbars of the tray are locked in place.</summary>
	public bool IsLocked
	{
		get => (bool)GetValue(IsLockedProperty)!;
		set => SetValue(IsLockedProperty, value);
	}

	/// <summary>Gets the IsLocked value of <paramref name="element"/>.</summary>
	public static bool GetIsLocked(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		return (bool)element.GetValue(IsLockedProperty)!;
	}

	/// <summary>Sets the IsLocked value of <paramref name="element"/>.</summary>
	public static void SetIsLocked(DependencyObject element, bool value)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		element.SetValue(IsLockedProperty, value);
	}

	static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((ToolBarTray)d)._panel.Orientation = (Orientation)e.NewValue!;

	void Rebuild()
	{
		_panel.Children.Clear();
		foreach (var bar in ToolBars.OrderBy(t => t.Band).ThenBy(t => t.BandIndex))
			_panel.Children.Add(bar);
	}

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_box = new Gtk.Box(Gtk.Orientation.Vertical, 0);
		_box.Add(_panel.Widget);
		return _box;
	}

	/// <inheritdoc/>
	internal override IEnumerable<UIElement> VisualChildren => new UIElement[] { _panel };

	/// <inheritdoc/>
	protected override Size MeasureOverride(Size availableSize)
	{
		_panel.Measure(availableSize);
		return _panel.DesiredSize;
	}

	/// <inheritdoc/>
	protected override Size ArrangeOverride(Size finalSize)
	{
		_panel.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
		return finalSize;
	}

	sealed class ToolBarCollection : Collection<ToolBar>
	{
		readonly ToolBarTray _owner;

		internal ToolBarCollection(ToolBarTray owner) => _owner = owner;

		protected override void InsertItem(int index, ToolBar item)
		{
			base.InsertItem(index, item);
			_owner.Rebuild();
		}

		protected override void RemoveItem(int index)
		{
			base.RemoveItem(index);
			_owner.Rebuild();
		}

		protected override void SetItem(int index, ToolBar item)
		{
			base.SetItem(index, item);
			_owner.Rebuild();
		}

		protected override void ClearItems()
		{
			base.ClearItems();
			_owner.Rebuild();
		}
	}
}
