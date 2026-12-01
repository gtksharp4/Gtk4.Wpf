using System;
using System.ComponentModel;
using System.Data;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>
/// As in WPF, a view model may raise PropertyChanged on a worker thread (CRM's Cockpit sets its contact persons from
/// a Task.Run continuation): the bound control is updated on the UI thread, not on the worker (which corrupted the
/// GTK grid: a cell in the header row, a row missing its cell).
/// </summary>
public class BindingCrossThreadTests : WpfGtkTestBase
{
	sealed class Vm : INotifyPropertyChanged
	{
		object? _value;
		public event PropertyChangedEventHandler? PropertyChanged;

		public object? Value
		{
			get => _value;
			set
			{
				_value = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
			}
		}
	}

	static DataView Rows(params string[] names)
	{
		var table = new DataTable();
		table.Columns.Add("forename", typeof(string));
		foreach (var name in names) table.Rows.Add(name);
		return table.DefaultView;
	}

	[Fact]
	public void A_PropertyChanged_raised_on_a_worker_updates_the_target_on_the_UI_thread() => Run(() =>
	{
		var vm = new Vm();
		var grid = new DataGrid { DataContext = vm };
		grid.SetBinding(DataGrid.ItemsSourceProperty, new Binding(nameof(Vm.Value)));
		var win = new WpfWindow { Width = 300, Height = 200, Content = grid };
		int uiThread = Environment.CurrentManagedThreadId;
		int? updatedOn = null;
		grid.AddChangeHook(DataGrid.ItemsSourceProperty, (_, _) => updatedOn = Environment.CurrentManagedThreadId);
		// The bridge Application.Run installs: the GTK thread is the dispatcher thread, BeginInvoke posts to GLib.
		var isOn = Dispatcher.IsOnDispatcherThread;
		var begin = Dispatcher.BeginInvokePriorityAction;
		Dispatcher.IsOnDispatcherThread = () => Environment.CurrentManagedThreadId == uiThread;
		Dispatcher.BeginInvokePriorityAction = Application.PostToMainLoop;
		try
		{
			win.Show();
			Assert.True(GtkPump.Until(() => grid.Widget.IsMapped), "never mapped");

			var rows = Rows("Carlos", "Carla");
			var worker = new Thread(() => vm.Value = rows);
			worker.Start();
			worker.Join();

			Assert.True(GtkPump.Until(() => ReferenceEquals(grid.ItemsSource, rows)), "never updated");
			Assert.Equal(uiThread, updatedOn);
			Assert.Equal(2, grid.Items.Count);
		}
		finally
		{
			win.Close();
			Dispatcher.IsOnDispatcherThread = isOn;
			Dispatcher.BeginInvokePriorityAction = begin;
		}
	});
}
