namespace Microsoft.UI.Xaml.Media;

/// <summary>The base of the shadows an element can cast through <see cref="UIElement.Shadow"/>.</summary>
public class Shadow : DependencyObject
{
	protected Shadow()
	{
	}
}

/// <summary>
/// The shadow of the system theme: the element casts a soft shadow whose size follows its depth, the z component
/// of <see cref="UIElement.Translation"/> (no depth, no shadow). Fallback: the engine draws it as a drop shadow of
/// the element's own pixels (black at 25% opacity, blur radius half the depth, offset an eighth of the depth,
/// downward), around the element and not onto <see cref="Receivers"/>; receivers are kept and have no effect on
/// the drawing.
/// </summary>
public class ThemeShadow : Shadow
{
	public ThemeShadow()
	{
		Receivers = new UIElementWeakCollection();
	}

	public UIElementWeakCollection Receivers { get; }
}
