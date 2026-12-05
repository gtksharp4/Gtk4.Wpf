using System;

namespace Microsoft.UI.Composition;

public enum AnimationControllerProgressBehavior
{
	Default = 0,
	IncludesDelayTime = 1,
}

public enum AnimationDelayBehavior
{
	SetInitialValueAfterDelay = 0,
	SetInitialValueBeforeDelay = 1,
}

public enum AnimationDirection
{
	Normal = 0,
	Reverse = 1,
	Alternate = 2,
	AlternateReverse = 3,
}

public enum AnimationIterationBehavior
{
	Count = 0,
	Forever = 1,
}

public enum AnimationStopBehavior
{
	LeaveCurrentValue = 0,
	SetToInitialValue = 1,
	SetToFinalValue = 2,
}

public enum CompositionBackfaceVisibility
{
	Inherit = 0,
	Visible = 1,
	Hidden = 2,
}

[Flags]
public enum CompositionBatchTypes
{
	None = 0,
	Animation = 1,
	Effect = 2,
	InfiniteAnimation = 4,
	AllAnimations = 5,
}

public enum CompositionBorderMode
{
	Inherit = 0,
	Soft = 1,
	Hard = 2,
}

public enum CompositionBitmapInterpolationMode
{
	NearestNeighbor = 0,
	Linear = 1,
	MagLinearMinLinearMipLinear = 2,
	MagLinearMinLinearMipNearest = 3,
	MagLinearMinNearestMipLinear = 4,
	MagLinearMinNearestMipNearest = 5,
	MagNearestMinLinearMipLinear = 6,
	MagNearestMinLinearMipNearest = 7,
	MagNearestMinNearestMipLinear = 8,
	MagNearestMinNearestMipNearest = 9,
}

public enum CompositionColorSpace
{
	Auto = 0,
	Hsl = 1,
	Rgb = 2,
	HslLinear = 3,
	RgbLinear = 4,
}

public enum CompositionCompositeMode
{
	Inherit = 0,
	SourceOver = 1,
	DestinationInvert = 2,
	MinBlend = 3,
}

public enum CompositionEasingFunctionMode
{
	In = 0,
	Out = 1,
	InOut = 2,
}

public enum CompositionGetValueStatus
{
	Succeeded = 0,
	TypeMismatch = 1,
	NotFound = 2,
}

public enum CompositionGradientExtendMode
{
	Clamp = 0,
	Wrap = 1,
	Mirror = 2,
}

public enum CompositionMappingMode
{
	Absolute = 0,
	Relative = 1,
}

public enum CompositionStretch
{
	None = 0,
	Fill = 1,
	Uniform = 2,
	UniformToFill = 3,
}

public enum CompositionStrokeCap
{
	Flat = 0,
	Square = 1,
	Round = 2,
	Triangle = 3,
}

public enum CompositionStrokeLineJoin
{
	Miter = 0,
	Bevel = 1,
	Round = 2,
	MiterOrBevel = 3,
}
