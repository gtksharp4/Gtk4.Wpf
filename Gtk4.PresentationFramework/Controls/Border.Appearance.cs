using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>
/// Border background / brush / corner radius. CSS goes on the backing <c>Gtk.Frame</c> node, which keeps
/// its child. Gap: Image/Visual/Drawing brushes are store-only.
/// </summary>
public partial class Border
{
	static Border() { }

	/// <summary>Identifies the <see cref="Background"/> dependency property.</summary>
	public static readonly DependencyProperty BackgroundProperty = Panel.BackgroundProperty.AddOwner(
		typeof(Border),
		new FrameworkPropertyMetadata(Panel.BackgroundProperty.DefaultMetadata.DefaultValue));

	/// <summary>Identifies the <see cref="BorderBrush"/> dependency property.</summary>
	public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(
		nameof(BorderBrush), typeof(Brush), typeof(Border),
		new FrameworkPropertyMetadata(null, OnAppearanceChanged));

	/// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
	public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
		nameof(CornerRadius), typeof(CornerRadius), typeof(Border),
		new FrameworkPropertyMetadata(new CornerRadius(), OnAppearanceChanged));

	/// <summary>Gets or sets the background brush.</summary>
	public Brush? Background
	{
		get => (Brush?)GetValue(BackgroundProperty);
		set => SetValue(BackgroundProperty, value);
	}

	/// <summary>Gets or sets the brush that draws the border.</summary>
	public Brush? BorderBrush
	{
		get => (Brush?)GetValue(BorderBrushProperty);
		set => SetValue(BorderBrushProperty, value);
	}

	/// <summary>Gets or sets the corner radius.</summary>
	public CornerRadius CornerRadius
	{
		get => (CornerRadius)GetValue(CornerRadiusProperty)!;
		set => SetValue(CornerRadiusProperty, value);
	}

	Gtk.Overflow? _defaultOverflow;

	internal override string BuildAppearanceCss()
	{
		if (PaintsOwnChrome())
		{
			if (_frame != null)
			{
				// The ring paints outside the padding box.
				_defaultOverflow ??= _frame.Overflow;
				_frame.Overflow = Gtk.Overflow.Visible;
				_frame.QueueDraw();
			}
			return ElementCssStyle.Join(BrushCss.BorderWidth(BorderThickness) + " border-style: solid; border-color: transparent;",
				ElementCssStyle.TextForeground(this));
		}
		if (_frame != null && _defaultOverflow != null)
		{
			_frame.Overflow = _defaultOverflow.Value;
			_defaultOverflow = null;
		}
		string background = ElementCssStyle.Background(this);
		string border = ElementCssStyle.Border(this);
		// An unset CornerRadius is square in WPF; once the frame paints, Gtk.Frame would round it with the theme's radius.
		bool paints = background.Length > 0 || border.Length > 0;
		string radius = HasNonInheritedValue(CornerRadiusProperty) || paints
			? BrushCss.BorderRadius(CornerRadius, BorderThickness) : string.Empty;
		return ElementCssStyle.Join(background, border, radius, ElementCssStyle.TextForeground(this));
	}
}
