using System;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.UI.Popups;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>PopupMenu over a MenuFlyout, and SoftwareBitmap.CreateCopyFromBuffer.</summary>
public class PopupMenuTests : GtkTestBase, IDisposable
{
	public void Dispose() => PopupMenu.Presenter = null!;

	sealed class Scripted : IPopupMenuPresenter
	{
		public int Choice = -1;
		public Point Point;
		public Rect? Selection;
		public Placement Placement;
		public int Count;

		public System.Threading.Tasks.Task<int> ShowAsync(System.Collections.Generic.IReadOnlyList<IUICommand> commands,
			Point point, Rect? selection, Placement placement)
		{
			Point = point;
			Selection = selection;
			Placement = placement;
			Count = commands.Count;
			return System.Threading.Tasks.Task.FromResult(Choice);
		}
	}

	[Fact]
	public void The_chosen_command_is_the_result_and_its_handler_runs()
	{
		Run(() =>
		{
			var presenter = new Scripted { Choice = 1 };
			PopupMenu.Presenter = presenter;
			IUICommand? invoked = null;
			var menu = new PopupMenu();
			menu.Commands.Add(new UICommand("Cut"));
			var copy = new UICommand("Copy", c => invoked = c, 7);
			menu.Commands.Add(copy);

			var operation = menu.ShowAsync(new Point(3, 4));

			Assert.True(Pump(() => operation.Status == AsyncStatus.Completed));
			Assert.Same(copy, operation.GetResults());
			Assert.Same(copy, invoked);
			Assert.Equal(new Point(3, 4), presenter.Point);
			Assert.Equal(2, presenter.Count);
		});
	}

	[Fact]
	public void A_dismissed_menu_gives_null_and_runs_nothing()
	{
		Run(() =>
		{
			PopupMenu.Presenter = new Scripted { Choice = -1 };
			bool ran = false;
			var menu = new PopupMenu();
			menu.Commands.Add(new UICommand("Cut", c => ran = true));

			var operation = menu.ShowAsync(new Point(0, 0));

			Assert.True(Pump(() => operation.Status == AsyncStatus.Completed));
			Assert.Null(operation.GetResults());
			Assert.False(ran);
		});
	}

	[Fact]
	public void A_menu_holds_at_most_six_commands_and_no_null()
	{
		var menu = new PopupMenu();
		for (int i = 0; i < 5; i++)
			menu.Commands.Add(new UICommand("c" + i));
		menu.Commands.Add(new UICommandSeparator());
		Assert.Throws<InvalidOperationException>(() => menu.Commands.Add(new UICommand("seventh")));
		Assert.Throws<ArgumentNullException>(() => new PopupMenu().Commands.Add(null!));
	}

	[Fact]
	public void A_selection_gives_the_exclusion_rect_and_the_edge_for_the_placement()
	{
		Run(() =>
		{
			var presenter = new Scripted();
			PopupMenu.Presenter = presenter;
			var menu = new PopupMenu();
			menu.Commands.Add(new UICommand("Copy"));
			var selection = new Rect(10, 20, 30, 40);

			_ = menu.ShowForSelectionAsync(selection);
			Assert.Equal(new Point(10, 60), presenter.Point);
			Assert.Equal(selection, presenter.Selection);

			_ = menu.ShowForSelectionAsync(selection, Placement.Above);
			Assert.Equal(new Point(10, 20), presenter.Point);
			Assert.Equal(Placement.Above, presenter.Placement);

			_ = menu.ShowForSelectionAsync(selection, Placement.Right);
			Assert.Equal(new Point(40, 20), presenter.Point);
		});
	}

	[Fact]
	public void The_flyout_presenter_lists_the_commands_and_a_click_chooses_one()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var presenter = new FlyoutPopupMenuPresenter();
			PopupMenu.Presenter = presenter;
			string? chosen = null;
			var menu = new PopupMenu();
			menu.Commands.Add(new UICommand("Cut"));
			menu.Commands.Add(new UICommandSeparator());
			menu.Commands.Add(new UICommand("Copy", c => chosen = c.Label));

			var operation = menu.ShowAsync(new Point(20, 20));

			var flyout = presenter.Shown!;
			Assert.Equal(3, flyout.Items.Count);
			Assert.IsType<MenuFlyoutSeparator>(flyout.Items[1]);
			Assert.Equal("Copy", ((MenuFlyoutItem)flyout.Items[2]).Text);
			Assert.True(flyout.IsOpen);
			((MenuFlyoutItem)flyout.Items[2]).ButtonPeer.AutomationClick();
			Assert.True(Pump(() => operation.Status == AsyncStatus.Completed));
			Assert.Equal("Copy", operation.GetResults().Label);
			Assert.Equal("Copy", chosen);
			Assert.False(flyout.IsOpen);
		});
	}

	[Fact]
	public void Closing_the_flyout_without_a_click_dismisses_the_menu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var presenter = new FlyoutPopupMenuPresenter();
			PopupMenu.Presenter = presenter;
			var menu = new PopupMenu();
			menu.Commands.Add(new UICommand("Cut"));

			var operation = menu.ShowAsync(new Point(20, 20));
			presenter.Shown!.Hide();

			Assert.True(Pump(() => operation.Status == AsyncStatus.Completed));
			Assert.Null(operation.GetResults());
		});
	}

	[Fact]
	public void CreateCopyFromBuffer_copies_the_bytes_into_a_new_bitmap()
	{
		Run(() =>
		{
			var bytes = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 99, 99 };
			var bitmap = SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(), BitmapPixelFormat.Bgra8, 2, 1);

			Assert.Equal(2, bitmap.PixelWidth);
			Assert.Equal(1, bitmap.PixelHeight);
			Assert.Equal(BitmapAlphaMode.Premultiplied, bitmap.BitmapAlphaMode);
			var back = new Windows.Storage.Streams.Buffer(8);
			bitmap.CopyToBuffer(back);
			Assert.Equal(bytes.Take(8), back.ToArray());
			bytes[0] = 42;
			bitmap.CopyToBuffer(back);
			Assert.Equal(1, back.ToArray()[0]);
		});
	}

	[Fact]
	public void CopyFromBuffer_refuses_a_short_buffer_and_a_read_only_view()
	{
		Run(() =>
		{
			var bitmap = new SoftwareBitmap(BitmapPixelFormat.Bgra8, 2, 2);
			Assert.Throws<ArgumentException>(() => bitmap.CopyFromBuffer(new byte[4].AsBuffer()));
			Assert.Throws<ArgumentNullException>(() => SoftwareBitmap.CreateCopyFromBuffer(null!, BitmapPixelFormat.Bgra8, 1, 1));
			Assert.Throws<InvalidOperationException>(() => bitmap.GetReadOnlyView().CopyFromBuffer(new byte[16].AsBuffer()));
		});
	}
}
