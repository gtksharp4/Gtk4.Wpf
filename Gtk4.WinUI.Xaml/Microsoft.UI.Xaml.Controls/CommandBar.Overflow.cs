using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The style of the overflow presenter of a CommandBar.</summary>
public partial class CommandBar
{
	public static DependencyProperty CommandBarOverflowPresenterStyleProperty { get; } = DependencyProperty.Register(
		nameof(CommandBarOverflowPresenterStyle), typeof(Style), typeof(CommandBar), new PropertyMetadata(null!));

	/// <summary>The style of the <see cref="CommandBarOverflowPresenter"/> that shows the secondary commands.</summary>
	public Style CommandBarOverflowPresenterStyle
	{
		get => (Style)GetValue(CommandBarOverflowPresenterStyleProperty);
		set => SetValue(CommandBarOverflowPresenterStyleProperty, value);
	}
}
