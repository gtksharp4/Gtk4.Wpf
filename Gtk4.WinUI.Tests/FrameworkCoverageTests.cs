using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Interop;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Resources;
using Microsoft.UI.Xaml.Settings;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Xunit;
using WpfImaging = System.Windows.Media.Imaging;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Data, interop, markup and framework helper types: custom binding properties, bindable vectors, selection and range
/// info of an items source, {CustomResource}, the resource manager request, frame navigation options, connected
/// animation components and the imaging sources.
/// </summary>
public class FrameworkCoverageTests : GtkTestBase
{
	// ---- ICustomPropertyProvider / IBindableCustomPropertyImplementation --------------------------------------

	sealed class Bag : ICustomPropertyProvider
	{
		public Dictionary<string, object> Values { get; } = new Dictionary<string, object>();

		public Dictionary<int, string> Slots { get; } = new Dictionary<int, string>();

		public Type Type => typeof(Bag);

		public ICustomProperty GetCustomProperty(string name) => Values.ContainsKey(name)
			? new BindableCustomProperty(true, name != "Locked", name, typeof(string), t => Values[name],
				(t, v) => Values[name] = v, null!, null!)
			: null!;

		public ICustomProperty GetIndexedProperty(string name, Type type) => type != typeof(int) ? null!
			: new BindableCustomProperty(true, true, name, typeof(string), null!, null!, (t, i) => Slots[(int)i],
				(t, v, i) => Slots[(int)i] = (string)v);

		public string GetStringRepresentation() => "bag";

		public string Reflected => "reflected";
	}

	sealed class Described : IBindableCustomPropertyImplementation
	{
		public string Hidden = "secret";

		public BindableCustomProperty GetProperty(string name) => name == "Virtual"
			? new BindableCustomProperty(true, true, name, typeof(string), t => ((Described)t).Hidden,
				(t, v) => ((Described)t).Hidden = (string)v, null!, null!)
			: null!;

		public BindableCustomProperty GetProperty(Type indexParameterType) => null!;
	}

	[Fact]
	public void A_custom_property_provider_answers_the_binding_before_reflection()
	{
		Run(() =>
		{
			var bag = new Bag();
			bag.Values["Title"] = "hello";
			bag.Values["Locked"] = "fixed";
			var block = new TextBlock();
			block.SetBinding(TextBlock.TextProperty,
				new Binding { Source = bag, Path = new PropertyPath("Title"), Mode = BindingMode.TwoWay });
			Assert.Equal("hello", block.Text);
			block.Text = "changed";
			Assert.Equal("changed", bag.Values["Title"]);

			var locked = new TextBlock();
			locked.SetBinding(TextBlock.TextProperty,
				new Binding { Source = bag, Path = new PropertyPath("Locked"), Mode = BindingMode.TwoWay });
			locked.Text = "tried";
			Assert.Equal("fixed", bag.Values["Locked"]);
		});
	}

	[Fact]
	public void A_name_the_provider_does_not_describe_falls_back_to_reflection_and_indexers_use_the_provider()
	{
		Run(() =>
		{
			var bag = new Bag();
			bag.Slots[2] = "two";
			var viaReflection = new TextBlock();
			viaReflection.SetBinding(TextBlock.TextProperty, new Binding { Source = bag, Path = new PropertyPath("Reflected") });
			Assert.Equal("reflected", viaReflection.Text);
			var indexed = new TextBlock();
			indexed.SetBinding(TextBlock.TextProperty,
				new Binding { Source = bag, Path = new PropertyPath("[2]"), Mode = BindingMode.TwoWay });
			Assert.Equal("two", indexed.Text);
			indexed.Text = "deux";
			Assert.Equal("deux", bag.Slots[2]);
		});
	}

	[Fact]
	public void IBindableCustomPropertyImplementation_resolves_a_name_without_reflection()
	{
		Run(() =>
		{
			var source = new Described();
			var block = new TextBlock();
			block.SetBinding(TextBlock.TextProperty,
				new Binding { Source = source, Path = new PropertyPath("Virtual"), Mode = BindingMode.TwoWay });
			Assert.Equal("secret", block.Text);
			block.Text = "open";
			Assert.Equal("open", source.Hidden);
		});
	}

