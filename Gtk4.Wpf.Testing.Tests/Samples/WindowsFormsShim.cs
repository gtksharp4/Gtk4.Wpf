namespace System.Windows.Forms;

/// <summary>
/// The one Windows Forms member the DocumentSerialization sample calls (the annotation author name). The layer has
/// no Windows Forms, and the converter strips <c>UseWindowsForms</c>, so a project that needs it supplies its own.
/// </summary>
static class SystemInformation
{
	public static string UserName => Environment.UserName;
}
