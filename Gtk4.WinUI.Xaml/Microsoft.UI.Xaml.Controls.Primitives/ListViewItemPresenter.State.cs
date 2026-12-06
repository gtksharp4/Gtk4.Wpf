using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The presenter of the items of a ListView: a content presenter that follows the visual state of the item whose
/// template it is in (the nearest SelectorItem). It shows the brush of the current state, the first of its chain that
/// is set: PointerOver, Pressed, Selected, SelectedPointerOver, SelectedPressed or SelectedDisabled background, border
/// brush and foreground, falling back to Background, BorderBrush and Foreground; a disabled item takes
/// <see cref="DisabledOpacity"/>. ListViewItemPresenterPadding and the content alignments are copied onto the
/// presenter's own Padding and content alignments when they are set. The check box, selection indicator, focus,
/// reveal, drag and reorder properties are stored only: the Fluent ListViewItem template draws those parts itself.
/// </summary>
public partial class ListViewItemPresenter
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
		((ListViewItemPresenter)d).Refresh();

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
		var peer = (WpfC.ContentControl)Peer;
		var background = kind switch
		{
			"PointerOver" => ItemPresenterState.Pick(
				selected ? SelectedPointerOverBackground : PointerOverBackground, selected ? SelectedBackground : null,
				Background),
			"Pressed" => ItemPresenterState.Pick(
				selected ? SelectedPressedBackground : PressedBackground, selected ? SelectedBackground : null,
				PointerOverBackground, Background),
			"Disabled" => ItemPresenterState.Pick(selected ? SelectedDisabledBackground : null,
				selected ? SelectedBackground : null, Background),
			_ => ItemPresenterState.Pick(selected ? SelectedBackground : null, Background),
		};
		var border = kind switch
		{
			"PointerOver" => ItemPresenterState.Pick(
				selected ? SelectedPointerOverBorderBrush : PointerOverBorderBrush,
				selected ? SelectedBorderBrush : null, BorderBrush),
			"Pressed" => ItemPresenterState.Pick(
				selected ? SelectedPressedBorderBrush : null, selected ? SelectedBorderBrush : null, BorderBrush),
			"Disabled" => ItemPresenterState.Pick(selected ? SelectedDisabledBorderBrush : null,
				selected ? SelectedBorderBrush : null, BorderBrush),
			_ => ItemPresenterState.Pick(selected ? SelectedBorderBrush : null, BorderBrush),
		};
		var foreground = ItemPresenterState.Pick(
			selected ? SelectedForeground : null, kind == "PointerOver" ? PointerOverForeground : null, Foreground);
		peer.Background = background.ToWpf();
		peer.BorderBrush = border.ToWpf();
		peer.BorderThickness = (selected && SelectedBorderThickness != default
			? SelectedBorderThickness : BorderThickness).ToWpf();
		if (foreground != null)
			peer.Foreground = foreground.ToWpf();
		else
			peer.ClearValue(WpfC.Control.ForegroundProperty);
		peer.Opacity = Opacity * (kind == "Disabled" ? DisabledOpacity : 1.0);
		if (HasLocalValue(ListViewItemPresenterPaddingProperty))
			Padding = ListViewItemPresenterPadding;
		if (HasLocalValue(ListViewItemPresenterHorizontalContentAlignmentProperty))
			HorizontalContentAlignment = ListViewItemPresenterHorizontalContentAlignment;
		if (HasLocalValue(ListViewItemPresenterVerticalContentAlignmentProperty))
			VerticalContentAlignment = ListViewItemPresenterVerticalContentAlignment;
	}
}
