using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

/// <summary>Moves, resizes or rotates an element, such as a window.</summary>
public class TransformPattern : BasePattern
{
	public static readonly AutomationPattern Pattern = TransformPatternIdentifiers.Pattern;
	public static readonly AutomationProperty CanMoveProperty = TransformPatternIdentifiers.CanMoveProperty;
	public static readonly AutomationProperty CanResizeProperty = TransformPatternIdentifiers.CanResizeProperty;
	public static readonly AutomationProperty CanRotateProperty = TransformPatternIdentifiers.CanRotateProperty;

	readonly ITransformProvider _provider;
	readonly TransformPatternInformation _cached;
	readonly bool _hasCache;

	internal TransformPattern(AutomationElement element, ITransformProvider provider, bool cached) : base(element)
	{
		_provider = provider;
		if (cached)
		{
			_cached = Read();
			_hasCache = true;
		}
	}

	TransformPatternInformation Read() => new TransformPatternInformation(_provider);

	public TransformPatternInformation Current => Run(Read);

	public TransformPatternInformation Cached => _hasCache ? _cached : throw NotCached();

	/// <exception cref="InvalidOperationException">The element cannot be moved.</exception>
	public void Move(double x, double y) => Run(() => _provider.Move(x, y));

	/// <exception cref="InvalidOperationException">The element cannot be resized.</exception>
	public void Resize(double width, double height) => Run(() => _provider.Resize(width, height));

	/// <exception cref="InvalidOperationException">The element cannot be rotated.</exception>
	public void Rotate(double degrees) => Run(() => _provider.Rotate(degrees));

	public struct TransformPatternInformation
	{
		internal TransformPatternInformation(ITransformProvider provider)
		{
			CanMove = provider.CanMove;
			CanResize = provider.CanResize;
			CanRotate = provider.CanRotate;
		}

		public bool CanMove { get; }

		public bool CanResize { get; }

		public bool CanRotate { get; }
	}
}
