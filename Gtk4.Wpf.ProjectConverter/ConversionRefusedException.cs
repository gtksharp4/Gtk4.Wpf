namespace Gtk4.Wpf.ProjectConverter;

/// <summary>A project the converter refuses to rewrite; the message is the actionable text for the user.</summary>
internal sealed class ConversionRefusedException : Exception
{
	internal ConversionRefusedException(string message) : base(message)
	{
	}
}
