namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>
/// The action that starts <see cref="Storyboard"/> from an <see cref="EventTrigger"/>. The names the storyboard targets
/// are looked up from the top of the element's tree, so a trigger on a panel can animate any named element of the page.
/// </summary>
[Markup.ContentProperty(Name = "Storyboard")]
public sealed class BeginStoryboard : TriggerAction
{
	public BeginStoryboard()
	{
	}

	public static DependencyProperty StoryboardProperty { get; } = DependencyProperty.Register(
		nameof(Storyboard), typeof(Storyboard), typeof(BeginStoryboard), new PropertyMetadata(null!));

	public Storyboard Storyboard
	{
		get => (Storyboard)GetValue(StoryboardProperty);
		set => SetValue(StoryboardProperty, value);
	}

	internal override void Invoke(FrameworkElement element)
	{
		var storyboard = Storyboard;
		if (storyboard == null)
			return;
		if (storyboard.NameScopeRoot == null)
		{
			var root = element;
			while (root.ParentCore is FrameworkElement parent)
				root = parent;
			storyboard.NameScopeRoot = root;
		}
		storyboard.Begin();
	}
}
