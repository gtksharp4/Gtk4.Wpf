using System;

namespace Windows.UI.Text;

[Flags]
public enum TextDecorations : uint
{
	None = 0,
	Underline = 1,
	Strikethrough = 2,
}
