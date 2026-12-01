using System.Collections;
using System.Linq;
using Xunit;

namespace Gtk4.MarkupCompiler.Tests;

/// <summary>
/// CRM's Cockpit page: input bindings whose command is a <c>{Binding}</c> (also with a RelativeSource, inside a
/// cell template), a MouseBinding given by <c>Gesture="LeftClick"</c>, and a collection property declared by the
/// project's own DataGrid subclass (<c>TableControlDv.IgnorableColumns</c>). All were skipped before.
/// </summary>
public class CrmCockpitMarkupTests : Sweep3Base
{
	const string UserHead = Head + " xmlns:cc=\"clr-namespace:App\"";

	const string TableStub = "namespace App { public partial class C { } "
		+ "public class Table : System.Windows.Controls.DataGrid { "
		+ "System.Collections.ObjectModel.ObservableCollection<System.Windows.Controls.DataGridColumn> ignorable = "
		+ "new System.Collections.ObjectModel.ObservableCollection<System.Windows.Controls.DataGridColumn>(); "
		+ "public System.Collections.ObjectModel.ObservableCollection<System.Windows.Controls.DataGridColumn> "
		+ "IgnorableColumns { get { return ignorable; } set { ignorable = value; } } } }";

	static string Root(string body) => "<StackPanel " + UserHead + " x:Class=\"App.C\">" + body + "</StackPanel>";

	static object FirstChild(object root) =>
		((IEnumerable)GeneratorSweep4RuntimeTests.Prop(root, "Children")).Cast<object>().First();

	static object OnlyInputBinding(object element) =>
		((IEnumerable)GeneratorSweep4RuntimeTests.Prop(element, "InputBindings")).Cast<object>().Single();

	static string BoundPath(object inputBinding, string property)
	{
		var owner = inputBinding.GetType().Assembly.GetType("System.Windows.Input.InputBinding")!;
		var dp = owner.GetField(property + "Property")!.GetValue(null)!;
		var ops = inputBinding.GetType().Assembly.GetType("System.Windows.Data.BindingOperations")!;
		var binding = ops.GetMethods().Single(m => m.Name == "GetBinding" && m.GetParameters().Length == 2)
			.Invoke(null, new[] { inputBinding, dp })!;
		return (string)GeneratorSweep4RuntimeTests.Prop(GeneratorSweep4RuntimeTests.Prop(binding, "Path"), "Path");
	}

	[Fact]
	public void A_KeyBinding_with_a_bound_command_is_emitted_and_bound_at_run_time()
	{
		string xaml = Root("<TextBox><TextBox.InputBindings>"
			+ "<KeyBinding Command=\"{Binding SearchCommand}\" Key=\"Return\"/></TextBox.InputBindings></TextBox>");

		Has(Compile(xaml), "BindingOperations.SetBinding(");
		Assert.DoesNotContain(Messages(xaml), m => m.StartsWith("Skipped"));
		object binding = OnlyInputBinding(FirstChild(GeneratorSweep4RuntimeTests.Run(xaml)));
		// Key.Return and Key.Enter are one value.
		Assert.Contains(GeneratorSweep4RuntimeTests.Prop(binding, "Key").ToString(), new[] { "Return", "Enter" });
		Assert.Equal("SearchCommand", BoundPath(binding, "Command"));
	}

	[Fact]
	public void A_MouseBinding_given_by_Gesture_is_the_mouse_action_with_its_modifiers()
	{
		string xaml = Root("<Image><Image.InputBindings>"
			+ "<MouseBinding Command=\"{Binding SearchCommand}\" Gesture=\"LeftClick\"/>"
			+ "<MouseBinding Command=\"ApplicationCommands.Open\" Gesture=\"Ctrl+LeftDoubleClick\"/>"
			+ "</Image.InputBindings></Image>");

		Compile(xaml);
		Assert.DoesNotContain(Messages(xaml), m => m.StartsWith("Skipped"));
		var bindings = ((IEnumerable)GeneratorSweep4RuntimeTests.Prop(
			FirstChild(GeneratorSweep4RuntimeTests.Run(xaml)), "InputBindings")).Cast<object>().ToArray();
		var gestures = bindings.Select(b => GeneratorSweep4RuntimeTests.Prop(b, "Gesture")).ToArray();
		Assert.Equal("LeftClick", GeneratorSweep4RuntimeTests.Prop(gestures[0], "MouseAction").ToString());
		Assert.Equal("None", GeneratorSweep4RuntimeTests.Prop(gestures[0], "Modifiers").ToString());
		Assert.Equal("LeftDoubleClick", GeneratorSweep4RuntimeTests.Prop(gestures[1], "MouseAction").ToString());
		Assert.Equal("Control", GeneratorSweep4RuntimeTests.Prop(gestures[1], "Modifiers").ToString());
		Assert.Equal("SearchCommand", BoundPath(bindings[0], "Command"));
	}

