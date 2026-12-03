using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Data templates shown through control templates: ContentPresenter.ContentTemplate and its hand-offs.</summary>
public class ContentTemplateIntegrationTests : GtkTestBase
{
	sealed class Item
	{
		public string Name { get; set; } = "";
	}

	static DataTemplate NameTemplate(string tag) => GtkTemplateRuntime.CreateDataTemplate(_ =>
	{
		var text = new TextBlock { Tag = tag };
		text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
		return text;
	});

	static Binding FromTemplatedParent(string path) => new Binding
	{
		Path = new PropertyPath(path),
		RelativeSource = new RelativeSource { Mode = RelativeSourceMode.TemplatedParent },
	};

	[Fact]
	public void A_ContentPresenter_realises_its_ContentTemplate_with_the_content_as_DataContext()
	{
		Run(() =>
		{
			var item = new Item { Name = "first" };
			var presenter = new ContentPresenter { Content = item };
			Assert.Same(item, presenter.Shown());
			presenter.ContentTemplate = NameTemplate("t");
			var text = Assert.IsType<TextBlock>(presenter.Shown());
			Assert.Equal("first", text.Text);
			Assert.Same(item, text.DataContext);
			presenter.ContentTemplate = null!;
			Assert.Same(item, presenter.Shown());
		});
	}

	[Fact]
	public void A_templated_ContentControl_passes_its_ContentTemplate_to_the_template_presenter()
	{
		Run(() =>
		{
			var template = GtkTemplateRuntime.CreateControlTemplate(typeof(ContentControl), owner =>
			{
				var presenter = new ContentPresenter { Name = "Presenter" };
				presenter.SetBinding(ContentPresenter.ContentProperty, FromTemplatedParent("Content"));
				presenter.SetBinding(ContentPresenter.ContentTemplateProperty, FromTemplatedParent("ContentTemplate"));
				return new Border { Child = presenter };
			});
			var control = new ContentControl
			{
				Content = new Item { Name = "templated" },
				ContentTemplate = NameTemplate("data"),
				Template = template,
			};
			var presenter = (ContentPresenter)((Border)control.TemplateRoot!).Child;
			var text = Assert.IsType<TextBlock>(presenter.Shown());
			Assert.Equal("templated", text.Text);
			Assert.Equal("data", text.Tag);
		});
	}

	[Fact]
	public void Removing_the_control_template_shows_the_content_through_the_ContentTemplate_again()
	{
		Run(() =>
		{
			var control = new ContentControl
			{
				Content = new Item { Name = "plain" },
				ContentTemplate = NameTemplate("data"),
			};
			Assert.Equal("plain", ((TextBlock)control.ContentTemplateRoot).Text);
			control.Template = GtkTemplateRuntime.CreateControlTemplate(typeof(ContentControl), _ => new Border());
			Assert.NotNull(control.TemplateRoot);
			control.Template = null!;
			Assert.Null(control.TemplateRoot);
			var text = Assert.IsType<TextBlock>(control.ContentTemplateRoot);
			Assert.Equal("plain", text.Text);
			Assert.Contains(text, control.LogicalChildrenForTests());
		});
	}
}
