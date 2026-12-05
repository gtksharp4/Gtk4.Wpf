using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Documents;

/// <summary>A span of text by character index: <see cref="StartIndex"/> and <see cref="Length"/>.</summary>
public struct TextRange : IEquatable<TextRange>
{
	public int StartIndex;

	public int Length;

	public TextRange(int startIndex, int length)
	{
		StartIndex = startIndex;
		Length = length;
	}

	public bool Equals(TextRange other) => StartIndex == other.StartIndex && Length == other.Length;

	public override bool Equals(object? obj) => obj is TextRange other && Equals(other);

	public override int GetHashCode() => StartIndex * 397 ^ Length;

	public static bool operator ==(TextRange left, TextRange right) => left.Equals(right);

	public static bool operator !=(TextRange left, TextRange right) => !left.Equals(right);
}

/// <summary>
/// Paints a background (and optionally a foreground) behind ranges of the text of a <c>RichTextBlock</c>. The range
/// indexes count the characters of the runs, one for each line break and one between two paragraphs. Where
/// highlighters overlap, the one later in the collection wins.
/// </summary>
public class TextHighlighter : DependencyObject
{
	public TextHighlighter()
	{
		var ranges = new ObservableCollection<TextRange>();
		ranges.CollectionChanged += (s, e) => Changed?.Invoke();
		Ranges = ranges;
	}

	public static DependencyProperty BackgroundProperty { get; } = DependencyProperty.Register(
		nameof(Background), typeof(Brush), typeof(TextHighlighter),
		new PropertyMetadata(null!, (d, e) => ((TextHighlighter)d).Changed?.Invoke()));

	public static DependencyProperty ForegroundProperty { get; } = DependencyProperty.Register(
		nameof(Foreground), typeof(Brush), typeof(TextHighlighter),
		new PropertyMetadata(null!, (d, e) => ((TextHighlighter)d).Changed?.Invoke()));

	public Brush Background
	{
		get => (Brush)GetValue(BackgroundProperty);
		set => SetValue(BackgroundProperty, value);
	}

	public Brush Foreground
	{
		get => (Brush)GetValue(ForegroundProperty);
		set => SetValue(ForegroundProperty, value);
	}

	public IList<TextRange> Ranges { get; }

	/// <summary>Raised when the ranges or the brushes change, so that the host repaints.</summary>
	internal event Action? Changed;
}

/// <summary>The highlighters of a text block; a change of the list or of a highlighter calls <c>changed</c>.</summary>
sealed class TextHighlighterCollection : ObservableCollection<TextHighlighter>
{
	readonly Action _changed;

	public TextHighlighterCollection(Action changed)
	{
		_changed = changed;
		CollectionChanged += OnCollectionChanged;
	}

	void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		if (e.OldItems != null)
			foreach (TextHighlighter old in e.OldItems)
				old.Changed -= _changed;
		if (e.NewItems != null)
			foreach (TextHighlighter added in e.NewItems)
				added.Changed += _changed;
		_changed();
	}
}
