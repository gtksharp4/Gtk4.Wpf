namespace Microsoft.UI.Xaml.Controls.Primitives;

public partial class ButtonBase
{
	/// <summary>A command that cannot execute disables the button; the engine peer holds that coerced state.</summary>
	internal override bool EffectiveEnabled => base.EffectiveEnabled && (Command == null || Peer.IsEnabled);
}
