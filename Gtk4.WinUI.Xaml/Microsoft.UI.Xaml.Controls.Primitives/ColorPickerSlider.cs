namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The slider of a ColorPicker that sets one colour channel. Choosing <see cref="ColorChannel"/> gives the slider the
/// range of that channel (hue 0-359, the others 0-100) unless the range was set on the slider itself. The picker drives
/// the slider's value and the layer's native slider draws its own track, so the colour gradient the real slider paints
/// along the track is not drawn.
/// </summary>
public class ColorPickerSlider : Slider
{
	public ColorPickerSlider()
	{
		ApplyChannelRange();
	}

	public static DependencyProperty ColorChannelProperty { get; } = DependencyProperty.Register(
		nameof(ColorChannel), typeof(ColorPickerHsvChannel), typeof(ColorPickerSlider),
		new PropertyMetadata(ColorPickerHsvChannel.Hue));

	public ColorPickerHsvChannel ColorChannel
	{
		get => (ColorPickerHsvChannel)GetValue(ColorChannelProperty);
		set => SetValue(ColorChannelProperty, value);
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ColorChannelProperty)
			ApplyChannelRange();
	}

	double? _appliedMaximum;

	// A range the app set on the slider stays; one this method set earlier follows the channel.
	void ApplyChannelRange()
	{
		double maximum = ColorChannel == ColorPickerHsvChannel.Hue ? 359 : 100;
		if (!HasLocalValue(MaximumProperty) || Maximum == _appliedMaximum)
		{
			Maximum = maximum;
			_appliedMaximum = maximum;
		}
	}
}
