using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Xunit;

namespace Gtk4.WinUI.Tests;

public sealed class Doubler : IValueConverter
{
	public object Convert(object value, Type targetType, object parameter, string language) => (int)value * 2;

	public object ConvertBack(object value, Type targetType, object parameter, string language) => (int)value / 2;
}

public sealed class XamlModel
{
	public int Count { get; set; } = 21;
}

public sealed class TemplateProbe : Button
{
	public DependencyObject Part(string name) => GetTemplateChild(name);
}

public class Marker : StackPanel
{
}

public class XamlReaderTests : GtkTestBase
{
	const string Ns = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
		+ "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";

	static string Xaml(string element, string attributes = "", string content = "") =>
		"<" + element + " " + Ns + " " + attributes + ">" + content + "</" + element + ">";

	[Fact]
	public void Load_creates_the_tree_with_attributes_and_attached_properties()
	{
		Run(() =>
		{
			var root = (Grid)XamlReader.Load(Xaml("Grid", "Width=\"200\" Background=\"#FF0000\"",
				"<Grid.RowDefinitions><RowDefinition Height=\"Auto\"/><RowDefinition Height=\"2*\"/></Grid.RowDefinitions>"
				+ "<TextBlock x:Name=\"T\" Text=\"hi\" Grid.Row=\"1\" Margin=\"1,2,3,4\"/>"));
			Assert.Equal(200, root.Width);
			Assert.Equal(2, root.RowDefinitions.Count);
			Assert.Equal(GridUnitType.Star, root.RowDefinitions[1].Height.GridUnitType);
			var text = Assert.IsType<TextBlock>(root.FindName("T"));
			Assert.Equal("hi", text.Text);
			Assert.Equal(1, Grid.GetRow(text));
			Assert.Equal(new Thickness(1, 2, 3, 4), text.Margin);
			Assert.Equal(Windows.UI.Color.FromArgb(255, 255, 0, 0), ((SolidColorBrush)root.Background).Color);
		});
	}

	[Fact]
	public void Content_property_collections_and_property_elements()
	{
		Run(() =>
		{
			var panel = (StackPanel)XamlReader.Load(Xaml("StackPanel", "Orientation=\"Horizontal\"",
				"<Button>Click</Button><Border><Border.Child><TextBlock Text=\"in\"/></Border.Child></Border>"
				+ "<ComboBox><ComboBoxItem Content=\"a\"/><ComboBoxItem Content=\"b\"/></ComboBox>"));
			Assert.Equal(Orientation.Horizontal, panel.Orientation);
			Assert.Equal(3, panel.Children.Count);
			Assert.Equal("Click", ((Button)panel.Children[0]).Content);
			Assert.Equal("in", ((TextBlock)((Border)panel.Children[1]).Child).Text);
			Assert.Equal(2, ((ComboBox)panel.Children[2]).Items.Count);
		});
	}

	[Fact]
	public void Text_content_of_a_TextBlock_becomes_a_Run_and_inlines_nest()
	{
		Run(() =>
		{
			var text = (TextBlock)XamlReader.Load(Xaml("TextBlock", "", "Hello <Bold>big</Bold> world"));
			Assert.Equal(3, text.Inlines.Count);
			Assert.IsType<Run>(text.Inlines[0]);
			Assert.IsType<Bold>(text.Inlines[1]);
		});
	}

	[Fact]
	public void RequestedTheme_is_applied_after_the_attributes_that_resolve_theme_resources()
	{
		Run(() =>
		{
			var root = (Grid)XamlReader.Load(Xaml("Grid", "",
				"<Grid.Resources><ResourceDictionary><ResourceDictionary.ThemeDictionaries>"
				+ "<ResourceDictionary x:Key=\"Light\"><SolidColorBrush x:Key=\"K\" Color=\"Red\"/></ResourceDictionary>"
				+ "<ResourceDictionary x:Key=\"Dark\"><SolidColorBrush x:Key=\"K\" Color=\"Blue\"/></ResourceDictionary>"
				+ "</ResourceDictionary.ThemeDictionaries></ResourceDictionary></Grid.Resources>"
				+ "<Grid x:Name=\"G\" RequestedTheme=\"Dark\" Background=\"{ThemeResource K}\"/>"));
			var g = (Grid)root.FindName("G");
			Assert.Equal(Microsoft.UI.Colors.Blue, ((SolidColorBrush)g.Background).Color);
			g.RequestedTheme = ElementTheme.Light;
			Assert.Equal(Microsoft.UI.Colors.Red, ((SolidColorBrush)g.Background).Color);
		});
	}

