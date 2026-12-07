using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Controls;

public partial class Panel
{
	public static DependencyProperty ChildrenTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(ChildrenTransitions), typeof(TransitionCollection), typeof(Panel), new PropertyMetadata(null!));

	/// <summary>The theme transitions of the children when they enter, leave or move.</summary>
	public TransitionCollection ChildrenTransitions
	{
		get => (TransitionCollection)GetValue(ChildrenTransitionsProperty);
		set => SetValue(ChildrenTransitionsProperty, value);
	}
}

public partial class ItemsControl
{
	public static DependencyProperty ItemContainerTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(ItemContainerTransitions), typeof(TransitionCollection), typeof(ItemsControl),
		new PropertyMetadata(null!));

	/// <summary>The theme transitions of the item containers: they play like <c>Panel.ChildrenTransitions</c> of the items panel.</summary>
	public TransitionCollection ItemContainerTransitions
	{
		get => (TransitionCollection)GetValue(ItemContainerTransitionsProperty);
		set => SetValue(ItemContainerTransitionsProperty, value);
	}
}

// Dependency properties, as in WinUI: control templates bind them with {TemplateBinding ContentTransitions}.
public partial class ContentPresenter
{
	public static DependencyProperty ContentTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(ContentTransitions), typeof(TransitionCollection), typeof(ContentPresenter), new PropertyMetadata(null!));

	/// <summary>The theme transitions played for the content element when the content changes.</summary>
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

	/// <summary>The theme transitions played for the content element when the content changes.</summary>
	public TransitionCollection ContentTransitions
	{
		get => (TransitionCollection)GetValue(ContentTransitionsProperty);
		set => SetValue(ContentTransitionsProperty, value);
	}
}
