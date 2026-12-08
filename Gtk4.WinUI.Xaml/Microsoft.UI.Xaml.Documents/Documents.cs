using System;
using System.Text;
using Microsoft.UI.Xaml.Controls;
using Wpf = System.Windows;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml.Documents;

public partial class TextElement : DependencyObject
{
	internal TextElement()
	{
	}
}

public class Inline : TextElement
{
	Action? _owner;

	internal Inline()
	{
	}

	/// <summary>Called when the inlines changed: the text control (or block) the inline belongs to.</summary>
	internal Action? Owner
	{
		get => _owner;
		set
		{
			_owner = value;
			OnOwnerChanged();
		}
	}

	/// <summary>A nested inline (a Span's child) is owned by the same text control as its parent.</summary>
	internal virtual void OnOwnerChanged()
	{
	}

	/// <summary>Adds the text of this inline (and its children) to <paramref name="text"/>.</summary>
	internal virtual void AppendText(StringBuilder text)
	{
	}

	internal virtual WpfD.Inline CreatePeerInline() => new WpfD.Run();

	/// <summary>Whether a change of <paramref name="dp"/> makes the text control rebuild its inlines.</summary>
	internal virtual bool RebuildsPeer(DependencyProperty dp) => !IsAccessKeyMember(dp);

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (RebuildsPeer(dp)) _owner?.Invoke();
	}
}

[Markup.ContentProperty(Name = "Text")]
public sealed partial class Run : Inline
{
	string _text = string.Empty;

	public Run()
	{
	}

	public string Text
	{
		get => _text;
		set
		{
			value ??= string.Empty;
			if (_text == value) return;
			_text = value;
			Owner?.Invoke();
		}
	}

	internal override void AppendText(StringBuilder text) => text.Append(Text);

	internal override WpfD.Inline CreatePeerInline()
	{
		var run = new WpfD.Run(Text);
		ApplyTextProperties(run);
		return run;
	}
}
