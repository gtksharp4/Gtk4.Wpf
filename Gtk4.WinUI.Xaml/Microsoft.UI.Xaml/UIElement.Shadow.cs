using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using WpfEffects = System.Windows.Media.Effects;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	WpfEffects.DropShadowEffect? _themeShadowEffect;
	float _themeShadowDepth;

	public static DependencyProperty ShadowProperty { get; } = DependencyProperty.Register(
		nameof(Shadow), typeof(Shadow), typeof(UIElement), new PropertyMetadata(null!));

	/// <summary>The shadow the element casts; <see cref="ThemeShadow"/> is the one drawn.</summary>
	public Shadow Shadow
	{
		get => (Shadow)GetValue(ShadowProperty);
		set => SetValue(ShadowProperty, value);
	}

	/// <summary>Draws or removes the theme shadow of the element: its size follows the z of the translation.</summary>
	internal void UpdateThemeShadow()
	{
		float depth = Shadow is ThemeShadow ? ElementCompositionPreview.ElementVisualOf(this).Translation.Z : 0;
		if (depth <= 0)
		{
			if (_themeShadowEffect != null && ReferenceEquals(Peer.Effect, _themeShadowEffect))
				Peer.Effect = null;
			_themeShadowEffect = null;
			return;
		}
		if (_themeShadowEffect != null && ReferenceEquals(Peer.Effect, _themeShadowEffect))
		{
			if (_themeShadowDepth != depth)
			{
				_themeShadowEffect.BlurRadius = depth / 2;
				_themeShadowEffect.ShadowDepth = depth / 8;
			}
			_themeShadowDepth = depth;
			return;
		}
		_themeShadowDepth = depth;
		_themeShadowEffect = new WpfEffects.DropShadowEffect
		{
			Color = global::System.Windows.Media.Colors.Black,
			Opacity = 0.25,
			BlurRadius = depth / 2,
			ShadowDepth = depth / 8,
			Direction = 270,
		};
		Peer.Effect = _themeShadowEffect;
	}
}
