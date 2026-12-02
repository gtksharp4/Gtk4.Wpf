using System;
using System.Text;
using Microsoft.UI.Xaml.Controls;
using Wpf = System.Windows;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml.Documents;

public class TextElement : DependencyObject
{
	internal TextElement()
	{
	}
}

public class Inline : TextElement
{
	internal Inline()
	{
	}

	internal TextBlock? Owner { get; set; }

	internal virtual WpfD.Inline CreatePeerInline() => new WpfD.Run();
}

[Markup.ContentProperty(Name = "Text")]
public sealed class Run : Inline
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
			Owner?.SyncFromInlines();
		}
	}

	internal override WpfD.Inline CreatePeerInline() => new WpfD.Run(Text);
}