	[Fact]
	public void BindableCustomProperty_reports_its_shape_and_refuses_what_it_cannot_do()
	{
		var readOnly = new BindableCustomProperty(true, false, "P", typeof(int), t => 5, null!, null!, null!);
		Assert.True(readOnly.CanRead);
		Assert.False(readOnly.CanWrite);
		Assert.Equal("P", readOnly.Name);
		Assert.Equal(typeof(int), readOnly.Type);
		Assert.Equal(5, readOnly.GetValue(new object()));
		Assert.Throws<InvalidOperationException>(() => readOnly.SetValue(new object(), 1));
		Assert.Throws<InvalidOperationException>(() => readOnly.GetIndexedValue(new object(), 0));
	}

	// ---- IBindableObservableVector ------------------------------------------------------------------------------

	sealed class Args : IVectorChangedEventArgs
	{
		public Args(CollectionChange change, uint index)
		{
			CollectionChange = change;
			Index = index;
		}

		public CollectionChange CollectionChange { get; }

		public uint Index { get; }
	}

	sealed class BindableVector : ArrayList, IBindableObservableVector
	{
		public event BindableVectorChangedEventHandler? VectorChanged;

		public int Subscribers => VectorChanged?.GetInvocationList().Length ?? 0;

		public void Push(object item)
		{
			Add(item);
			VectorChanged?.Invoke(this, new Args(CollectionChange.ItemInserted, (uint)Count - 1));
		}

		public void Pop(int index)
		{
			RemoveAt(index);
			VectorChanged?.Invoke(this, new Args(CollectionChange.ItemRemoved, (uint)index));
		}

		public void Replace(int index, object item)
		{
			this[index] = item;
			VectorChanged?.Invoke(this, new Args(CollectionChange.ItemChanged, (uint)index));
		}

		public void Reload(params object[] items)
		{
			Clear();
			AddRange(items);
			VectorChanged?.Invoke(this, new object());
		}
	}

	[Fact]
	public void An_ItemsSource_that_is_an_IBindableObservableVector_updates_the_list()
	{
		Run(() =>
		{
			var source = new BindableVector { "a", "b" };
			var list = new ListView { ItemsSource = source };
			Assert.Equal(1, source.Subscribers);
			source.Push("c");
			Assert.Equal(new object[] { "a", "b", "c" }, list.Items.ToArray());
			source.Pop(0);
			Assert.Equal(new object[] { "b", "c" }, list.Items.ToArray());
			source.Replace(1, "z");
			Assert.Equal(new object[] { "b", "z" }, list.Items.ToArray());
			source.Reload("x", "y", "w");
			Assert.Equal(new object[] { "x", "y", "w" }, list.Items.ToArray());
			list.ItemsSource = null!;
			Assert.Equal(0, source.Subscribers);
			source.Push("late");
			Assert.Empty(list.Items);
		});
	}

	// ---- ISelectionInfo -------------------------------------------------------------------------------------------

	sealed class SelectableSource : ObservableCollection<object>, ISelectionInfo
	{
		readonly SortedSet<int> _selected = new SortedSet<int>();

		public List<string> Calls { get; } = new List<string>();

		public void Pick(params int[] indexes)
		{
			_selected.Clear();
			foreach (int i in indexes)
				_selected.Add(i);
		}

		public void SelectRange(ItemIndexRange range)
		{
			Calls.Add("select " + range.FirstIndex + "+" + range.Length);
			for (int i = range.FirstIndex; i <= range.LastIndex; i++)
				_selected.Add(i);
		}

		public void DeselectRange(ItemIndexRange range)
		{
			Calls.Add("deselect " + range.FirstIndex + "+" + range.Length);
			for (int i = range.FirstIndex; i <= range.LastIndex; i++)
				_selected.Remove(i);
		}

		public bool IsSelected(int index) => _selected.Contains(index);

		public IReadOnlyList<ItemIndexRange> GetSelectedRanges()
		{
			var ranges = new List<ItemIndexRange>();
			foreach (int i in _selected)
			{
				if (ranges.Count > 0 && ranges[^1].LastIndex == i - 1)
					ranges[^1] = new ItemIndexRange(ranges[^1].FirstIndex, ranges[^1].Length + 1);
				else
					ranges.Add(new ItemIndexRange(i, 1));
			}
			return ranges;
		}
	}

