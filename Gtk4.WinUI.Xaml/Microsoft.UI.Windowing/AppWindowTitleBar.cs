using Microsoft.UI.Xaml;
using Windows.Graphics;
using Windows.UI;

namespace Microsoft.UI.Windowing;

/// <summary>
/// The title bar of a window. ExtendsContentIntoTitleBar, the caption-button colours and the height option drive the
/// drawn title bar (see Window); the other colours and the drag rectangles are stored only.
/// </summary>
public sealed partial class AppWindowTitleBar
{
	readonly Window? _owner;
	Color? _buttonBackground;
	Color? _buttonForeground;
	TitleBarHeightOption _heightOption;
	bool _extends;

	internal AppWindowTitleBar(Window? owner)
	{
		_owner = owner;
	}

	public Color? BackgroundColor { get; set; }

	public Color? ButtonBackgroundColor
	{
		get => _buttonBackground;
		set
		{
			_buttonBackground = value;
			_owner?.RefreshCaption();
		}
	}

	public Color? ButtonForegroundColor
	{
		get => _buttonForeground;
		set
		{
			_buttonForeground = value;
			_owner?.RefreshCaption();
		}
	}

	public Color? ButtonHoverBackgroundColor { get; set; }

	public Color? ButtonHoverForegroundColor { get; set; }

	public Color? ButtonInactiveBackgroundColor { get; set; }

	public Color? ButtonInactiveForegroundColor { get; set; }

	public Color? ButtonPressedBackgroundColor { get; set; }

	public Color? ButtonPressedForegroundColor { get; set; }

	public bool ExtendsContentIntoTitleBar
	{
		get => _owner?.ExtendsContentIntoTitleBar ?? _extends;
		set
		{
			_extends = value;
			if (_owner != null)
				_owner.ExtendsContentIntoTitleBar = value;
		}
	}

	public Color? ForegroundColor { get; set; }

	public int Height => ExtendsContentIntoTitleBar && _owner != null ? _owner.CaptionHeight : 0;

	public IconShowOptions IconShowOptions { get; set; }

	public Color? InactiveBackgroundColor { get; set; }

	public Color? InactiveForegroundColor { get; set; }

	public int LeftInset => 0;

	public TitleBarHeightOption PreferredHeightOption
	{
		get => _heightOption;
		set
		{
			_heightOption = value;
			_owner?.RefreshCaption();
		}
	}

	public int RightInset => ExtendsContentIntoTitleBar && _owner != null ? _owner.CaptionButtonsInset : 0;

	internal RectInt32[] DragRectangles { get; private set; } = global::System.Array.Empty<RectInt32>();

	public static bool IsCustomizationSupported() => true;

	/// <summary>Stored only: the drag area is the strip of the title bar height.</summary>
	public void SetDragRectangles(RectInt32[] value)
	{
		DragRectangles = value ?? global::System.Array.Empty<RectInt32>();
		DragRectanglesChanged?.Invoke();
	}

	/// <summary>Raised when the drag rectangles were set; the non-client pointer source reports them as the caption.</summary>
	internal event global::System.Action? DragRectanglesChanged;

	public void ResetToDefault()
	{
		ButtonBackgroundColor = null;
		ButtonForegroundColor = null;
		BackgroundColor = ForegroundColor = null;
		_heightOption = TitleBarHeightOption.Standard;
		_owner?.RefreshCaption();
	}
}
