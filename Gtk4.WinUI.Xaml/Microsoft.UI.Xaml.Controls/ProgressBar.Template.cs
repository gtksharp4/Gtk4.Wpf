using WpfThreading = System.Windows.Threading;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The indicator of the templated ProgressBar: the determinate indicator is as wide as the value's share of the bar,
/// the indeterminate one is a segment that sweeps across it (a single segment, where the real bar draws two).
/// </summary>
public partial class ProgressBar
{
	const double SweepStep = 0.011;
	const double SegmentShare = 0.4;

	FrameworkElement? _barRoot;
	Border? _determinateIndicator;
	Border? _indeterminateIndicator;
	WpfThreading.DispatcherTimer? _sweep;
	double _phase;

	protected override void OnApplyTemplate()
	{
		_barRoot = TemplateRoot;
		_determinateIndicator = GetTemplateChild("DeterminateProgressBarIndicator") as Border;
		_indeterminateIndicator = GetTemplateChild("IndeterminateProgressBarIndicator") as Border;
		UpdateIndicator();
	}

	/// <summary>Whether the sweep of an indeterminate bar is running (tests read it).</summary>
	internal bool IsSweeping => _sweep?.IsEnabled == true;

	void UpdateIndicator()
	{
		UpdateTemplateSettings();
		if (_barRoot == null || _determinateIndicator == null || _indeterminateIndicator == null)
			return;
		double width = ActualWidth;
		bool indeterminate = IsIndeterminate;
		_determinateIndicator.Visibility = indeterminate ? Visibility.Collapsed : Visibility.Visible;
		_indeterminateIndicator.Visibility = indeterminate ? Visibility.Visible : Visibility.Collapsed;
		double range = Maximum - Minimum;
		double fraction = range <= 0 ? 0 : global::System.Math.Max(0, global::System.Math.Min(1, (Value - Minimum) / range));
		_determinateIndicator.Width = width * fraction;
		_indeterminateIndicator.Width = width * SegmentShare;
		if (indeterminate && width > 0)
			StartSweep();
		else
			StopSweep();
	}

	void StartSweep()
	{
		if (_sweep == null)
		{
			_sweep = new WpfThreading.DispatcherTimer { Interval = global::System.TimeSpan.FromMilliseconds(16) };
			_sweep.Tick += (s, e) => Sweep();
			Unloaded += (s, e) => StopSweep();
		}
		if (!_sweep.IsEnabled)
			_sweep.Start();
	}

	void StopSweep() => _sweep?.Stop();

	void Sweep()
	{
		if (_barRoot == null || _indeterminateIndicator == null)
			return;
		_phase += SweepStep;
		if (_phase > 1 + SegmentShare)
			_phase = 0;
		_indeterminateIndicator.Margin = new Thickness((_phase - SegmentShare) * ActualWidth, 0, 0, 0);
	}
}
