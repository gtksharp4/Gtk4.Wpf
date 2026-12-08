using System;
using System.Text;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

[Markup.ContentProperty(Name = "Inlines")]
public sealed partial class TextBlock : FrameworkElement
{
	bool _syncing;

	public TextBlock()
	{
		Inlines = new InlineCollection(
			(i, inline) => { inline.Owner = SyncFromInlines; SyncFromInlines(); },
			(i, inline) => { inline.Owner = null; SyncFromInlines(); });
		InitText();
		InitTrimmed();
		InitMembers();
	}

	public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
		nameof(Text), typeof(string), typeof(TextBlock), new PropertyMetadata(string.Empty));

	public static DependencyProperty FontSizeProperty { get; } = DependencyProperty.Register(
		nameof(FontSize), typeof(double), typeof(TextBlock), new PropertyMetadata(14.0));

	public static DependencyProperty ForegroundProperty { get; } = DependencyProperty.Register(
		nameof(Foreground), typeof(Brush), typeof(TextBlock), new PropertyMetadata(null!));

	public static DependencyProperty FontWeightProperty { get; } = DependencyProperty.Register(
		nameof(FontWeight), typeof(FontWeight), typeof(TextBlock), new PropertyMetadata(new FontWeight(400)));

	public static DependencyProperty TextWrappingProperty { get; } = DependencyProperty.Register(
		nameof(TextWrapping), typeof(TextWrapping), typeof(TextBlock), new PropertyMetadata(TextWrapping.NoWrap));

	public string Text
	{
		get => (string?)GetValue(TextProperty) ?? string.Empty; // a binding may push null; an HSTRING is never null
		set => SetValue(TextProperty, value ?? string.Empty);
	}

	public double FontSize
	{
		get => (double)GetValue(FontSizeProperty);
		set => SetValue(FontSizeProperty, value);
	}

	public Brush Foreground
	{
		get => (Brush)GetValue(ForegroundProperty);
		set => SetValue(ForegroundProperty, value);
	}

	public FontWeight FontWeight
	{
		get => (FontWeight)GetValue(FontWeightProperty);
		set => SetValue(FontWeightProperty, value);
	}

	public TextWrapping TextWrapping
	{
		get => (TextWrapping)GetValue(TextWrappingProperty);
		set => SetValue(TextWrappingProperty, value);
	}

	public InlineCollection Inlines { get; }

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.TextBlock();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyMembersToPeer(dp, value);
		var peer = (WpfC.TextBlock)Peer;
		if (dp == TextProperty)
		{
			if (_syncing)
				return;
			// A binding whose source value is null clears the text, as in WinUI.
			string text = (string?)value ?? string.Empty;
			ReplaceInlines(text);
			peer.Text = text;
			if (_highlightsApplied) RefreshHighlights();
			OnContentChanged();
		}
		else if (dp == FontSizeProperty)
		{
			peer.FontSize = (double)value!;
			if (Inlines.Count > 0)
				SyncFromInlines(); // the character spacing of the inlines is a part of the font size
		}
		else if (dp == ForegroundProperty) ApplyForeground(peer);
		else if (dp == FontWeightProperty) peer.FontWeight = ((FontWeight)value!).ToWpf();
		else if (dp == TextWrappingProperty) peer.TextWrapping = ((TextWrapping)value!).ToWpf();
		else ApplyTextExtras(peer, dp, value);
	}

	// Setting Text replaces the inlines by a single run, as in WinUI.
	void ReplaceInlines(string text)
	{
		_syncing = true;
		try
		{
			Inlines.Clear();
			if (text.Length > 0)
				Inlines.Add(new Run { Text = text });
		}
		finally { _syncing = false; }
	}

	// The inlines changed: Text becomes their concatenation and the peer shows the runs.
	internal void SyncFromInlines()
	{
		if (_syncing)
			return;
		_syncing = true;
		try
		{
			var text = new StringBuilder();
			var peer = (WpfC.TextBlock)Peer;
			peer.BeginInlineRebuild();
			try
			{
				peer.Inlines.Clear();
				foreach (var inline in Inlines)
				{
					inline.AppendText(text);
					peer.Inlines.Add(inline.CreatePeerInline());
				}
			}
			finally { peer.EndInlineRebuild(); }
			SetValue(TextProperty, text.ToString());
			if (_highlighters != null && _highlighters.Count > 0)
				RefreshHighlights();
			OnContentChanged();
		}
		finally { _syncing = false; }
	}
}
