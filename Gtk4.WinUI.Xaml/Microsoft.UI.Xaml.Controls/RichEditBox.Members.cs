using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The casing, alignment, description and styling members of the RichEditBox, and the services its document gets from
/// the box (character rectangles, undo, caret). The editor is a <see cref="TextBox"/>: casing, undo and the selection
/// colours are those of the TextBox members, and the document's undo is the editor's.
/// </summary>
public partial class RichEditBox
{
	public static DependencyProperty CharacterCasingProperty { get; } = DependencyProperty.Register(
		nameof(CharacterCasing), typeof(CharacterCasing), typeof(RichEditBox), new PropertyMetadata(CharacterCasing.Normal));

	public static DependencyProperty DescriptionProperty { get; } = DependencyProperty.Register(
		nameof(Description), typeof(object), typeof(RichEditBox), new PropertyMetadata(null!));

	public static DependencyProperty HorizontalTextAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalTextAlignment), typeof(TextAlignment), typeof(RichEditBox),
		new PropertyMetadata(TextAlignment.Left));

	public static DependencyProperty InputScopeProperty { get; } = DependencyProperty.Register(
		nameof(InputScope), typeof(InputScope), typeof(RichEditBox), new PropertyMetadata(null!));

	public static DependencyProperty IsColorFontEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsColorFontEnabled), typeof(bool), typeof(RichEditBox), new PropertyMetadata(true));

	public static DependencyProperty PreventKeyboardDisplayOnProgrammaticFocusProperty { get; } =
		DependencyProperty.Register(nameof(PreventKeyboardDisplayOnProgrammaticFocus), typeof(bool), typeof(RichEditBox),
			new PropertyMetadata(false));

	public static DependencyProperty ProofingMenuFlyoutProperty { get; } = DependencyProperty.Register(
		nameof(ProofingMenuFlyout), typeof(FlyoutBase), typeof(RichEditBox), new PropertyMetadata(null!));

	public static DependencyProperty SelectionHighlightColorProperty { get; } = DependencyProperty.Register(
		nameof(SelectionHighlightColor), typeof(SolidColorBrush), typeof(RichEditBox), new PropertyMetadata(null!));

	public static DependencyProperty SelectionHighlightColorWhenNotFocusedProperty { get; } = DependencyProperty.Register(
		nameof(SelectionHighlightColorWhenNotFocused), typeof(SolidColorBrush), typeof(RichEditBox),
		new PropertyMetadata(null!));

	public static DependencyProperty TextReadingOrderProperty { get; } = DependencyProperty.Register(
		nameof(TextReadingOrder), typeof(TextReadingOrder), typeof(RichEditBox),
		new PropertyMetadata(TextReadingOrder.Default));

	/// <summary>The case the text the user types or pastes is converted to; text set through the document is not converted.</summary>
	public CharacterCasing CharacterCasing
	{
		get => (CharacterCasing)GetValue(CharacterCasingProperty);
		set => SetValue(CharacterCasingProperty, value);
	}

	/// <summary>Stored; drawn by a ControlTemplate that binds to it, as the Header is.</summary>
	public object Description
	{
		get => GetValue(DescriptionProperty);
		set => SetValue(DescriptionProperty, value);
	}

	/// <summary>The same setting as <see cref="TextAlignment"/>: setting one sets the other.</summary>
	public TextAlignment HorizontalTextAlignment
	{
		get => (TextAlignment)GetValue(HorizontalTextAlignmentProperty);
		set => SetValue(HorizontalTextAlignmentProperty, value);
	}

	/// <summary>See <see cref="Microsoft.UI.Xaml.Input.InputScope"/>: stored, no on-screen keyboard to steer.</summary>
	public InputScope InputScope
	{
		get => (InputScope)GetValue(InputScopeProperty);
		set => SetValue(InputScopeProperty, value);
	}

	/// <summary>Stored only: Pango draws colour glyphs when the font has them and has no switch against it.</summary>
	public bool IsColorFontEnabled
	{
		get => (bool)GetValue(IsColorFontEnabledProperty);
		set => SetValue(IsColorFontEnabledProperty, value);
	}

	/// <summary>Stored only: the layer opens no on-screen keyboard, so there is none to keep closed.</summary>
	public bool PreventKeyboardDisplayOnProgrammaticFocus
	{
		get => (bool)GetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty);
		set => SetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty, value);
	}

	/// <summary>Always null: it is the flyout for a misspelled word, and the box marks none (no spell checker on GTK 4).</summary>
	public FlyoutBase ProofingMenuFlyout => (FlyoutBase)GetValue(ProofingMenuFlyoutProperty);

	/// <summary>The colour of the selection while the box has focus; null is the theme colour.</summary>
	public SolidColorBrush SelectionHighlightColor
	{
		get => (SolidColorBrush)GetValue(SelectionHighlightColorProperty);
		set => SetValue(SelectionHighlightColorProperty, value);
	}

	/// <summary>The colour of the selection while the box does not have focus; null is the theme colour.</summary>
	public SolidColorBrush SelectionHighlightColorWhenNotFocused
	{
		get => (SolidColorBrush)GetValue(SelectionHighlightColorWhenNotFocusedProperty);
		set => SetValue(SelectionHighlightColorWhenNotFocusedProperty, value);
	}

	/// <summary>Stored only: a GTK text view finds the direction of each paragraph itself.</summary>
	public TextReadingOrder TextReadingOrder
	{
		get => (TextReadingOrder)GetValue(TextReadingOrderProperty);
		set => SetValue(TextReadingOrderProperty, value);
	}

	/// <summary>No linguistic service exists on GTK: the list is always empty.</summary>
	public IAsyncOperation<IReadOnlyList<string>> GetLinguisticAlternativesAsync() =>
		Task.FromResult<IReadOnlyList<string>>(new List<string>()).AsAsyncOperation();

	void InitMembers()
	{
		_document.AttachHost(new EditorHost(this));
		_box.TextChanged += (s, e) => _box.UndoStateChanged();
	}

	void ApplyMembersToEditor(DependencyProperty dp, object? value)
	{
		if (dp == CharacterCasingProperty) _box.CharacterCasing = (CharacterCasing)value!;
		else if (dp == SelectionHighlightColorProperty) _box.SelectionHighlightColor = (SolidColorBrush)value!;
		else if (dp == SelectionHighlightColorWhenNotFocusedProperty)
			_box.SelectionHighlightColorWhenNotFocused = (SolidColorBrush)value!;
		else if (dp == TextAlignmentProperty && HorizontalTextAlignment != (TextAlignment)value!)
			HorizontalTextAlignment = (TextAlignment)value!;
		else if (dp == HorizontalTextAlignmentProperty && TextAlignment != (TextAlignment)value!)
			TextAlignment = (TextAlignment)value!;
	}

	// The origin of the editor in the box: the header, when there is one, sits above it.
	Point EditorOrigin()
	{
		try
		{
			return _box.TransformToVisual(this).TransformPoint(new Point(0, 0));
		}
		catch (Exception)
		{
			return new Point(0, 0);
		}
	}

	sealed class EditorHost : ITextHost
	{
		readonly RichEditBox _owner;

		public EditorHost(RichEditBox owner)
		{
			_owner = owner;
		}

		TextBox Box => _owner._box;

		public bool IsReadOnly => _owner.IsReadOnly;

		public bool TryGetCharacterRect(int index, out Rect rect, out double baseline)
		{
			if (!Box.TryGetCharacterRect(index, out var local, out baseline))
			{
				rect = default;
				return false;
			}
			var origin = _owner.EditorOrigin();
			rect = new Rect(local.X + origin.X, local.Y + origin.Y, local.Width, local.Height);
			baseline += origin.Y;
			return true;
		}

		public bool TryGetCharacterIndex(Point point, out int index)
		{
			var origin = _owner.EditorOrigin();
			return Box.TryGetCharacterIndex(new Point(point.X - origin.X, point.Y - origin.Y), out index);
		}

		public bool ScrollIntoView(int index) => Box.ScrollToCharacter(index);

		public bool CanUndo => Box.CanUndo;

		public bool CanRedo => Box.CanRedo;

		public void Undo() => Box.Undo();

		public void Redo() => Box.Redo();

		public void ClearUndoRedoHistory() => Box.ClearUndoRedoHistory();

		public void BeginUndoGroup() => Box.History.BeginGroup();

		public void EndUndoGroup() => Box.History.EndGroup();

		public uint UndoLimit
		{
			get => Box.History.Limit;
			set => Box.History.Limit = value;
		}

		public void SetCaretVisible(bool visible) => ((WpfC.TextBox)Box.Peer).CaretHidden = !visible;
	}
}
