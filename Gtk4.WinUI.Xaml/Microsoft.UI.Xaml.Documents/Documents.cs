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

	internal virtual WpfD.Inline CreatePeerInline() => new WpfD.Run();

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue) =>
		_owner?.Invoke();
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
			Owner?.Invoke();
		}
	}

	internal override WpfD.Inline CreatePeerInline()
	{
		var run = new WpfD.Run(Text);
		ApplyTextProperties(run);
		return run;
	}
}