	static SelectableSource Five()
	{
		var source = new SelectableSource();
		foreach (var item in new object[] { "a", "b", "c", "d", "e" })
			source.Add(item);
		return source;
	}

	[Fact]
	public void The_list_takes_its_selection_from_an_ISelectionInfo_source_without_echoing_it_back()
	{
		Run(() =>
		{
			var source = Five();
			source.Pick(1, 2, 4);
			var list = new ListView { SelectionMode = ListViewSelectionMode.Multiple, ItemsSource = source };
			Assert.Equal(new object[] { "b", "c", "e" }, list.SelectedItems.ToArray());
			Assert.Empty(source.Calls);
			source.Pick(0);
			source.Add("f");
			Assert.Equal(new object[] { "a" }, list.SelectedItems.ToArray());
			Assert.Empty(source.Calls);
		});
	}


	[Fact]
	public void The_source_stays_in_step_when_a_SelectionChanged_handler_changes_the_selection_again()
	{
		Run(() =>
		{
			var source = Five();
			var list = new ListView { SelectionMode = ListViewSelectionMode.Single, ItemsSource = source };
			list.SelectedIndex = 1;
			bool moved = false;
			list.SelectionChanged += (s, e) =>
			{
				if (!moved && list.SelectedIndex == 2)
				{
					moved = true;
					list.SelectedIndex = 3;
				}
			};
			list.SelectedIndex = 2;
			Assert.Equal(new object[] { "d" }, list.SelectedItems.ToArray());
			Assert.False(source.IsSelected(1));
			Assert.False(source.IsSelected(2));
			Assert.True(source.IsSelected(3));
			Assert.Single(source.GetSelectedRanges());
		});
	}
	[Fact]
	public void A_change_of_the_selection_is_passed_to_the_source_as_contiguous_ranges()
	{
		Run(() =>
		{
			var source = Five();
			var list = new ListView { SelectionMode = ListViewSelectionMode.Multiple, ItemsSource = source };
			list.SelectedItems.Add("a");
			list.SelectedItems.Add("b");
			list.SelectedItems.Add("d");
			Assert.Equal(new[] { "select 0+1", "select 1+1", "select 3+1" }, source.Calls);
			source.Calls.Clear();
			list.SelectAll();
			Assert.Equal(new[] { "select 2+1", "select 4+1" }, source.Calls);
			source.Calls.Clear();
			list.SelectedItems.Remove("b");
			Assert.Equal(new[] { "deselect 1+1" }, source.Calls);
			Assert.True(source.IsSelected(0));
			Assert.False(source.IsSelected(1));
		});
	}

	// ---- IItemsRangeInfo ---------------------------------------------------------------------------------------------

	sealed class RangeSource : List<string>, IItemsRangeInfo
	{
		public List<(ItemIndexRange Visible, IReadOnlyList<ItemIndexRange> Tracked)> Calls { get; } =
			new List<(ItemIndexRange, IReadOnlyList<ItemIndexRange>)>();

		public bool Disposed { get; private set; }

		public void RangesChanged(ItemIndexRange visibleRange, IReadOnlyList<ItemIndexRange> trackedItems) =>
			Calls.Add((visibleRange, trackedItems));

		public void Dispose() => Disposed = true;
	}

	[Fact]
	public void An_IItemsRangeInfo_source_is_told_the_visible_range_and_disposed_when_replaced()
	{
		Run(() =>
		{
			var source = new RangeSource();
			source.AddRange(Enumerable.Range(0, 80).Select(i => "item " + i));
			var list = new ListView { ItemsSource = source };
			using var harness = new LayoutHarness(list, 200, 200);
			Assert.True(LayoutHarness.Pump(() => source.Calls.Count > 0), "No range was reported.");
			var first = source.Calls[^1];
			Assert.Equal(0, first.Visible.FirstIndex);
			Assert.InRange(first.Visible.Length, 1u, 79u);
			var tracked = Assert.Single(first.Tracked);
			Assert.Equal(0, tracked.FirstIndex);
			Assert.True(tracked.Length >= first.Visible.Length);
			list.ScrollIntoView("item 70");
			Assert.True(LayoutHarness.Pump(() => source.Calls[^1].Visible.LastIndex >= 65),
				"The range did not follow the scroll: " + source.Calls[^1].Visible.FirstIndex);
			var last = source.Calls[^1];
			Assert.True(last.Tracked[0].FirstIndex <= last.Visible.FirstIndex);
			Assert.True(last.Tracked[0].LastIndex >= last.Visible.LastIndex);
			Assert.False(source.Disposed);
			list.ItemsSource = new List<string> { "other" };
			Assert.True(source.Disposed);
		});
	}

