using Microsoft.UI.Xaml.Controls.Primitives;
using UiColor = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A ColorPicker with a template of its own drives the parts it finds: "ColorSpectrum" (a <see cref="ColorSpectrum"/>),
/// "ThirdDimensionSlider" and "AlphaSlider" (<see cref="ColorPickerSlider"/>s). The spectrum shows the picker's colour,
/// components, shape and ranges and a pick in it sets the picker's colour; the sliders carry the third component and
/// the alpha. The other parts of the stock template (text boxes, preview) are not driven.
/// </summary>
public partial class ColorPicker
{
	ColorSpectrum? _partSpectrum;
	ColorPickerSlider? _partThird;
	ColorPickerSlider? _partAlpha;
	bool _syncingParts;

	protected override void OnApplyTemplate()
	{
		base.OnApplyTemplate();
		Detach();
		_partSpectrum = GetTemplateChild("ColorSpectrum") as ColorSpectrum;
		_partThird = GetTemplateChild("ThirdDimensionSlider") as ColorPickerSlider;
		_partAlpha = GetTemplateChild("AlphaSlider") as ColorPickerSlider;
		if (_partSpectrum != null)
			_partSpectrum.ColorChanged += OnPartSpectrumChanged;
		if (_partThird != null)
			_partThird.ValueChanged += OnPartThirdChanged;
		if (_partAlpha != null)
			_partAlpha.ValueChanged += OnPartAlphaChanged;
		SyncTemplateParts();
	}

	void Detach()
	{
		if (_partSpectrum != null)
			_partSpectrum.ColorChanged -= OnPartSpectrumChanged;
		if (_partThird != null)
			_partThird.ValueChanged -= OnPartThirdChanged;
		if (_partAlpha != null)
			_partAlpha.ValueChanged -= OnPartAlphaChanged;
		_partSpectrum = null;
		_partThird = null;
		_partAlpha = null;
	}

	void OnPartSpectrumChanged(ColorSpectrum sender, ColorChangedEventArgs e)
	{
		if (_syncingParts)
			return;
		var c = e.NewColor;
		Color = UiColor.FromArgb(IsAlphaEnabled ? (byte)_a : (byte)255, c.R, c.G, c.B);
	}

	void OnPartThirdChanged(object sender, RangeBaseValueChangedEventArgs e)
	{
		if (!_syncingParts)
			SetComponent(Components.Third, e.NewValue);
	}

	void OnPartAlphaChanged(object sender, RangeBaseValueChangedEventArgs e)
	{
		if (!_syncingParts)
			SetAlpha(global::System.Math.Round(e.NewValue / 100 * 255));
	}

	void SyncTemplateParts()
	{
		if (_partSpectrum == null && _partThird == null && _partAlpha == null)
			return;
		_syncingParts = true;
		try
		{
			var map = Mapping();
			if (_partSpectrum != null)
			{
				_partSpectrum.Components = ColorSpectrumComponents;
				_partSpectrum.Shape = ColorSpectrumShape;
				_partSpectrum.MinHue = MinHue;
				_partSpectrum.MaxHue = MaxHue;
				_partSpectrum.MinSaturation = MinSaturation;
				_partSpectrum.MaxSaturation = MaxSaturation;
				_partSpectrum.MinValue = MinValue;
				_partSpectrum.MaxValue = MaxValue;
				_partSpectrum.Color = global::Windows.UI.Color.FromArgb(
					(byte)_a, Color.R, Color.G, Color.B);
			}
			if (_partThird != null)
			{
				var (min, max) = RangeOf(map.Third);
				_partThird.ColorChannel = map.Third == 0 ? ColorPickerHsvChannel.Hue
					: map.Third == 1 ? ColorPickerHsvChannel.Saturation : ColorPickerHsvChannel.Value;
				_partThird.Minimum = min;
				_partThird.Maximum = max;
				_partThird.Value = global::System.Math.Max(min, global::System.Math.Min(max, Get(map.Third)));
			}
			if (_partAlpha != null)
			{
				_partAlpha.ColorChannel = ColorPickerHsvChannel.Alpha;
				_partAlpha.Minimum = 0;
				_partAlpha.Maximum = 100;
				_partAlpha.Value = global::System.Math.Round(_a / 255 * 100);
			}
		}
		finally
		{
			_syncingParts = false;
		}
	}
}
