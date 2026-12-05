using System;
using Windows.Foundation;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Data for <see cref="TextBlock.IsTextTrimmedChanged"/>.</summary>
public sealed class IsTextTrimmedChangedEventArgs
{
	internal IsTextTrimmedChangedEventArgs()
	{
	}
}

public sealed partial class TextBlock
{
	TypedEventHandler<TextBlock, IsTextTrimmedChangedEventArgs>? _isTextTrimmedChanged;

	public static DependencyProperty IsTextTrimmedProperty { get; } = DependencyProperty.Register(
		nameof(IsTextTrimmed), typeof(bool), typeof(TextBlock), new PropertyMetadata(false));

	/// <summary>
	/// True while <see cref="TextTrimming"/> cuts the text with an ellipsis at the current size, as the GTK label
	/// reports it after layout. False before the first layout, and for wrapping text (GTK ellipsizes a wrapping
	/// label only under a line limit, which the layer does not set).
	/// </summary>
	public bool IsTextTrimmed => (bool)GetValue(IsTextTrimmedProperty);

	public event TypedEventHandler<TextBlock, IsTextTrimmedChangedEventArgs> IsTextTrimmedChanged
	{
		add => _isTextTrimmedChanged += value;
		remove => _isTextTrimmedChanged -= value;
	}

	void InitTrimmed()
	{
		((WpfC.TextBlock)Peer).IsTrimmedChanged += (s, e) =>
		{
			SetValue(IsTextTrimmedProperty, ((WpfC.TextBlock)Peer).IsTrimmed);
			_isTextTrimmedChanged?.Invoke(this, new IsTextTrimmedChangedEventArgs());
		};
	}
}
