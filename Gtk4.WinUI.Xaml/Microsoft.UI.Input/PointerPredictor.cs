using System;
using Microsoft.UI.Xaml;

namespace Microsoft.UI.Input;

/// <summary>
/// Predicts where a pointer goes next. The layer has no prediction: <see cref="GetPredictedPoints"/> always returns
/// an empty array, the answer of a predictor that has too few samples. <see cref="PredictionTime"/> is stored and has
/// no effect.
/// </summary>
public sealed class PointerPredictor : IDisposable
{
	PointerPredictor()
	{
	}

	public TimeSpan PredictionTime { get; set; } = TimeSpan.FromMilliseconds(15);

	public static PointerPredictor CreateForInputPointerSource(InputPointerSource inputPointerSource)
	{
		if (inputPointerSource == null)
			throw new ArgumentNullException(nameof(inputPointerSource));
		return new PointerPredictor();
	}

	public PointerPoint[] GetPredictedPoints(PointerPoint point)
	{
		if (point == null)
			throw new ArgumentNullException(nameof(point));
		return Array.Empty<PointerPoint>();
	}

	public void Dispose()
	{
	}
}
