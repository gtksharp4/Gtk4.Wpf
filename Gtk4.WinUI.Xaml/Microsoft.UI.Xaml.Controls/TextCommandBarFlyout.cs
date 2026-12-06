using Microsoft.UI.Xaml.Controls.Primitives;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The command bar flyout of the text controls: Cut, Copy, Paste and Select All as primary commands, acting on the
/// <see cref="TextBox"/> the flyout is shown at. The commands are inserted before any command the app added, once,
/// when the flyout first opens; a target that is
/// not a TextBox gets the bar without effect (RichEditBox and PasswordBox commands are not implemented).
/// </summary>
public class TextCommandBarFlyout : CommandBarFlyout
{
	bool _populated;

	public TextCommandBarFlyout()
	{
		Opening += (s, e) => Populate();
	}

	void Populate()
	{
		if (_populated)
			return;
		_populated = true;
		var commands = new AppBarButton[]
		{
			Command("Cut", Symbol.Cut, t => t.Cut()),
			Command("Copy", Symbol.Copy, t => t.Copy()),
			Command("Paste", Symbol.Paste, t => t.Paste()),
			Command("Select All", Symbol.SelectAll, t => t.SelectAll()),
		};
		for (int i = 0; i < commands.Length; i++)
			PrimaryCommands.Insert(i, commands[i]);
	}

	AppBarButton Command(string label, Symbol symbol, global::System.Action<WpfC.TextBox> act)
	{
		var button = new AppBarButton { Label = label, Icon = new SymbolIcon(symbol) };
		button.Click += (s, e) =>
		{
			if (Target is TextBox box && box.Peer is WpfC.TextBox peer)
				act(peer);
		};
		return button;
	}
}
