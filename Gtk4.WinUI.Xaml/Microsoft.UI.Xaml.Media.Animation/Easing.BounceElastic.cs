using System;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>A bouncing ease: the value hits its end <see cref="Bounces"/> times, each bounce lower by <see cref="Bounciness"/>.</summary>
public sealed class BounceEase : EasingFunctionBase
{
	public BounceEase()
	{
	}

	public static DependencyProperty BouncesProperty { get; } = DependencyProperty.Register(
		nameof(Bounces), typeof(int), typeof(BounceEase), new PropertyMetadata(3));

	public static DependencyProperty BouncinessProperty { get; } = DependencyProperty.Register(
		nameof(Bounciness), typeof(double), typeof(BounceEase), new PropertyMetadata(2.0));

	public int Bounces
	{
		get => (int)GetValue(BouncesProperty);
		set => SetValue(BouncesProperty, value);
	}

	public double Bounciness
	{
		get => (double)GetValue(BouncinessProperty);
		set => SetValue(BouncinessProperty, value);
	}

	internal override double EaseInCore(double t)
	{
		double bounces = Math.Max(0, Bounces);
		double bounciness = Bounciness;
		if (bounciness < 1 || Math.Abs(bounciness - 1) < 1e-9)
			bounciness = 1.001;
		double pow = Math.Pow(bounciness, bounces);
		double oneMinus = 1 - bounciness;
		double sumOfUnits = (1 - pow) / oneMinus + pow * 0.5;
		double unitAtT = t * sumOfUnits;
		double bounceAtT = Math.Log(-unitAtT * oneMinus + 1, bounciness);
		double start = Math.Floor(bounceAtT);
		double end = start + 1;
		double startTime = (1 - Math.Pow(bounciness, start)) / (oneMinus * sumOfUnits);
		double endTime = (1 - Math.Pow(bounciness, end)) / (oneMinus * sumOfUnits);
		double midPoint = (startTime + endTime) * 0.5;
		double timeRelativeToPeak = t - midPoint;
		double radius = midPoint - startTime;
		double amplitude = Math.Pow(1 / bounciness, bounces - start);
		return -amplitude / (radius * radius) * (timeRelativeToPeak - radius) * (timeRelativeToPeak + radius);
	}
}

/// <summary>A spring-like ease that oscillates <see cref="Oscillations"/> times around the end value.</summary>
public sealed class ElasticEase : EasingFunctionBase
{
	public ElasticEase()
	{
	}

	public static DependencyProperty OscillationsProperty { get; } = DependencyProperty.Register(
		nameof(Oscillations), typeof(int), typeof(ElasticEase), new PropertyMetadata(3));

	public static DependencyProperty SpringinessProperty { get; } = DependencyProperty.Register(
		nameof(Springiness), typeof(double), typeof(ElasticEase), new PropertyMetadata(3.0));

	public int Oscillations
	{
		get => (int)GetValue(OscillationsProperty);
		set => SetValue(OscillationsProperty, value);
	}

	public double Springiness
	{
		get => (double)GetValue(SpringinessProperty);
		set => SetValue(SpringinessProperty, value);
	}

	internal override double EaseInCore(double t)
	{
		double oscillations = Math.Max(0, Oscillations);
		double springiness = Math.Max(0, Springiness);
		double expo = springiness < 1e-9 ? t : (Math.Exp(springiness * t) - 1) / (Math.Exp(springiness) - 1);
		return expo * Math.Sin((Math.PI * 2 * oscillations + Math.PI * 0.5) * t);
	}
}