	// ---- {CustomResource} ---------------------------------------------------------------------------------------

	const string LoaderCode = @"
using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Resources;
namespace GenApp
{
	public partial class Sample : Page
	{
		public Sample() { InitializeComponent(); }
	}
}";

	sealed class RecordingLoader : CustomXamlResourceLoader
	{
		public List<string> Requests { get; } = new List<string>();

		protected override object GetResource(string resourceId, string objectType, string propertyName, string propertyType)
		{
			Requests.Add(resourceId + "|" + objectType + "|" + propertyName + "|" + propertyType);
			return resourceId == "Number" ? "42" : "text:" + resourceId;
		}
	}

	[Fact]
	public void CustomResource_in_compiled_markup_calls_the_loader_and_converts_the_result()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(
			"<Grid><TextBlock x:Name=\"T\" Text=\"{CustomResource Greeting}\"/><Border x:Name=\"B\" Width=\"{CustomResource Number}\"/></Grid>"),
			LoaderCode);
		var loader = new RecordingLoader();
		Run(() =>
		{
			var previous = CustomXamlResourceLoader.Current;
			CustomXamlResourceLoader.Current = loader;
			try
			{
				var page = (Page)Activator.CreateInstance(type)!;
				Assert.Equal("text:Greeting", ((TextBlock)page.FindName("T")).Text);
				Assert.Equal(42.0, ((Border)page.FindName("B")).Width);
			}
			finally
			{
				CustomXamlResourceLoader.Current = previous;
			}
		});
		Assert.Contains("Greeting|Microsoft.UI.Xaml.Controls.TextBlock|Text|System.String", loader.Requests);
		Assert.Contains(loader.Requests, r => r.StartsWith("Number|Microsoft.UI.Xaml.Controls.Border|Width|System.Double"));
	}

	[Fact]
	public void CustomResource_through_XamlReader_uses_the_loader_and_fails_without_one()
	{
		Run(() =>
		{
			const string xaml = "<TextBlock xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Text=\"{CustomResource Key1}\"/>";
			var previous = CustomXamlResourceLoader.Current;
			try
			{
				CustomXamlResourceLoader.Current = null!;
				Assert.Throws<XamlParseException>(() => XamlReader.Load(xaml));
				CustomXamlResourceLoader.Current = new RecordingLoader();
				Assert.Equal("text:Key1", ((TextBlock)XamlReader.Load(xaml)).Text);
				CustomXamlResourceLoader.Current = new CustomXamlResourceLoader();
				Assert.Throws<XamlParseException>(() => XamlReader.Load(xaml));
			}
			finally
			{
				CustomXamlResourceLoader.Current = previous;
			}
		});
	}

	// ---- ResourceManagerRequested -------------------------------------------------------------------------

	[Fact]
	public void ResourceManagerRequested_supplies_the_manager_x_Uid_lookups_use_and_not_plain_loaders()
	{
		// The x:Uid fallback and the plain loader read the default map, which the store then caches for the process.
		ResourceLoaderTests.EnsureFiles();
		string directory = Path.Combine(AppContext.BaseDirectory, "Strings", "en-US");
		Directory.CreateDirectory(directory);
		File.WriteAllText(Path.Combine(directory, "Cov7Custom.resw"),
			"<root><data name=\"Cov7Uid.Content\"><value>from the custom manager</value></data></root>");
		var type = GeneratedPage.Build(GeneratedPage.Xaml(
			"<StackPanel><Button x:Uid=\"Cov7Uid\" x:Name=\"Btn\" Content=\"markup\"/>"
			+ "<TextBlock x:Uid=\"Cov7Missing\" x:Name=\"Keep\" Text=\"kept\"/></StackPanel>"),
			"namespace GenApp { public partial class Sample : Microsoft.UI.Xaml.Controls.Page "
			+ "{ public Sample() { InitializeComponent(); } } }");
		Run(() =>
		{
			int requests = 0;
			string? plain = null, content = null, keep = null;
			Application.Start(p =>
			{
				var app = new HelloApplication();
				app.ResourceManagerRequested += (s, e) =>
				{
					requests++;
					e.CustomResourceManager = new Microsoft.Windows.ApplicationModel.Resources.ResourceManager("Cov7Custom.resw");
				};
				app.Launched = a =>
				{
					var page = Activator.CreateInstance(type)!;
					object Get(string name) => type.GetField(name, System.Reflection.BindingFlags.Instance
						| System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)!.GetValue(page)!;
					content = (string?)((Button)Get("Btn")).Content;
					keep = ((TextBlock)Get("Keep")).Text;
					plain = new Windows.ApplicationModel.Resources.ResourceLoader().GetString("Cov7Uid.Content");
					a.Exit();
				};
			});
			Assert.Equal("from the custom manager", content);
			Assert.Equal("kept", keep);
			Assert.Equal(1, requests);
			Assert.Equal(string.Empty, plain);
		});
	}

	// ---- Frame.NavigateToType --------------------------------------------------------------------------------------

	sealed class OnePage : Page
	{
	}

	sealed class TwoPage : Page
	{
	}

	sealed class ThreePage : Page
	{
	}

	[Fact]
	public void NavigateToType_honours_the_stack_option_for_one_navigation()
	{
		Run(() =>
		{
			var frame = new Frame();
			Assert.True(frame.NavigateToType(typeof(OnePage), null!, new FrameNavigationOptions()));
			Assert.True(frame.NavigateToType(typeof(TwoPage), null!, new FrameNavigationOptions { IsNavigationStackEnabled = false }));
			Assert.Equal(0, frame.BackStackDepth);
			Assert.Equal(typeof(TwoPage), frame.CurrentSourcePageType);
			Assert.True(frame.NavigateToType(typeof(ThreePage), null!, new FrameNavigationOptions()));
			Assert.Equal(1, frame.BackStackDepth);
			Assert.True(frame.IsNavigationStackEnabled);
			frame.Navigate(typeof(OnePage));
			Assert.Equal(2, frame.BackStackDepth);
		});
	}

	[Fact]
	public void NavigateToType_passes_the_transition_override_and_null_options_mean_no_options()
	{
		Run(() =>
		{
			var frame = new Frame();
			NavigationTransitionInfo? shown = null;
			frame.Navigated += (s, e) => shown = e.NavigationTransitionInfo;
			var custom = new SuppressNavigationTransitionInfo();
			frame.NavigateToType(typeof(OnePage), null!, new FrameNavigationOptions { TransitionInfoOverride = custom });
			Assert.Same(custom, shown);
			frame.NavigateToType(typeof(TwoPage), "p", null!);
			Assert.Equal(1, frame.BackStackDepth);
			Assert.Equal("p", frame.BackStack.Count > 0 ? "p" : "");
		});
	}

	// ---- ConnectedAnimation components ----------------------------------------------------------------------------

	[Fact]
	public void A_custom_animation_component_runs_on_the_destination_when_the_animation_starts()
	{
		Run(() =>
		{
			var service = ConnectedAnimationService.GetForCurrentView();
			var source = new Border();
			var destination = new Border();
			var visual = ElementCompositionPreview.GetElementVisual(destination);
			var fade = visual.Compositor.CreateScalarKeyFrameAnimation();
			fade.InsertKeyFrame(1f, 0.25f);
			fade.Duration = TimeSpan.FromSeconds(30);
			var connected = service.PrepareToAnimate("cov7", source);
			connected.SetAnimationComponent(ConnectedAnimationComponent.CrossFade, fade);
			Assert.Null(visual.TryGetAnimationController("Opacity"));
			Assert.True(connected.TryStart(destination));
			Assert.NotNull(visual.TryGetAnimationController("Opacity"));

			var plain = service.PrepareToAnimate("cov7b", source);
			plain.SetAnimationComponent(ConnectedAnimationComponent.CrossFade, fade);
			plain.SetAnimationComponent(ConnectedAnimationComponent.CrossFade, null!);
			var other = new Border();
			plain.TryStart(other);
			Assert.Null(ElementCompositionPreview.GetElementVisual(other).TryGetAnimationController("Opacity"));
		});
	}

	// ---- imaging sources ---------------------------------------------------------------------------------------------

	[Fact]
	public void SoftwareBitmapSource_shows_a_Bgra8_bitmap_and_clears_on_null_or_dispose()
	{
		Run(() =>
		{
			var pixels = new byte[] { 10, 20, 30, 255, 40, 50, 60, 255 };
			var bitmap = SoftwareBitmap.FromPixels(pixels, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, 2, 1, 96, 96);
			var source = new SoftwareBitmapSource();
			int changes = 0;
			source.PeerSourceChanged += () => changes++;
			source.SetBitmapAsync(bitmap).AsTask().GetAwaiter().GetResult();
			var peer = Assert.IsAssignableFrom<WpfImaging.BitmapSource>(source.PeerSource);
			Assert.Equal((2, 1), (peer.PixelWidth, peer.PixelHeight));
			var shown = new byte[8];
			peer.CopyPixels(shown, 8, 0);
			Assert.Equal(pixels, shown);
			Assert.Equal(1, changes);
			source.SetBitmapAsync(null!).AsTask().GetAwaiter().GetResult();
			Assert.Null(source.PeerSource);
			source.SetBitmapAsync(bitmap).AsTask().GetAwaiter().GetResult();
			source.Dispose();
			Assert.Null(source.PeerSource);
		});
	}

	[Fact]
	public void SoftwareBitmapSource_rejects_formats_it_cannot_show()
	{
		Run(() =>
		{
			var source = new SoftwareBitmapSource();
			var straight = new SoftwareBitmap(BitmapPixelFormat.Bgra8, 1, 1, BitmapAlphaMode.Straight);
			Assert.ThrowsAny<Exception>(() => source.SetBitmapAsync(straight).AsTask().GetAwaiter().GetResult());
			var gray = new SoftwareBitmap(BitmapPixelFormat.Gray8, 1, 1, BitmapAlphaMode.Ignore);
			Assert.ThrowsAny<Exception>(() => source.SetBitmapAsync(gray).AsTask().GetAwaiter().GetResult());
			Assert.Null(source.PeerSource);
		});
	}

	[Fact]
	public void A_SurfaceImageSource_has_its_pixel_size_starts_transparent_and_takes_new_pixels()
	{
		Run(() =>
		{
			var surface = new SurfaceImageSource(3, 2);
			var peer = Assert.IsAssignableFrom<WpfImaging.BitmapSource>(surface.PeerSource);
			Assert.Equal((3, 2), (peer.PixelWidth, peer.PixelHeight));
			var pixels = new byte[24];
			peer.CopyPixels(pixels, 12, 0);
			Assert.All(pixels, b => Assert.Equal(0, b));
			int changes = 0;
			surface.PeerSourceChanged += () => changes++;
			var painted = Enumerable.Repeat((byte)200, 24).ToArray();
			surface.Update(painted);
			Assert.Equal(1, changes);
			var again = new byte[24];
			((WpfImaging.BitmapSource)surface.PeerSource!).CopyPixels(again, 12, 0);
			Assert.Equal(painted, again);
			Assert.Throws<ArgumentException>(() => surface.Update(new byte[4]));
			var image = new Image { Source = surface };
			Assert.Same(surface, image.Source);
			Assert.Throws<ArgumentOutOfRangeException>(() => new SurfaceImageSource(0, 4));
		});
	}

	[Fact]
	public void A_VirtualSurfaceImageSource_beyond_the_render_limit_is_created_but_not_shown()
	{
		Run(() =>
		{
			var small = new VirtualSurfaceImageSource(16, 16, true);
			Assert.IsAssignableFrom<SurfaceImageSource>(small);
			Assert.NotNull(small.PeerSource);
			var huge = new VirtualSurfaceImageSource(200000, 200000);
			Assert.Null(huge.PeerSource);
			huge.Update(Array.Empty<byte>());
			Assert.Null(huge.PeerSource);
		});
	}

	// ---- MediaTransportControls thumbnail ------------------------------------------------------------------------

	static InMemoryRandomAccessStream Png()
	{
		var pixels = new byte[4 * 4 * 4];
		var encoder = new WpfImaging.PngBitmapEncoder();
		encoder.Frames.Add(WpfImaging.BitmapFrame.Create(WpfImaging.BitmapSource.Create(
			4, 4, 96, 96, System.Windows.Media.PixelFormats.Pbgra32, null, pixels, 16)));
		var stream = new InMemoryRandomAccessStream();
		encoder.Save(stream.AsStream());
		stream.Seek(0);
		return stream;
	}

	[Fact]
	public void The_seek_bar_asks_for_a_thumbnail_and_shows_it_while_the_pointer_is_over_it()
	{
		Run(() =>
		{
			var controls = new MediaTransportControls();
			int requests = 0;
			controls.ThumbnailRequested += (s, e) =>
			{
				requests++;
				e.SetThumbnailImage(Png());
			};
			controls.SeekSlider.Maximum = 10;
			using var harness = new LayoutHarness(controls, 400, 120);
			Assert.Null(controls.ThumbnailPopup);
			controls.OnSeekPointerEntered();
			Assert.Equal(1, requests);
			var popup = Assert.IsType<Microsoft.UI.Xaml.Controls.Primitives.Popup>(controls.ThumbnailPopup);
			Assert.True(popup.IsOpen);
			var image = Assert.IsType<Image>(popup.Child);
			Assert.NotNull(image.Source);
			controls.OnSeekPointerExited();
			Assert.False(popup.IsOpen);
		});
	}

	[Fact]
	public void A_deferred_thumbnail_is_shown_once_the_deferral_completes_and_not_after_the_pointer_left()
	{
		Run(() =>
		{
			var controls = new MediaTransportControls();
			var requests = new List<(MediaTransportControlsThumbnailRequestedEventArgs Args, Deferral Held)>();
			controls.ThumbnailRequested += (s, e) => requests.Add((e, e.GetDeferral()));
			controls.SeekSlider.Maximum = 10;
			using var harness = new LayoutHarness(controls, 400, 120);
			// The real pointer events of the seek slider reach the hooks.
			controls.SeekSlider.Peer.SimulateMouseEnterForTest();
			Assert.Single(requests);
			Assert.Null(controls.ThumbnailPopup);
			requests[0].Args.SetThumbnailImage(Png());
			requests[0].Held.Complete();
			Assert.True(controls.ThumbnailPopup!.IsOpen);
			// Leave and come back: the first request is stale, the second one is current.
			controls.SeekSlider.Peer.SimulateMouseLeaveForTest();
			Assert.False(controls.ThumbnailPopup.IsOpen);
			controls.SeekSlider.Peer.SimulateMouseEnterForTest();
			Assert.Equal(2, requests.Count);
			controls.OnSeekPointerExited();
			requests[1].Args.SetThumbnailImage(Png());
			requests[1].Held.Complete();
			Assert.False(controls.ThumbnailPopup.IsOpen);
			// A late completion of an older entry does not show the image either.
			controls.OnSeekPointerEntered();
			Assert.Equal(3, requests.Count);
			requests[0].Args.SetThumbnailImage(Png());
			Assert.False(controls.ThumbnailPopup.IsOpen);
			requests[2].Args.SetThumbnailImage(Png());
			requests[2].Held.Complete();
			Assert.True(controls.ThumbnailPopup.IsOpen);
		});
	}

	[Fact]
	public void A_deferral_completed_inside_the_handler_shows_the_thumbnail_once()
	{
		Run(() =>
		{
			var controls = new MediaTransportControls();
			controls.ThumbnailRequested += (s, e) =>
			{
				var deferral = e.GetDeferral();
				e.SetThumbnailImage(Png());
				deferral.Complete();
			};
			controls.SeekSlider.Maximum = 10;
			using var harness = new LayoutHarness(controls, 400, 120);
			controls.OnSeekPointerEntered();
			var popup = Assert.IsType<Microsoft.UI.Xaml.Controls.Primitives.Popup>(controls.ThumbnailPopup);
			Assert.True(popup.IsOpen);
			var source = ((Image)popup.Child!).Source;
			controls.OnSeekPointerEntered();
			Assert.NotSame(source, ((Image)popup.Child!).Source);
			controls.OnSeekPointerExited();
		});
	}


	// ---- small types ----------------------------------------------------------------------------------------------------

	[Fact]
	public void XamlBinaryWriter_checks_its_arguments_and_reports_that_XBF_is_not_available()
	{
		var none = new List<IRandomAccessStream>();
		Assert.Throws<ArgumentNullException>(() => XamlBinaryWriter.Write(null!, none, null!));
		Assert.Throws<ArgumentException>(() => XamlBinaryWriter.Write(
			new List<IRandomAccessStream> { new InMemoryRandomAccessStream() }, none, new Microsoft.UI.Xaml.XamlTypeInfo.XamlControlsXamlMetaDataProvider()));
	}

	[Fact]
	public void XamlOptionalChanges_records_changes_until_it_is_locked()
	{
		XamlOptionalChanges.ResetForTesting();
		try
		{
			Assert.True(XamlOptionalChanges.EnableChange(XamlChangeId.OptimizeApplyStyles));
			Assert.True(XamlOptionalChanges.IsChangeEnabled(XamlChangeId.OptimizeApplyStyles));
			Assert.False(XamlOptionalChanges.EnableChange(XamlChangeId._Reserved));
			Assert.True(XamlOptionalChanges.DisableChange(XamlChangeId.OptimizeApplyStyles));
			Assert.False(XamlOptionalChanges.IsChangeEnabled(XamlChangeId.OptimizeApplyStyles));
			Assert.False(XamlOptionalChanges.IsLocked());
			Assert.True(XamlOptionalChanges.Lock());
			Assert.True(XamlOptionalChanges.IsLocked());
			Assert.False(XamlOptionalChanges.EnableChange(XamlChangeId.IconNoGridOptimization));
			Assert.False(XamlOptionalChanges.IsChangeEnabled(XamlChangeId.IconNoGridOptimization));
			Assert.False(XamlOptionalChanges.Lock());
		}
		finally
		{
			XamlOptionalChanges.ResetForTesting();
		}
	}

	[Fact]
	public void The_background_event_arguments_count_their_deferrals()
	{
		var entered = new Windows.ApplicationModel.EnteredBackgroundEventArgs();
		Assert.Equal(0, entered.PendingDeferrals);
		var first = entered.GetDeferral();
		var second = entered.GetDeferral();
		Assert.Equal(2, entered.PendingDeferrals);
		first.Complete();
		first.Complete();
		Assert.Equal(1, entered.PendingDeferrals);
		second.Complete();
		Assert.Equal(0, entered.PendingDeferrals);

		bool done = false;
		var operation = new Windows.ApplicationModel.SuspendingOperation(DateTimeOffset.Now.AddSeconds(5), () => done = true);
		var args = new Windows.ApplicationModel.SuspendingEventArgs(operation);
		var deferral = args.SuspendingOperation.GetDeferral();
		Assert.False(done);
		deferral.Complete();
		Assert.True(done);
		SuspendingEventHandler handler = (s, e) => { };
		handler(this, args);
	}

	[Fact]
	public void The_MUX_and_animation_marker_attributes_carry_their_named_values()
	{
		var type = new Microsoft.UI.Xaml.CustomAttributes.MUXPropertyTypeAttribute { value = "Foo" };
		var callback = new Microsoft.UI.Xaml.CustomAttributes.MUXPropertyChangedCallbackAttribute { enable = true };
		Assert.Equal("Foo", type.value);
		Assert.True(callback.enable);
		Assert.NotNull(new IndependentlyAnimatableAttribute());
		Assert.NotNull(new ConditionallyIndependentlyAnimatableAttribute());
		Assert.NotNull(new FullXamlMetadataProviderAttribute());
		Assert.Equal(40014, (int)AutomationTextAttributesEnum.IsItalicAttribute);
		Assert.Equal(1, (int)ApplicationRequiresPointerMode.WhenRequested);
		Assert.Equal(new Microsoft.UI.IconId(7), new Microsoft.UI.IconId { Value = 7 });
	}
}
