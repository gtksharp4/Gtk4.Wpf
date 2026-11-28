using System.Xml;

namespace System.Windows.Markup;

/// <summary>How <see cref="XamlWriter"/> writes values that are expressions.</summary>
public enum XamlWriterMode
{
	Value,
	Expression,
}

/// <summary>Carries the output writer and the <see cref="XamlWriterMode"/> to <c>XamlWriter.Save</c>.</summary>
/// <remarks>
/// Gap: the layer's writer always writes bindings and dynamic resources as expressions, whatever the mode.
/// </remarks>
public class XamlDesignerSerializationManager
{
	XamlWriterMode _mode = XamlWriterMode.Value;

	/// <summary>Creates a manager that writes to <paramref name="xmlWriter"/>.</summary>
	public XamlDesignerSerializationManager(XmlWriter xmlWriter) => XmlWriter = xmlWriter;

	/// <summary>The mode; <see cref="XamlWriterMode.Value"/> by default.</summary>
	/// <exception cref="ArgumentException">The value is not a defined mode.</exception>
	public XamlWriterMode XamlWriterMode
	{
		get => _mode;
		set
		{
			if (value != XamlWriterMode.Value && value != XamlWriterMode.Expression)
				throw new ArgumentException("The XamlWriterMode is not valid.", nameof(value));
			_mode = value;
		}
	}

	internal XmlWriter XmlWriter { get; }
}
