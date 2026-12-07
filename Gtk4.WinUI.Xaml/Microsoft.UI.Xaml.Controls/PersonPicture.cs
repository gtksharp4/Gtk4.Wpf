using System.Collections.Generic;
using System.Text;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The computed look values of a <see cref="PersonPicture"/>: the initials it shows.</summary>
public sealed class PersonPictureTemplateSettings : DependencyObject
{
	internal PersonPictureTemplateSettings()
	{
	}

	public string ActualInitials { get; internal set; } = string.Empty;

	/// <summary>A brush that paints the profile picture, null while the person has none.</summary>
	public ImageBrush ActualImageBrush { get; internal set; } = null!;
}

/// <summary>
/// A circle with a person's picture, their initials, or a person (or group) glyph. Initials come from
/// <see cref="Initials"/>, else from <see cref="DisplayName"/> (first letters of the first and the last word), else
/// the glyph; a group shows the group glyph. The badge (BadgeNumber above 0, else BadgeGlyph; BadgeText is only stored,
/// as WinUI uses it for the automation name) sits in a small
/// circle at the bottom right. The picture is drawn inside a rounded border; the Contact property supplies the
/// initials only
/// (see PersonPicture.Contact.cs), and neither the ActualImageBrush nor the BadgeImageSource drawing is available.
/// The size is 42 by 42 unless Width and Height are set.
/// </summary>
public partial class PersonPicture : Control
{
	const string PersonGlyph = "\uE77B";
	const string GroupGlyph = "\uE902";
	static readonly FontFamily IconFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

	readonly Grid _root = new Grid { Width = 42, Height = 42 };
	readonly Ellipse _circle = new Ellipse();
	readonly TextBlock _text = new TextBlock
	{
		HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
	};
	readonly Border _pictureHost = new Border { Visibility = Visibility.Collapsed };
	readonly Image _picture = new Image { Stretch = Stretch.UniformToFill };
	readonly Border _badge = new Border
	{
		HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
		Visibility = Visibility.Collapsed,
	};
	readonly TextBlock _badgeText = new TextBlock
	{
		HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
	};
	readonly PersonPictureTemplateSettings _settings = new PersonPictureTemplateSettings();
	readonly FontFamily _textFont;

	public PersonPicture()
	{
		_textFont = _text.FontFamily;
		_pictureHost.Child = _picture;
		_badge.Child = _badgeText;
		_root.Children.Add(_circle);
		_root.Children.Add(_text);
		_root.Children.Add(_pictureHost);
		_root.Children.Add(_badge);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		Update();
	}

	public static DependencyProperty BadgeGlyphProperty { get; } = DependencyProperty.Register(
		nameof(BadgeGlyph), typeof(string), typeof(PersonPicture), new PropertyMetadata(string.Empty));

	public static DependencyProperty BadgeImageSourceProperty { get; } = DependencyProperty.Register(
		nameof(BadgeImageSource), typeof(ImageSource), typeof(PersonPicture), new PropertyMetadata(null!));

	public static DependencyProperty BadgeNumberProperty { get; } = DependencyProperty.Register(
		nameof(BadgeNumber), typeof(int), typeof(PersonPicture), new PropertyMetadata(0));

	public static DependencyProperty BadgeTextProperty { get; } = DependencyProperty.Register(
		nameof(BadgeText), typeof(string), typeof(PersonPicture), new PropertyMetadata(string.Empty));

	public static DependencyProperty DisplayNameProperty { get; } = DependencyProperty.Register(
		nameof(DisplayName), typeof(string), typeof(PersonPicture), new PropertyMetadata(string.Empty));

	public static DependencyProperty InitialsProperty { get; } = DependencyProperty.Register(
		nameof(Initials), typeof(string), typeof(PersonPicture), new PropertyMetadata(string.Empty));

	public static DependencyProperty IsGroupProperty { get; } = DependencyProperty.Register(
		nameof(IsGroup), typeof(bool), typeof(PersonPicture), new PropertyMetadata(false));

	public static DependencyProperty PreferSmallImageProperty { get; } = DependencyProperty.Register(
		nameof(PreferSmallImage), typeof(bool), typeof(PersonPicture), new PropertyMetadata(false));

	public static DependencyProperty ProfilePictureProperty { get; } = DependencyProperty.Register(
		nameof(ProfilePicture), typeof(ImageSource), typeof(PersonPicture), new PropertyMetadata(null!));

	public string BadgeGlyph
	{
		get => (string)GetValue(BadgeGlyphProperty);
		set => SetValue(BadgeGlyphProperty, value ?? string.Empty);
	}

	/// <summary>Stored and returned; the badge does not draw an image.</summary>
	public ImageSource BadgeImageSource
	{
		get => (ImageSource)GetValue(BadgeImageSourceProperty);
		set => SetValue(BadgeImageSourceProperty, value);
	}

	public int BadgeNumber
	{
		get => (int)GetValue(BadgeNumberProperty);
		set => SetValue(BadgeNumberProperty, value);
	}

	public string BadgeText
	{
		get => (string)GetValue(BadgeTextProperty);
		set => SetValue(BadgeTextProperty, value ?? string.Empty);
	}

