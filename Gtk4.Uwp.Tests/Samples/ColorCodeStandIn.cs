namespace Gtk4.Uwp.Tests.Samples;

/// <summary>
/// A stand-in for the ColorCode.UWP syntax highlighter that the Xaml-Controls-Gallery references (the package targets
/// only uap10 and cannot be restored for net10.0): the surface the gallery's SampleCodePresenter calls, with a
/// formatter that shows the code as one plain run. The gallery sources themselves stay unmodified.
/// </summary>
static class ColorCodeStandIn
{
	/// <summary>The gallery shell the pages reach into (theme helper, page header with its teaching tips); the shell itself is not compiled.</summary>
	public const string AppSource = @"
namespace AppUIBasics
{
	public sealed class PageHeader
	{
		public Microsoft.UI.Xaml.Controls.TeachingTip TeachingTip1 { get; } = new Microsoft.UI.Xaml.Controls.TeachingTip();
		public Microsoft.UI.Xaml.Controls.TeachingTip TeachingTip2 { get; } = new Microsoft.UI.Xaml.Controls.TeachingTip();
		public Microsoft.UI.Xaml.Controls.TeachingTip TeachingTip3 { get; } = new Microsoft.UI.Xaml.Controls.TeachingTip();
	}

	public sealed class NavigationRootPage
	{
		public static NavigationRootPage Current { get; set; }
		public PageHeader PageHeader { get; } = new PageHeader();
	}
}

namespace AppUIBasics.Helper
{
	public static class ThemeHelper
	{
		public static Windows.UI.Xaml.ElementTheme ActualTheme => Windows.UI.Xaml.ElementTheme.Light;
	}
}
";

	public const string Source = @"
namespace ColorCode
{
	public interface ILanguage { string Id { get; } }

	public sealed class Language : ILanguage { public string Id { get; set; } }

	public static class Languages
	{
		public static readonly ILanguage CSharp = new Language { Id = ""csharp"" };
		public static readonly ILanguage Xml = new Language { Id = ""xml"" };
	}
}

namespace ColorCode.Common
{
	public static class ScopeName
	{
		public const string XmlAttribute = ""XML Attribute"";
		public const string XmlAttributeQuotes = ""XML Attribute Quotes"";
		public const string XmlAttributeValue = ""XML Attribute Value"";
		public const string HtmlComment = ""HTML Comment"";
		public const string XmlDelimiter = ""XML Delimiter"";
		public const string XmlName = ""XML Name"";
	}
}

namespace ColorCode.Styling
{
	public sealed class Style
	{
		public Style(string scopeName) { ScopeName = scopeName; }
		public string ScopeName { get; }
		public string Foreground { get; set; }
		public string ReferenceName { get; set; }
	}

	public sealed class StyleDictionary : System.Collections.ObjectModel.KeyedCollection<string, Style>
	{
		protected override string GetKeyForItem(Style item) => item.ScopeName;
	}
}

namespace ColorCode
{
	public sealed class RichTextBlockFormatter
	{
		public RichTextBlockFormatter(Windows.UI.Xaml.ElementTheme theme)
		{
			foreach (var scope in new[] { Common.ScopeName.XmlAttribute, Common.ScopeName.XmlAttributeQuotes,
				Common.ScopeName.XmlAttributeValue, Common.ScopeName.HtmlComment, Common.ScopeName.XmlDelimiter,
				Common.ScopeName.XmlName })
				Styles.Add(new Styling.Style(scope));
		}

		public Styling.StyleDictionary Styles { get; } = new Styling.StyleDictionary();

		public void FormatRichTextBlock(string text, ILanguage language, Windows.UI.Xaml.Controls.RichTextBlock block)
		{
			var paragraph = new Windows.UI.Xaml.Documents.Paragraph();
			paragraph.Inlines.Add(new Windows.UI.Xaml.Documents.Run { Text = text });
			block.Blocks.Add(paragraph);
		}
	}
}
";
}