	[Fact]
	public void A_bound_CommandParameter_is_bound_and_a_literal_one_assigned()
	{
		string xaml = Root("<Image><Image.InputBindings>"
			+ "<MouseBinding Command=\"{Binding Open}\" CommandParameter=\"{Binding Id}\" MouseAction=\"LeftClick\"/>"
			+ "</Image.InputBindings></Image>");

		Compile(xaml);
		object binding = OnlyInputBinding(FirstChild(GeneratorSweep4RuntimeTests.Run(xaml)));
		Assert.Equal("Open", BoundPath(binding, "Command"));
		Assert.Equal("Id", BoundPath(binding, "CommandParameter"));
	}

	[Fact]
	public void A_cell_template_image_keeps_its_MouseBinding_with_a_RelativeSource_command()
	{
		string xaml = Root("<StackPanel.Resources><DataTemplate x:Key=\"Clip\">"
			+ "<Image Width=\"24\"><Image.InputBindings><MouseBinding Gesture=\"LeftClick\" Command=\"{Binding "
			+ "DataContext.OpenAttachmentCommand, RelativeSource={RelativeSource Mode=FindAncestor, "
			+ "AncestorType=UserControl}}\"/></Image.InputBindings></Image></DataTemplate></StackPanel.Resources>");

		string code = Compile(xaml);
		Has(code, "InputBindings.Add(");
		Has(code, "RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode"
			+ ".FindAncestor, typeof(System.Windows.Controls.UserControl), 1)");
		Assert.DoesNotContain(Messages(xaml), m => m.StartsWith("Skipped"));
	}

	[Theory]
	[InlineData("Mode=FindAncestor, AncestorType=UserControl")]
	[InlineData("AncestorType={x:Type UserControl}")]
	[InlineData("FindAncestor, AncestorType=UserControl")]
	public void RelativeSource_FindAncestor_takes_a_named_mode_or_none_as_in_WPF(string args)
	{
		string code = Compile(Root("<TextBlock Text=\"{Binding Tag, RelativeSource={RelativeSource " + args + "}}\"/>"));

		Has(code, "RelativeSourceMode.FindAncestor, typeof(System.Windows.Controls.UserControl), 1)");
	}

	[Fact]
	public void Static_commands_keep_the_single_expression_form()
	{
		string code = Compile(Root("<Grid><Grid.InputBindings>"
			+ "<KeyBinding Command=\"ApplicationCommands.Open\" Key=\"F4\" Modifiers=\"Alt\"/>"
			+ "</Grid.InputBindings></Grid>"));

		Has(code, "InputBindings.Add(new global::System.Windows.Input.KeyBinding(");
		Lacks(code, "BindingOperations.SetBinding(");
	}

	[Fact]
	public void A_collection_property_of_a_project_DataGrid_subclass_gets_each_column_added()
	{
		string xaml = Root("<cc:Table><cc:Table.IgnorableColumns><DataGridTextColumn Header=\"id\"/>"
			+ "<DataGridTextColumn Header=\"cid\"/><DataGridTemplateColumn Header=\"main_contact\"/>"
			+ "</cc:Table.IgnorableColumns></cc:Table>");

		Has(Compile(xaml, TableStub), ".IgnorableColumns.Add(");
		object table = FirstChild(GeneratorSweep4RuntimeTests.Run(xaml, TableStub));
		var headers = ((IEnumerable)GeneratorSweep4RuntimeTests.Prop(table, "IgnorableColumns")).Cast<object>()
			.Select(c => GeneratorSweep4RuntimeTests.Prop(c, "Header")).ToArray();
		Assert.Equal(new object[] { "id", "cid", "main_contact" }, headers);
	}

	[Fact]
	public void A_project_property_that_is_not_a_collection_is_still_reported()
	{
		const string stub = "namespace App { public partial class C { } "
			+ "public class Table : System.Windows.Controls.DataGrid { public string Caption { get; set; } } }";
		string xaml = Root("<cc:Table><cc:Table.Caption><DataGridTextColumn Header=\"id\"/></cc:Table.Caption>"
			+ "</cc:Table>");

		Lacks(Gen(xaml, sources: new[] { stub }), ".Caption.Add(");
	}
}
