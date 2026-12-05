using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Controls;

public partial class Panel
{
	/// <summary>The transitions of the children when they enter, leave or move; stored only.</summary>
	public TransitionCollection ChildrenTransitions { get; set; } = null!;
}

public partial class ItemsControl
{
	/// <summary>The transitions of the item containers; stored only.</summary>
	public TransitionCollection ItemContainerTransitions { get; set; } = null!;
}

// Dependency properties, as in WinUI: control templates bind them with {TemplateBinding ContentTransitions}.
public partial class ContentPresenter
{
	public static DependencyProperty ContentTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(ContentTransitions), typeof(TransitionCollection), typeof(ContentPresenter), new PropertyMetadata(null!));

	/// <summary>The transitions of the content when it changes; stored only.</summary>
	public TransitionCollection ContentTransitions
	{
		get => (TransitionCollection)GetValue(ContentTransitionsProperty);
		set => SetValue(ContentTransitionsProperty, value);
	}
}

public partial class ContentControl
{
	public static DependencyProperty ContentTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(ContentTransitions), typeof(TransitionCollection), typeof(ContentControl), new PropertyMetadata(null!));

	/// <summary>The transitions of the content when it changes; stored only.</summary>
	public TransitionCollection ContentTransitions
	{
		get => (TransitionCollection)GetValue(ContentTransitionsProperty);
		set => SetValue(ContentTransitionsProperty, value);
	}
}
