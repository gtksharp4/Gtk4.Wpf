namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>
/// An annotation of a peer (a comment, a spelling error) that points at the peer carrying the annotation's
/// content; what <see cref="AutomationPeer.GetAnnotationsCore"/> returns.
/// </summary>
public sealed class AutomationPeerAnnotation : DependencyObject
{
	public AutomationPeerAnnotation()
	{
	}

	public AutomationPeerAnnotation(AnnotationType type)
	{
		Type = type;
	}

	public AutomationPeerAnnotation(AnnotationType type, AutomationPeer peer)
	{
		Type = type;
		Peer = peer;
	}

	public static DependencyProperty PeerProperty { get; } = DependencyProperty.Register(
		nameof(Peer), typeof(AutomationPeer), typeof(AutomationPeerAnnotation), new PropertyMetadata(null!));

	public static DependencyProperty TypeProperty { get; } = DependencyProperty.Register(
		nameof(Type), typeof(AnnotationType), typeof(AutomationPeerAnnotation),
		new PropertyMetadata(AnnotationType.Unknown));

	public AutomationPeer Peer
	{
		get => (AutomationPeer)GetValue(PeerProperty);
		set => SetValue(PeerProperty, value);
	}

	public AnnotationType Type
	{
		get => (AnnotationType)GetValue(TypeProperty);
		set => SetValue(TypeProperty, value);
	}
}
