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
	public Run()
	{
	}

	public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
		nameof(Text), typeof(string), typeof(Run), new PropertyMetadata(string.Empty));

	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}

	internal override WpfD.Inline CreatePeerInline() => new WpfD.Run(Text);

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == TextProperty)
			Owner?.SyncFromInlines();
	}
}
