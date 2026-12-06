using Microsoft.UI.Xaml.Media;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The presenter of the items of a GridView: a content presenter that follows the visual state of the item whose
/// template it is in. It shows PointerOverBackground, SelectedBackground or SelectedPointerOverBackground (with the
/// SelectedPointerOverBorderBrush and SelectedBorderThickness of a selected item) in place of Background, and
/// SelectedForeground in place of Foreground; a disabled item takes <see cref="DisabledOpacity"/>.
/// GridViewItemPresenterPadding and the content alignments are copied onto the presenter's own Padding and content
/// alignments when they are set. The check mark, focus, drag and reorder properties are stored only.
/// </summary>
public partial class GridViewItemPresenter
{
	SelectorItem? _owner;

	void InitializePresenter()
	{
		Loaded += (s, e) => Attach();
		Unloaded += (s, e) => Detach();
	}

	void Attach()
	{
		if (TemplatedParentCore is SelectorItem owner && !ReferenceEquals(owner, _owner))
		{
			Detach();
			_owner = owner;
			owner.StateChanged += Refresh;
		}
		Refresh();
	}

	void Detach()
	{
		if (_owner != null)
			_owner.StateChanged -= Refresh;
		_owner = null;
	}

	static void OnStateBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((GridViewItemPresenter)d).Refresh();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == BackgroundProperty || dp == BorderBrushProperty || dp == BorderThicknessProperty
			|| dp == ForegroundProperty || dp == OpacityProperty)
			Refresh();
	}

	internal void Refresh()
	{
		string state = _owner?.CommonStateName() ?? "Normal";
		bool selected = ItemPresenterState.IsSelected(state);
		string kind = selected ? state.Substring("Selected".Length) : state;
		bool over = kind == "PointerOver" || kind == "Pressed";
		var peer = (WpfC.ContentControl)Peer;
		var background = selected
			? ItemPresenterState.Pick(over ? SelectedPointerOverBackground : null, SelectedBackground, Background)
			: ItemPresenterState.Pick(over ? PointerOverBackground : null, Background);
		var border = selected && over
			? ItemPresenterState.Pick(SelectedPointerOverBorderBrush, BorderBrush) : BorderBrush;
		var foreground = ItemPresenterState.Pick(selected ? SelectedForeground : null, Foreground);
		peer.Background = background.ToWpf();
		peer.BorderBrush = border.ToWpf();
		peer.BorderThickness = (selected && SelectedBorderThickness != default
			? SelectedBorderThickness : BorderThickness).ToWpf();
		if (foreground != null)
			peer.Foreground = foreground.ToWpf();
		else
			peer.ClearValue(WpfC.Control.ForegroundProperty);
		peer.Opacity = Opacity * (kind == "Disabled" ? DisabledOpacity : 1.0);
		if (HasLocalValue(GridViewItemPresenterPaddingProperty))
			Padding = GridViewItemPresenterPadding;
		if (HasLocalValue(GridViewItemPresenterHorizontalContentAlignmentProperty))
			HorizontalContentAlignment = GridViewItemPresenterHorizontalContentAlignment;
		if (HasLocalValue(GridViewItemPresenterVerticalContentAlignmentProperty))
			VerticalContentAlignment = GridViewItemPresenterVerticalContentAlignment;
	}
}