	[Fact]
	public void Resources_StaticResource_ThemeResource_and_x_Null()
	{
		Run(() =>
		{
			var root = (Grid)XamlReader.Load(Xaml("Grid", "",
				"<Grid.Resources><SolidColorBrush x:Key=\"B\" Color=\"Blue\"/><x:String x:Key=\"S\">text</x:String>"
				+ "<Color x:Key=\"C\">#FF00FF00</Color></Grid.Resources>"
				+ "<TextBlock x:Name=\"A\" Foreground=\"{StaticResource B}\" Text=\"{StaticResource S}\"/>"
				+ "<TextBlock x:Name=\"B2\" Foreground=\"{ThemeResource B}\"/>"
				+ "<TextBlock x:Name=\"C2\" Foreground=\"{StaticResource C}\"/>"
				+ "<Border x:Name=\"N\" Background=\"{x:Null}\"/>"));
			var a = (TextBlock)root.FindName("A");
			Assert.Equal(Microsoft.UI.Colors.Blue, ((SolidColorBrush)a.Foreground).Color);
			Assert.Equal("text", a.Text);
			Assert.Equal(Microsoft.UI.Colors.Blue, ((SolidColorBrush)((TextBlock)root.FindName("B2")).Foreground).Color);
			Assert.Equal(Windows.UI.Color.FromArgb(255, 0, 255, 0),
				((SolidColorBrush)((TextBlock)root.FindName("C2")).Foreground).Color);
			Assert.Null(((Border)root.FindName("N")).Background);
		});
	}

	[Fact]
	public void A_missing_resource_raises_XamlResourceReferenceFailed_and_throws()
	{
		Run(() =>
		{
			string? message = null;
			void Handler(DebugSettings s, XamlResourceReferenceFailedEventArgs e) => message = e.Message;
			DebugSettings.Instance.XamlResourceReferenceFailed += Handler;
			try
			{
				var ex = Assert.Throws<XamlParseException>(() => XamlReader.Load(
					Xaml("TextBlock", "Text=\"{StaticResource Nope}\"")));
				Assert.Contains("Nope", ex.Message);
				Assert.Contains("Nope", message);
			}
			finally
			{
				DebugSettings.Instance.XamlResourceReferenceFailed -= Handler;
			}
		});
	}

	[Fact]
	public void Binding_extensions_bind_to_the_DataContext()
	{
		Run(() =>
		{
			var root = (StackPanel)XamlReader.Load(Xaml("StackPanel", "",
				"<StackPanel.Resources><local:Doubler xmlns:local=\"using:Gtk4.WinUI.Tests\" x:Key=\"D\"/></StackPanel.Resources>"
				+ "<TextBlock x:Name=\"T\" Text=\"{Binding Count, Converter={StaticResource D}}\"/>"
				+ "<TextBlock x:Name=\"E\" Text=\"{Binding Text, ElementName=T}\"/>"
				+ "<TextBlock x:Name=\"S\" Text=\"{Binding Path=Tag, RelativeSource={RelativeSource Self}}\" Tag=\"tg\"/>"));
			Assert.IsType<Doubler>(root.Resources["D"]);
			root.DataContext = new XamlModel();
			Assert.Equal("42", ((TextBlock)root.FindName("T")).Text);
			Assert.Equal("42", ((TextBlock)root.FindName("E")).Text);
			Assert.Equal("tg", ((TextBlock)root.FindName("S")).Text);
		});
	}

	[Fact]
	public void A_style_with_setters_applies_and_an_implicit_style_is_keyed_by_its_target_type()
	{
		Run(() =>
		{
			var root = (StackPanel)XamlReader.Load(Xaml("StackPanel", "",
				"<StackPanel.Resources>"
				+ "<Style TargetType=\"TextBlock\"><Setter Property=\"FontSize\" Value=\"31\"/>"
				+ "<Setter Property=\"Margin\"><Setter.Value><Thickness>4</Thickness></Setter.Value></Setter></Style>"
				+ "<Style x:Key=\"K\" TargetType=\"Button\"><Setter Property=\"Width\" Value=\"77\"/></Style>"
				+ "</StackPanel.Resources><TextBlock x:Name=\"T\"/><Button x:Name=\"B\" Style=\"{StaticResource K}\"/>"));
			Assert.True(root.Resources.ContainsKey(typeof(TextBlock)));
			Assert.Equal(typeof(Button), ((Style)root.Resources["K"]).TargetType);
			Assert.Equal(77, ((Button)root.FindName("B")).Width);
			Assert.Equal(31, ((TextBlock)root.FindName("T")).FontSize);
			Assert.Equal(new Thickness(4), ((TextBlock)root.FindName("T")).Margin);
		});
	}

