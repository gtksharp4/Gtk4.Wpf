using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

public abstract partial class DocumentViewerBase
{
	/// <summary>
	/// Shows the print dialog and prints <see cref="Document"/>. Does nothing without a document or when the dialog
	/// is cancelled.
	/// </summary>
	public void Print() => OnPrintCommand();

	/// <summary>Handles <c>ApplicationCommands.Print</c>.</summary>
	protected virtual void OnPrintCommand()
	{
		var paginator = Document?.DocumentPaginator;
		if (paginator == null)
			return;
		var dialog = new PrintDialog();
		if (dialog.ShowDialog() == true)
			dialog.PrintDocument(paginator, "document");
	}
}
