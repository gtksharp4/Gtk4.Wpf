using System;
using System.Collections.Generic;
using Microsoft.UI.Input;
using Windows.Foundation;
using Windows.System;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Input;

public delegate void PointerEventHandler(object sender, PointerRoutedEventArgs e);

public sealed class PointerRoutedEventArgs : RoutedEventArgs
{
	static uint _frame;

	readonly PointerUpdateKind _kind;
	readonly int _wheelDelta;

	internal PointerRoutedEventArgs(WpfInput.MouseEventArgs source, UIElement original, PointerUpdateKind kind, int wheel)
	{
		Source = source;
		OriginalSource = original;
		_kind = kind;
		_wheelDelta = wheel;
	}

	public bool Handled { get; set; }

	/// <summary>False: the layer raises pointer events from real input only, never generated ones.</summary>
	public bool IsGenerated => false;

	public VirtualKeyModifiers KeyModifiers => KeyMap.ToModifiers(WpfInput.Keyboard.Modifiers);

	public Pointer Pointer => Pointer.Mouse;

	internal WpfInput.MouseEventArgs Source { get; }

	/// <summary>The pointer position relative to <paramref name="relativeTo"/>, or to the window when it is null.</summary>
	public PointerPoint GetCurrentPoint(UIElement relativeTo)
	{
		Wpf.Point p;
		try
		{
			p = Source.GetPosition(relativeTo?.Peer);
		}
		catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
		{
			p = default;
		}
		var properties = new PointerPointProperties(Source, _kind, _wheelDelta);
		return new PointerPoint(new Point(p.X, p.Y), properties, Pointer.IsInContact, ++_frame);
	}

	public IList<PointerPoint> GetIntermediatePoints(UIElement relativeTo) =>
		new List<PointerPoint> { GetCurrentPoint(relativeTo) };
}
