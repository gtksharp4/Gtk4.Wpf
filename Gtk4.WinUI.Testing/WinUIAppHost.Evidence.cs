using System;
using System.IO;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using Gtk4.Wpf.Testing;
using Microsoft.UI.Xaml;

namespace Gtk4.WinUI.Testing;

public sealed partial class WinUIAppHost
{
	/// <summary>Where <see cref="SaveEvidence"/> writes: the same directory as the WPF driver (<c>WPF_UI_EVIDENCE_DIR</c>).</summary>
	public static string EvidenceDirectory
	{
		get => WpfAppHost.EvidenceDirectory;
		set => WpfAppHost.EvidenceDirectory = value;
	}

	/// <summary>PNG bytes of <paramref name="element"/> (the main window by default), rendered by GTK.</summary>
	public byte[] Screenshot(AutomationElement? element = null) => GtkThread.Invoke(() =>
	{
		var target = element == null ? Window.Peer
			: element.Peer is UIElementAutomationPeer peer ? peer.Owner
			: throw new ArgumentException("The element is not backed by an element.", nameof(element));
		return GtkSnapshot.ToPng(target.Widget);
	});

	/// <summary>Saves <see cref="Screenshot"/> as <c>{name}.png</c> in <see cref="EvidenceDirectory"/>.</summary>
	public string SaveScreenshot(string name, AutomationElement? element = null)
	{
		string path = WpfAppHost.EvidencePath(name, ".png");
		File.WriteAllBytes(path, Screenshot(element));
		return path;
	}

	/// <summary>Writes the automation tree dump and a PNG of the main window; returns the file paths.</summary>
	public string[] SaveEvidence(string name)
	{
		string tree = WpfAppHost.EvidencePath(name, ".tree.txt");
		File.WriteAllText(tree, DumpTree());
		try { return new[] { tree, SaveScreenshot(name) }; }
		catch (Exception e) when (e is InvalidOperationException || e is DllNotFoundException
			|| e is EntryPointNotFoundException)
		{
			// A window that is gone or a GTK build without the snapshot API still leaves the tree behind.
			File.WriteAllText(WpfAppHost.EvidencePath(name, ".screenshot-error.txt"), e.Message);
			return new[] { tree };
		}
	}
}