	public string DisplayName
	{
		get => (string)GetValue(DisplayNameProperty);
		set => SetValue(DisplayNameProperty, value ?? string.Empty);
	}

	public string Initials
	{
		get => (string)GetValue(InitialsProperty);
		set => SetValue(InitialsProperty, value ?? string.Empty);
	}

	public bool IsGroup
	{
		get => (bool)GetValue(IsGroupProperty);
		set => SetValue(IsGroupProperty, value);
	}

	/// <summary>Stored and returned; there is a single picture size.</summary>
	public bool PreferSmallImage
	{
		get => (bool)GetValue(PreferSmallImageProperty);
		set => SetValue(PreferSmallImageProperty, value);
	}

	public ImageSource ProfilePicture
	{
		get => (ImageSource)GetValue(ProfilePictureProperty);
		set => SetValue(ProfilePictureProperty, value);
	}

#if !GTK4_UWP
	public PersonPictureTemplateSettings TemplateSettings => _settings;
#endif

	internal string ActualInitialsInternal { get; private set; } = string.Empty;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void OnActualThemeChangedCore(ElementTheme theme) => Update();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == WidthProperty || dp == HeightProperty)
		{
			double w = double.IsNaN(Width) ? 42 : Width;
			double h = double.IsNaN(Height) ? 42 : Height;
			_root.Width = w;
			_root.Height = h;
		}
		if (dp == BadgeGlyphProperty || dp == BadgeImageSourceProperty || dp == BadgeNumberProperty
			|| dp == BadgeTextProperty || dp == DisplayNameProperty || dp == InitialsProperty || dp == IsGroupProperty
			|| dp == ProfilePictureProperty || dp == ContactProperty || dp == WidthProperty || dp == HeightProperty
			|| dp == BackgroundProperty || dp == ForegroundProperty)
			Update();
	}

	/// <summary>The initials for a display name: the first letter of the first and of the last word, upper-cased.</summary>
	internal static string InitialsOf(string name)
	{
		var words = new List<string>();
		var current = new StringBuilder();
		int depth = 0;
		foreach (char c in name)
		{
			if (c == '(' || c == '[' || c == '{') depth++;
			else if (c == ')' || c == ']' || c == '}') depth = global::System.Math.Max(0, depth - 1);
			else if (depth == 0 && char.IsLetterOrDigit(c)) current.Append(c);
			else if (current.Length > 0 && depth == 0)
			{
				words.Add(current.ToString());
				current.Clear();
			}
		}
		if (current.Length > 0)
			words.Add(current.ToString());
		if (words.Count == 0)
			return string.Empty;
		string first = words[0].Substring(0, 1);
		string last = words.Count > 1 ? words[words.Count - 1].Substring(0, 1) : string.Empty;
		return (first + last).ToUpperInvariant();
	}

	void Update()
	{
		double size = global::System.Math.Min(_root.Width, _root.Height);
		string initials = ResolveInitials();
		string shown = IsGroup ? GroupGlyph : initials.Length > 0 ? initials : PersonGlyph;
#if !GTK4_UWP
		_settings.ActualInitials = IsGroup ? string.Empty : initials;
#endif
		ActualInitialsInternal = IsGroup ? string.Empty : initials;
		var foreground = Foreground ?? FluentBrush.Get(this, "TextFillColorPrimaryBrush");
		_circle.Fill = Background ?? FluentBrush.Get(this, "ControlStrongFillColorDefaultBrush");
		_text.Text = shown;
		_text.Foreground = foreground;
		bool glyph = IsGroup || initials.Length == 0;
		_text.FontFamily = glyph ? IconFont : _textFont;
		_text.FontSize = global::System.Math.Max(8, size * (glyph ? 0.4 : 0.38));
		var picture = ProfilePicture;
		_picture.Source = picture;
#if !GTK4_UWP
		_settings.ActualImageBrush = picture == null ? null! : new ImageBrush { ImageSource = picture };
#endif
		_pictureHost.Visibility = picture == null ? Visibility.Collapsed : Visibility.Visible;
		_pictureHost.CornerRadius = new CornerRadius(size / 2);
		_text.Visibility = picture == null ? Visibility.Visible : Visibility.Collapsed;

		string badge = BadgeNumber > 0 ? (BadgeNumber > 99 ? "99+" : BadgeNumber.ToString())
			: BadgeGlyph;
		_badge.Visibility = badge.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
		_badgeText.Text = badge;
		_badgeText.FontFamily = BadgeNumber <= 0 ? IconFont : _textFont;
		double badgeSize = global::System.Math.Max(16, size * 0.4);
		_badge.Height = badgeSize;
		_badge.MinWidth = badgeSize;
		_badge.CornerRadius = new CornerRadius(badgeSize / 2);
		_badge.Padding = new Thickness(4, 0, 4, 0);
		_badge.Background = FluentBrush.Get(this, "AccentFillColorDefaultBrush");
		_badgeText.FontSize = global::System.Math.Max(8, badgeSize * 0.6);
		_badgeText.Foreground = FluentBrush.Get(this, "TextOnAccentFillColorPrimaryBrush");
	}
}
