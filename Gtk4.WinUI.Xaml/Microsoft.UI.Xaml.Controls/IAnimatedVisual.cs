using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>How an <see cref="AnimatedVisualPlayer"/> trades latency for memory; stored, the layer has one path.</summary>
public enum PlayerAnimationOptimization
{
	Latency = 0,
	Resources = 1,
}

/// <summary>
/// An animated composition tree: <see cref="RootVisual"/> is drawn by the player and its animations are driven by
/// the scalar "Progress" property of <c>RootVisual.Properties</c> (the player inserts it, at 0, when the visual has
/// none).
/// </summary>
public interface IAnimatedVisual : IDisposable
{
	TimeSpan Duration { get; }

	Visual RootVisual { get; }

	Vector2 Size { get; }
}

public interface IAnimatedVisual2 : IAnimatedVisual, IDisposable
{
	void CreateAnimations();

	void DestroyAnimations();
}

public interface IAnimatedVisualSource
{
	IAnimatedVisual TryCreateAnimatedVisual(Compositor compositor, out object diagnostics);
}

public interface IAnimatedVisualSource2 : IAnimatedVisualSource
{
	IReadOnlyDictionary<string, double> Markers { get; }

	void SetColorProperty(string propertyName, Color value);
}
