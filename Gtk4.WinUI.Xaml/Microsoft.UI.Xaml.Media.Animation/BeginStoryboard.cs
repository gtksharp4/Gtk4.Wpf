namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>
/// The action that starts <see cref="Storyboard"/> from an <see cref="EventTrigger"/>. The names the storyboard targets
/// are looked up from the element holding the trigger, then each ancestor in turn, so the nearest scope wins.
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
		storyboard.NameScopeStart = element;
		storyboard.Begin();
	}
}
