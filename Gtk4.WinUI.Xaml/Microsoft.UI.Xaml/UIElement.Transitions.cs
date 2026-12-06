using System;
using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	OpacityTween? _opacityTween;

	public static DependencyProperty TransitionsProperty { get; } = DependencyProperty.Register(
		nameof(Transitions), typeof(TransitionCollection), typeof(UIElement), new PropertyMetadata(null!));

	/// <summary>The theme transitions of the element; stored only (see <see cref="RepositionThemeTransition"/>).</summary>
	public TransitionCollection Transitions
	{
		get => (TransitionCollection)GetValue(TransitionsProperty);
		set => SetValue(TransitionsProperty, value);
	}

	/// <summary>
	/// Animates the drawn opacity from the old to the new value when <see cref="Opacity"/> changes in code, over the
	/// duration; <see cref="Opacity"/> itself reports the new value at once. Null (the default) applies it at once.
	/// </summary>
	public ScalarTransition OpacityTransition { get; set; } = null!;

	/// <summary>Stored only: the element has no Rotation here.</summary>
	public ScalarTransition RotationTransition { get; set; } = null!;

	/// <summary>Stored only: the element has no Scale here.</summary>
	public Vector3Transition ScaleTransition { get; set; } = null!;

	/// <summary>Stored only: changes of Translation are not animated.</summary>
	public Vector3Transition TranslationTransition { get; set; } = null!;

	/// <summary>Runs the transitions a change of a value asks for (called from OnPropertyChangedCore).</summary>
	void OnTransitionPropertyChanged(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp != OpacityProperty || newValue is not double target)
			return;
		double from = _opacityTween?.Shown ?? (oldValue is double old ? old : target);
		_opacityTween?.Cancel();
		_opacityTween = null;
		if (TryGetOverlay(OpacityProperty, out _))
			return;
		var transition = OpacityTransition;
		if (transition == null || transition.Duration <= TimeSpan.Zero || from == target)
			return;
		var tween = new OpacityTween(Peer, from, target, transition.Duration, () =>
		{
			if (_opacityTween != null && _opacityTween.Finished)
				_opacityTween = null;
		});
		_opacityTween = tween;
		tween.Start();
	}

	/// <summary>Drives the opacity of an element peer from one value to another with a storyboard.</summary>
	sealed class OpacityTween : DependencyObject
	{
		static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
			"Value", typeof(double), typeof(OpacityTween), new PropertyMetadata(0.0));

		readonly global::System.Windows.FrameworkElement _peer;
		readonly Storyboard _board = new Storyboard();
		readonly double _target;
		readonly Action _done;
		bool _active;

		public OpacityTween(
			global::System.Windows.FrameworkElement peer, double from, double target, TimeSpan duration, Action done)
		{
			_peer = peer;
			_target = target;
			_done = done;
			Shown = from;
			var animation = new DoubleAnimation { From = from, To = target, Duration = new Duration(duration) };
			Storyboard.SetDirectTarget(animation, PropertyPathResolver.ForProperty(this, ValueProperty));
			_board.Children.Add(animation);
			_board.Completed += (s, e) =>
			{
				if (!_active)
					return;
				Finish();
			};
		}

		public double Shown { get; private set; }

		public bool Finished { get; private set; }

		public void Start()
		{
			_active = true;
			_board.Begin();
		}

		public void Cancel()
		{
			_active = false;
			_board.Stop();
		}

		void Finish()
		{
			_active = false;
			Finished = true;
			_peer.Opacity = _target;
			_board.Stop();
			_done();
		}

		internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
		{
			if (!_active || dp != ValueProperty || newValue is not double value)
				return;
			Shown = value;
			_peer.Opacity = value;
		}
	}
}
