namespace System.Windows.Controls;

/// <summary>
/// A <see cref="DataGrid"/> column whose cells show a <see cref="DataTemplate"/> of the row item. Cell editing is not
/// supported, so the editing templates are stored only.
/// </summary>
public class DataGridTemplateColumn : DataGridColumn
{
	/// <summary>Identifies <see cref="CellTemplate"/>.</summary>
	public static readonly DependencyProperty CellTemplateProperty = Register(nameof(CellTemplate), typeof(DataTemplate));

	/// <summary>Identifies <see cref="CellTemplateSelector"/>.</summary>
	public static readonly DependencyProperty CellTemplateSelectorProperty =
		Register(nameof(CellTemplateSelector), typeof(DataTemplateSelector));

	/// <summary>Identifies <see cref="CellEditingTemplate"/>.</summary>
	public static readonly DependencyProperty CellEditingTemplateProperty =
		Register(nameof(CellEditingTemplate), typeof(DataTemplate));

	/// <summary>Identifies <see cref="CellEditingTemplateSelector"/>.</summary>
	public static readonly DependencyProperty CellEditingTemplateSelectorProperty =
		Register(nameof(CellEditingTemplateSelector), typeof(DataTemplateSelector));

	static DependencyProperty Register(string name, Type type) =>
		DependencyProperty.Register(name, type, typeof(DataGridTemplateColumn),
			new PropertyMetadata(null, (d, e) => ((DataGridColumn)d).DataGridOwner?.OnColumnDisplayChanged()));

	/// <summary>Gets or sets the template of the cells.</summary>
	public DataTemplate? CellTemplate
	{
		get => (DataTemplate?)GetValue(CellTemplateProperty);
		set => SetValue(CellTemplateProperty, value);
	}

	/// <summary>Gets or sets the selector that picks the template of each cell when <see cref="CellTemplate"/> is null.</summary>
	public DataTemplateSelector? CellTemplateSelector
	{
		get => (DataTemplateSelector?)GetValue(CellTemplateSelectorProperty);
		set => SetValue(CellTemplateSelectorProperty, value);
	}

	/// <summary>Gets or sets the template of a cell being edited. Stored only.</summary>
	public DataTemplate? CellEditingTemplate
	{
		get => (DataTemplate?)GetValue(CellEditingTemplateProperty);
		set => SetValue(CellEditingTemplateProperty, value);
	}

	/// <summary>Gets or sets the selector of the editing template. Stored only.</summary>
	public DataTemplateSelector? CellEditingTemplateSelector
	{
		get => (DataTemplateSelector?)GetValue(CellEditingTemplateSelectorProperty);
		set => SetValue(CellEditingTemplateSelectorProperty, value);
	}

	/// <summary>A template has no text: automation and sorting see an empty cell.</summary>
	internal override string GetCellText(object? item) => string.Empty;

	/// <summary>A <see cref="ContentPresenter"/> of the row item with the cell template (or the selector's pick).</summary>
	protected override FrameworkElement? GenerateElement(DataGridCell cell, object? dataItem) =>
		new ContentPresenter
		{
			Content = dataItem,
			ContentTemplate = CellTemplate,
			ContentTemplateSelector = CellTemplate == null ? CellTemplateSelector : null,
		};
}