	[Fact]
	public void A_ControlTemplate_with_TemplateBinding_builds_a_fresh_tree_per_control()
	{
		Run(() =>
		{
			var holder = (Button)XamlReader.Load(Xaml("Button", "",
				"<Button.Resources><ControlTemplate x:Key=\"T\" TargetType=\"Button\">"
				+ "<Border x:Name=\"Root\"><TextBlock x:Name=\"Label\" Text=\"{TemplateBinding Content}\"/></Border>"
				+ "</ControlTemplate></Button.Resources>"));
			var template = (ControlTemplate)holder.Resources["T"];
			var button = new TemplateProbe { Template = template, Content = "go" };
			var window = new Window { NoActivate = true, Content = button };
			try
			{
				window.Activate();
				Assert.True(Pump(() => button.Peer.Widget.IsMapped));
				var label = (TextBlock)button.Part("Label");
				Assert.Equal("go", label.Text);
				button.Content = "changed";
				Assert.Equal("changed", label.Text);
				var second = new TemplateProbe { Template = template, Content = "two" };
				window.Content = second;
				Assert.True(Pump(() => second.Part("Label") is TextBlock { Text: "two" }));
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_DataTemplate_is_applied_to_items()
	{
		Run(() =>
		{
			var list = (ItemsControl)XamlReader.Load(Xaml("ItemsControl", "",
				"<ItemsControl.ItemTemplate><DataTemplate><TextBlock Text=\"{Binding}\"/></DataTemplate>"
				+ "</ItemsControl.ItemTemplate>"));
			list.ItemsSource = new[] { "a", "b" };
			var window = new Window { NoActivate = true, Content = list };
			try
			{
				window.Activate();
				Assert.True(Pump(() => list.ItemsPanelRoot?.Children.Count == 2));
				Assert.Equal(new[] { "a", "b" }, list.ItemsPanelRoot!.Children
					.Select(c => ((TextBlock)((ContentPresenter)c).Shown()).Text));
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void Visual_state_groups_load_with_setters_and_names()
	{
		Run(() =>
		{
			var grid = (Grid)XamlReader.Load(Xaml("Grid", "",
				"<Border x:Name=\"B\" Width=\"5\"/><VisualStateManager.VisualStateGroups><VisualStateGroup x:Name=\"G\">"
				+ "<VisualState x:Name=\"Wide\"><VisualState.Setters><Setter Target=\"B.Width\" Value=\"99\"/>"
				+ "</VisualState.Setters></VisualState></VisualStateGroup></VisualStateManager.VisualStateGroups>"));
			var group = VisualStateManager.GetVisualStateGroups(grid).Single();
			Assert.Equal("G", group.Name);
			var state = group.States.Single();
			Assert.Equal("Wide", state.Name);
			var setter = (Setter)state.Setters.Single();
			Assert.Equal("B.Width", setter.Target.Path.Path);
			Assert.Equal(99d, setter.Value);
		});
	}

	[Fact]
	public void Conditional_namespaces_keep_or_drop_elements()
	{
		Run(() =>
		{
			var root = (StackPanel)XamlReader.Load(
				"<StackPanel " + Ns + " xmlns:p=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation"
				+ "?IsApiContractPresent(Windows.Foundation.UniversalApiContract,7)\" "
				+ "xmlns:q=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation"
				+ "?IsApiContractNotPresent(Windows.Foundation.UniversalApiContract,7)\">"
				+ "<p:Button x:Name=\"Yes\"/><q:Button x:Name=\"No\"/></StackPanel>");
			Assert.Single(root.Children);
			Assert.NotNull(root.FindName("Yes"));
		});
	}

	[Fact]
	public void Mc_Ignorable_namespaces_are_skipped()
	{
		Run(() =>
		{
			var grid = (Grid)XamlReader.Load(
				"<Grid " + Ns + " xmlns:d=\"http://schemas.microsoft.com/expression/blend/2008\" "
				+ "xmlns:mc=\"http://schemas.openxmlformats.org/markup-compatibility/2006\" mc:Ignorable=\"d\" "
				+ "d:DesignWidth=\"10\"><d:Button/></Grid>");
			Assert.Empty(grid.Children);
		});
	}

	[Fact]
	public void Errors_are_XamlParseExceptions_with_the_position()
	{
		Run(() =>
		{
			Assert.Throws<ArgumentNullException>(() => XamlReader.Load(null!));
			Assert.Throws<XamlParseException>(() => XamlReader.Load("<Grid"));
			var unknownType = Assert.Throws<XamlParseException>(() => XamlReader.Load(Xaml("Nonsense")));
			Assert.Contains("Nonsense", unknownType.Message);
			var unknownProperty = Assert.Throws<XamlParseException>(() => XamlReader.Load(Xaml("Grid", "Bogus=\"1\"")));
			Assert.Contains("Bogus", unknownProperty.Message);
			Assert.Contains("Line:", unknownProperty.Message);
			Assert.Throws<XamlParseException>(() => XamlReader.Load(Xaml("Grid", "Width=\"wide\"")));
			Assert.Throws<XamlParseException>(() => XamlReader.Load(Xaml("Button", "Click=\"OnClick\"")));
			Assert.Throws<XamlParseException>(() => XamlReader.Load(Xaml("Grid", "x:Class=\"A.B\"")));
			Assert.Throws<XamlParseException>(() => XamlReader.Load(Xaml("TextBlock", "Text=\"{x:Bind Foo}\"")));
		});
	}

	[Fact]
	public void LoadWithInitialTemplateValidation_reports_a_bad_template_at_load()
	{
		Run(() =>
		{
			string bad = Xaml("Button", "", "<Button.Resources><ControlTemplate x:Key=\"T\" TargetType=\"Button\">"
				+ "<Border Bogus=\"1\"/></ControlTemplate></Button.Resources>");
			Assert.NotNull(XamlReader.Load(bad));
			Assert.Throws<XamlParseException>(() => XamlReader.LoadWithInitialTemplateValidation(bad));
		});
	}

	[Fact]
	public void A_ResourceDictionary_loads_with_merged_and_theme_dictionaries()
	{
		Run(() =>
		{
			var dictionary = (ResourceDictionary)XamlReader.Load(Xaml("ResourceDictionary", "",
				"<ResourceDictionary.MergedDictionaries><ResourceDictionary><x:Double x:Key=\"M\">3</x:Double>"
				+ "</ResourceDictionary></ResourceDictionary.MergedDictionaries>"
				+ "<ResourceDictionary.ThemeDictionaries><ResourceDictionary x:Key=\"Light\"><x:String x:Key=\"T\">l</x:String>"
				+ "</ResourceDictionary></ResourceDictionary.ThemeDictionaries><x:Int32 x:Key=\"I\">5</x:Int32>"));
			Assert.Equal(3d, dictionary["M"]);
			Assert.Equal(5, dictionary["I"]);
			Assert.Single(dictionary.MergedDictionaries);
			Assert.Equal("l", ((ResourceDictionary)dictionary.ThemeDictionaries["Light"])["T"]);
		});
	}

	[Fact]
	public void A_custom_type_loads_through_a_using_namespace()
	{
		Run(() =>
		{
			var root = (StackPanel)XamlReader.Load(
				"<StackPanel " + Ns + " xmlns:t=\"using:Gtk4.WinUI.Tests\"><Border><t:Marker Tag=\"m\"/></Border></StackPanel>");
			Assert.IsType<Marker>(((Border)root.Children[0]).Child);
		});
	}

	sealed class CustomProvider : IXamlMetadataProvider
	{
		public IXamlType GetXamlType(Type type) => null!;

		public IXamlType GetXamlType(string fullName) => null!;

		public XmlnsDefinition[] GetXmlnsDefinitions() => new[]
		{
			new XmlnsDefinition("http://example.com/custom", "Gtk4.WinUI.Tests"),
		};
	}

	[Fact]
	public void The_metadata_provider_maps_a_custom_xml_namespace()
	{
		Run(() =>
		{
			var previous = XamlTypeCatalog.ProviderSource;
			XamlTypeCatalog.ProviderSource = () => new CustomProvider();
			try
			{
				var root = (StackPanel)XamlReader.Load("<StackPanel " + Ns + " xmlns:c=\"http://example.com/custom\"><c:Marker/></StackPanel>");
				Assert.IsType<Marker>(root.Children[0]);
			}
			finally
			{
				XamlTypeCatalog.ProviderSource = previous;
			}
		});
	}

	[Fact]
	public void The_controls_metadata_provider_describes_layer_types()
	{
		Run(() =>
		{
			var provider = new Microsoft.UI.Xaml.XamlTypeInfo.XamlControlsXamlMetaDataProvider();
			Microsoft.UI.Xaml.XamlTypeInfo.XamlControlsXamlMetaDataProvider.Initialize();
			var button = provider.GetXamlType("Microsoft.UI.Xaml.Controls.Button");
			Assert.Equal(typeof(Button), button.UnderlyingType);
			Assert.True(button.IsConstructible);
			Assert.Equal("Content", button.ContentProperty.Name);
			Assert.Equal(typeof(Microsoft.UI.Xaml.Controls.Primitives.ButtonBase), button.BaseType.UnderlyingType);
			var panel = provider.GetXamlType(typeof(StackPanel));
			Assert.Equal("Children", panel.ContentProperty.Name);
			var children = panel.GetMember("Children");
			Assert.True(children.IsReadOnly);
			Assert.True(children.Type.IsCollection);
			Assert.Equal(typeof(UIElement), children.Type.ItemType.UnderlyingType);
			var row = provider.GetXamlType(typeof(Grid)).GetMember("Row");
			Assert.True(row.IsAttachable);
			Assert.True(row.IsDependencyProperty);
			var instance = (StackPanel)panel.ActivateInstance();
			panel.AddToVector(children.GetValue(instance), new Button());
			Assert.Single(instance.Children);
			Assert.Null(provider.GetXamlType(typeof(string)));
			Assert.Null(provider.GetXamlType("No.Such.Type"));
			Assert.Equal(new Thickness(1, 2, 3, 4), provider.GetXamlType(typeof(Thickness)).CreateFromString("1,2,3,4"));
		});
	}

	[Fact]
	public void UnloadObject_removes_an_element_from_its_parent()
	{
		Run(() =>
		{
			var panel = (StackPanel)XamlReader.Load(Xaml("StackPanel", "",
				"<Button x:Name=\"B\"/><Border x:Name=\"C\"><TextBlock x:Name=\"T\"/></Border>"));
			XamlMarkupHelper.UnloadObject((DependencyObject)panel.FindName("B"));
			Assert.Single(panel.Children);
			XamlMarkupHelper.UnloadObject((DependencyObject)panel.FindName("T"));
			Assert.Null(((Border)panel.FindName("C")).Child);
			XamlMarkupHelper.UnloadObject(panel);
			Assert.Throws<ArgumentNullException>(() => XamlMarkupHelper.UnloadObject(null!));
			Assert.Throws<ArgumentException>(() => XamlMarkupHelper.UnloadObject(new SolidColorBrush()));
		});
	}

	[Fact]
	public void BindingFailed_is_raised_for_a_path_the_source_does_not_have()
	{
		Run(() =>
		{
			var messages = new List<string>();
			BindingFailedEventHandler handler = (s, e) => messages.Add(e.Message);
			DebugSettings.Instance.BindingFailed += handler;
			try
			{
				var text = new TextBlock { DataContext = new XamlModel() };
				text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Missing") });
				Assert.Single(messages);
				Assert.Contains("'Missing' property not found on", messages[0]);
				Assert.Contains("Gtk4.WinUI.Tests.XamlModel", messages[0]);
				Assert.Contains("target property is 'Text'", messages[0]);
				text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Count") });
				Assert.Single(messages);
				var noContext = new TextBlock();
				noContext.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Anything") });
				Assert.Single(messages);
			}
			finally
			{
				DebugSettings.Instance.BindingFailed -= handler;
			}
		});
	}

	[Fact]
	public void DebugSettings_is_reachable_from_the_application_and_stores_its_flags()
	{
		Run(() =>
		{
			Application.Start(p => new HelloApplication
			{
				Launched = a =>
				{
					var settings = a.DebugSettings;
					Assert.Same(DebugSettings.Instance, settings);
					settings.LayoutCycleTracingLevel = LayoutCycleTracingLevel.High;
					Assert.Equal(LayoutCycleTracingLevel.High, settings.LayoutCycleTracingLevel);
					settings.LayoutCycleTracingLevel = LayoutCycleTracingLevel.None;
					a.Exit();
				},
			});
		});
	}

	[Fact]
	public void InlineUIContainer_hosts_an_element_in_a_TextBlock_and_loads_from_XAML()
	{
		Run(() =>
		{
			var text = (TextBlock)XamlReader.Load(Xaml("TextBlock", "",
				"Before <InlineUIContainer><Button x:Name=\"Inner\" Content=\"in\"/></InlineUIContainer> after"));
			Assert.Equal(3, text.Inlines.Count);
			var container = Assert.IsType<InlineUIContainer>(text.Inlines[1]);
			Assert.IsType<Button>(container.Child);
			var window = new Window { NoActivate = true, Content = text };
			try
			{
				window.Activate();
				Assert.True(Pump(() => container.Child.Peer.Widget.IsMapped, 5000), "the hosted element was not shown");
			}
			finally
			{
				window.Close();
			}
		});
	}
}
