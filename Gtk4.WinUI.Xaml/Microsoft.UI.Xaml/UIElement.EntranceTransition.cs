using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media.Animation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	bool _entranceHooked;

	/// <summary>
	/// A change of Shadow or Transitions: the shadow is redrawn, and an element that is not in a loaded tree yet
	/// plays its <see cref="EntranceThemeTransition"/> once it loads.
	/// </summary>
	void OnVisualEffectPropertyChanged(DependencyProperty dp, object? newValue)
	{
		if (dp == TransitionsProperty)
			ThemeTransitionPlayer.OnElementTransitionsChanged(this);
		if (dp == ShadowProperty)
		{
			UpdateThemeShadow();
		}
		else if (dp == TransitionsProperty && newValue is TransitionCollection && !_entranceHooked && !Peer.IsLoaded)
		{
			_entranceHooked = true;
			Wpf.RoutedEventHandler? onLoaded = null;
			onLoaded = (s, e) =>
			{
				Peer.Loaded -= onLoaded;
				_entranceHooked = false;
				PlayEntranceTransitions();
			};
			Peer.Loaded += onLoaded;
		}
	}

	/// <summary>
	/// Slides the element in from the offsets of each <see cref="EntranceThemeTransition"/> (default 0, 140) to its
	/// place while it fades in, over 0.4 s.
	/// </summary>
	void PlayEntranceTransitions()
	{
		ThemeTransitionPlayer.PlayElementEnter(this, Transitions);
		if (Transitions == null)
			return;
		foreach (var transition in Transitions)
		{
			if (transition is not EntranceThemeTransition entrance)
				continue;
			var visual = ElementCompositionPreview.ElementVisualOf(this);
			var compositor = visual.Compositor;
			var slide = compositor.CreateVector3KeyFrameAnimation();
			var rest = Translation;
			slide.InsertKeyFrame(0f, rest + new Vector3((float)entrance.FromHorizontalOffset,
				(float)entrance.FromVerticalOffset, 0));
			slide.InsertKeyFrame(1f, rest,
				compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1f)));
			slide.Duration = TimeSpan.FromMilliseconds(400);
			visual.StartAnimation("Translation", slide);
			var fade = compositor.CreateScalarKeyFrameAnimation();
			fade.InsertKeyFrame(0f, 0f);
			fade.InsertKeyFrame(1f, (float)Opacity);
			fade.Duration = TimeSpan.FromMilliseconds(400);
			visual.StartAnimation("Opacity", fade);
		}
	}
}
