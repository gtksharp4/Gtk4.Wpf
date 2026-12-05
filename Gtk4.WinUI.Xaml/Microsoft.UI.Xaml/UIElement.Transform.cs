using System;
using System.Numerics;
using Microsoft.UI.Xaml.Hosting;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	/// <summary>
	/// The point (in pixels from the top left of the element) that <see cref="Rotation"/>, <see cref="Scale"/> and
	/// <see cref="TransformMatrix"/> pivot on. Backed by the element's visual, like in WinUI.
	/// </summary>
	public Vector3 CenterPoint
	{
		get => ElementCompositionPreview.ElementVisualOf(this).CenterPoint;
		set => ElementCompositionPreview.ElementVisualOf(this).CenterPoint = value;
	}

	/// <summary>The rotation of the element in degrees, clockwise, about <see cref="CenterPoint"/>.</summary>
	public float Rotation
	{
		get => ElementCompositionPreview.ElementVisualOf(this).RotationAngleInDegrees;
		set => ElementCompositionPreview.ElementVisualOf(this).RotationAngleInDegrees = value;
	}

	/// <summary>
	/// The axis of a 3D rotation. Stored: the engine draws in two dimensions, so the rotation is always about the
	/// z axis.
	/// </summary>
	public Vector3 RotationAxis
	{
		get => ElementCompositionPreview.ElementVisualOf(this).RotationAxis;
		set => ElementCompositionPreview.ElementVisualOf(this).RotationAxis = value;
	}

	/// <summary>The scale about <see cref="CenterPoint"/>; the z component is stored and not drawn.</summary>
	public Vector3 Scale
	{
		get => ElementCompositionPreview.ElementVisualOf(this).Scale;
		set => ElementCompositionPreview.ElementVisualOf(this).Scale = value;
	}

	/// <summary>
	/// A matrix applied before the scale and rotation; its x and y parts are drawn (the 3D parts are stored).
	/// </summary>
	public Matrix4x4 TransformMatrix
	{
		get => ElementCompositionPreview.ElementVisualOf(this).TransformMatrix;
		set => ElementCompositionPreview.ElementVisualOf(this).TransformMatrix = value;
	}

	/// <summary>
	/// Writes the engine transform when the element has a <see cref="RenderTransform"/> of its own as well as a
	/// visual transform: the render transform about its origin first, then the visual transform (which is about the
	/// top left corner). The group holds the render transform's own peer, so a later change of it still repaints.
	/// </summary>
	void ApplyComposedTransform(Wpf.Media.Transform? visualTransform)
	{
		var own = RenderTransform?.Peer;
		if (visualTransform == null || own == null)
		{
			Peer.RenderTransformOrigin = new Wpf.Point(RenderTransformOrigin.X, RenderTransformOrigin.Y);
			Peer.RenderTransform = own;
			return;
		}
		double ox = RenderTransformOrigin.X * Peer.ActualWidth, oy = RenderTransformOrigin.Y * Peer.ActualHeight;
		var v = visualTransform.Value;
		var about = Wpf.Media.Matrix.Multiply(
			Wpf.Media.Matrix.Multiply(new Wpf.Media.Matrix(1, 0, 0, 1, ox, oy), v),
			new Wpf.Media.Matrix(1, 0, 0, 1, -ox, -oy));
		var group = new Wpf.Media.TransformGroup();
		group.Children.Add(own);
		group.Children.Add(new Wpf.Media.MatrixTransform(about));
		Peer.RenderTransformOrigin = new Wpf.Point(RenderTransformOrigin.X, RenderTransformOrigin.Y);
		Peer.RenderTransform = group;
	}
}
