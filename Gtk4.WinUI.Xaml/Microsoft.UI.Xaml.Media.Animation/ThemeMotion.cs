using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>What one theme effect asks of its target at one moment: opacity factor, translation in pixels, scale factor.</summary>
struct ThemeValues
{
	public double Opacity;
	public Vector2 Translate;
	public Vector2 Scale;

	public static ThemeValues Identity => new ThemeValues { Opacity = 1, Scale = Vector2.One };
}

/// <summary>
/// The Fluent motion curves and durations the theme animations and theme transitions of the layer use. Microsoft does
/// not publish the exact curves of every theme animation; these are the Fluent decelerate / accelerate curves and
/// round durations, so the motion has the shape and length of WinUI's without being a measured copy.
/// </summary>
static class ThemeCurves
{
	public static readonly KeySpline Decelerate = Curve(0.1, 0.9, 0.2, 1);

	public static readonly KeySpline Accelerate = Curve(0.7, 0, 1, 0.5);

	public static readonly KeySpline Linear = Curve(0, 0, 1, 1);

	static KeySpline Curve(double x1, double y1, double x2, double y2) => new KeySpline
	{
		ControlPoint1 = new global::Windows.Foundation.Point(x1, y1),
		ControlPoint2 = new global::Windows.Foundation.Point(x2, y2),
	};

	public static TimeSpan Ms(double milliseconds) => TimeSpan.FromMilliseconds(milliseconds);
}

/// <summary>
/// One theme animation (or transition) acting on one element: it samples <see cref="ThemeValues"/> from the progress of
/// its source timeline and hands them to the element's <see cref="ThemeMotion"/>, which mixes the effects running on
/// the element. <see cref="Clear"/> takes the effect away again.
/// </summary>
sealed class ThemeEffect
{
	readonly Func<double, ThemeValues> _sample;

	public ThemeEffect(Timeline source, UIElement target, Func<double, ThemeValues> sample)
	{
		Source = source;
		Target = target;
		_sample = sample;
	}

	public Timeline Source { get; }

	public UIElement Target { get; }

	/// <summary>Applies the effect at the time of the storyboard it runs in.</summary>
	public void Apply(TimeSpan storyboardTime)
	{
		var position = Source.Map(storyboardTime);
		if (position.IsBefore || (position.IsDone && Source.FillBehavior == FillBehavior.Stop))
		{
			Clear();
			return;
		}
		var duration = Source.IterationDuration;
		double t = duration <= TimeSpan.Zero ? 1
			: Math.Max(0, Math.Min(1, position.Local.TotalSeconds / duration.TotalSeconds));
		ThemeMotion.Put(this, _sample(t));
	}

	public void Clear() => ThemeMotion.Remove(this);
}

/// <summary>
/// Mixes the theme effects running on one element. Translation and Scale of the element (its composition visual) are
/// restored to what they were when the first effect started, once the last one is cleared; opacity is written as an
/// overlay on <see cref="UIElement.OpacityProperty"/>, so the element's own value is untouched. Effects add their
/// translations and multiply their scales and opacities. A scale is applied about the centre of the element.
/// </summary>
sealed class ThemeMotion
{
	static readonly ConditionalWeakTable<UIElement, ThemeMotion> _all = new ConditionalWeakTable<UIElement, ThemeMotion>();

	readonly UIElement _target;
	readonly Dictionary<ThemeEffect, ThemeValues> _active = new Dictionary<ThemeEffect, ThemeValues>();
	Vector3 _restTranslation;
	Vector3 _restScale;
	Vector3 _restCenter;
	bool _scaled;

	ThemeMotion(UIElement target)
	{
		_target = target;
	}

	public static void Put(ThemeEffect effect, ThemeValues values) =>
		_all.GetValue(effect.Target, t => new ThemeMotion(t)).Add(effect, values);

	public static void Remove(ThemeEffect effect)
	{
		if (_all.TryGetValue(effect.Target, out var motion))
			motion.Drop(effect);
	}

	/// <summary>Whether any effect is running on the element.</summary>
	public static bool IsActive(UIElement element) => _all.TryGetValue(element, out var m) && m._active.Count > 0;

	void Add(ThemeEffect effect, ThemeValues values)
	{
		if (_active.Count == 0)
		{
			_restTranslation = _target.Translation;
			_restScale = _target.Scale;
			_restCenter = _target.CenterPoint;
			_scaled = false;
		}
		_active[effect] = values;
		Apply();
	}

	void Drop(ThemeEffect effect)
	{
		if (!_active.Remove(effect))
			return;
		if (_active.Count == 0)
			Restore();
		else
			Apply();
	}

	void Apply()
	{
		var translate = Vector2.Zero;
		var scale = Vector2.One;
		double opacity = 1;
		foreach (var v in _active.Values)
		{
			translate += v.Translate;
			scale *= v.Scale;
			opacity *= v.Opacity;
		}
		_target.Translation = _restTranslation + new Vector3(translate, 0);
		if (scale != Vector2.One || _scaled)
		{
			if (scale != Vector2.One && !_scaled)
			{
				_scaled = true;
				double w = (_target as FrameworkElement)?.ActualWidth ?? 0;
				double h = (_target as FrameworkElement)?.ActualHeight ?? 0;
				_target.CenterPoint = new Vector3((float)(w / 2), (float)(h / 2), 0);
			}
			_target.Scale = new Vector3(_restScale.X * scale.X, _restScale.Y * scale.Y, _restScale.Z);
		}
		if (opacity < 1 - 1e-9)
			_target.SetOverlayValue(UIElement.OpacityProperty, this, (double)_target.GetBaseValue(UIElement.OpacityProperty)! * opacity);
		else
			_target.ClearOverlayValue(UIElement.OpacityProperty, this);
	}

	void Restore()
	{
		_target.Translation = _restTranslation;
		if (_scaled)
		{
			_target.Scale = _restScale;
			_target.CenterPoint = _restCenter;
			_scaled = false;
		}
		_target.ClearOverlayValue(UIElement.OpacityProperty, this);
	}
}
