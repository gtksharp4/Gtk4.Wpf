namespace System.Windows.Controls.Primitives;

/// <summary>Represents the main scrollable region inside a <see cref="ScrollViewer"/>.</summary>
public interface IScrollInfo
{
	/// <summary>Whether the content can scroll vertically.</summary>
	bool CanVerticallyScroll { get; set; }

	/// <summary>Whether the content can scroll horizontally.</summary>
	bool CanHorizontallyScroll { get; set; }

	/// <summary>The horizontal size of the extent.</summary>
	double ExtentWidth { get; }

	/// <summary>The vertical size of the extent.</summary>
	double ExtentHeight { get; }

	/// <summary>The horizontal size of the viewport.</summary>
	double ViewportWidth { get; }

	/// <summary>The vertical size of the viewport.</summary>
	double ViewportHeight { get; }

	/// <summary>The horizontal offset of the scrolled content.</summary>
	double HorizontalOffset { get; }

	/// <summary>The vertical offset of the scrolled content.</summary>
	double VerticalOffset { get; }

	/// <summary>The <see cref="ScrollViewer"/> that controls the scrolling.</summary>
	ScrollViewer? ScrollOwner { get; set; }

	/// <summary>Scrolls up by one line.</summary>
	void LineUp();

	/// <summary>Scrolls down by one line.</summary>
	void LineDown();

	/// <summary>Scrolls left by one line.</summary>
	void LineLeft();

	/// <summary>Scrolls right by one line.</summary>
	void LineRight();

	/// <summary>Scrolls up by one page.</summary>
	void PageUp();

	/// <summary>Scrolls down by one page.</summary>
	void PageDown();

	/// <summary>Scrolls left by one page.</summary>
	void PageLeft();

	/// <summary>Scrolls right by one page.</summary>
	void PageRight();

	/// <summary>Scrolls up in response to the mouse wheel.</summary>
	void MouseWheelUp();

	/// <summary>Scrolls down in response to the mouse wheel.</summary>
	void MouseWheelDown();

	/// <summary>Scrolls left in response to the mouse wheel.</summary>
	void MouseWheelLeft();

	/// <summary>Scrolls right in response to the mouse wheel.</summary>
	void MouseWheelRight();

	/// <summary>Sets the horizontal offset.</summary>
	void SetHorizontalOffset(double offset);

	/// <summary>Sets the vertical offset.</summary>
	void SetVerticalOffset(double offset);

	/// <summary>Scrolls so that <paramref name="rectangle"/> of <paramref name="visual"/> becomes visible.</summary>
	Rect MakeVisible(Media.Visual visual, Rect rectangle);
}
