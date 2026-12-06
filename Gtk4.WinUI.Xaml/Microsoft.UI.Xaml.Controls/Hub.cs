using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A header and a row (or, with Orientation Vertical, a column) of <see cref="HubSection"/>s that scroll together.
/// <see cref="SectionsInView"/> follows the scroll position and the size of the hub, <see cref="ScrollToSection"/>
/// brings a section to the leading edge, <see cref="SectionHeaders"/> lists the headers of the sections for a zoomed
/// out view. As a view of a <see cref="SemanticZoom"/> it scrolls to the section of the location it is made to show.
/// </summary>
[Markup.ContentProperty(Name = "Sections")]
public partial class Hub : Control, ISemanticZoomInformation
{
	readonly Grid _root = new Grid();
	readonly ContentPresenter _header = new ContentPresenter
	{
		Name = "HeaderHost", Margin = new Thickness(0, 0, 0, 16), Visibility = Visibility.Collapsed,
	};
	readonly ScrollViewer _scroller = new ScrollViewer
	{
		HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
		VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
	};
	readonly StackPanel _panel = new StackPanel { Orientation = Orientation.Horizontal };
	readonly HubSectionCollection _sections;
	readonly HeaderVector _headers = new HeaderVector();
	List<HubSection> _inView = new List<HubSection>();
	HubSectionHeaderClickEventHandler? _headerClick;
	SectionsInViewChangedEventHandler? _inViewChanged;
	bool _defaultApplied;

	public Hub()
	{
		_sections = new HubSectionCollection(OnSectionInserted, OnSectionRemoved);
		_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		Grid.SetRow(_scroller, 1);
		_scroller.Content = _panel;
		_root.Children.Add(_header);
		_root.Children.Add(_scroller);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		HorizontalContentAlignment = HorizontalAlignment.Stretch;
		VerticalContentAlignment = VerticalAlignment.Stretch;
		_scroller.ViewChanged += (s, e) => UpdateSectionsInView();
		_scroller.SizeChanged += (s, e) => UpdateSectionsInView();
		_panel.SizeChanged += (s, e) =>
		{
			ApplyDefaultSection();
			UpdateSectionsInView();
		};
	}

	public static DependencyProperty DefaultSectionIndexProperty { get; } = DependencyProperty.Register(
		nameof(DefaultSectionIndex), typeof(int), typeof(Hub), new PropertyMetadata(-1));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(Hub), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(Hub), new PropertyMetadata(null!));

	public static DependencyProperty IsActiveViewProperty { get; } = DependencyProperty.Register(
		nameof(IsActiveView), typeof(bool), typeof(Hub), new PropertyMetadata(false));

	public static DependencyProperty IsZoomedInViewProperty { get; } = DependencyProperty.Register(
		nameof(IsZoomedInView), typeof(bool), typeof(Hub), new PropertyMetadata(true));

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(Hub), new PropertyMetadata(Orientation.Horizontal));

	public static DependencyProperty SemanticZoomOwnerProperty { get; } = DependencyProperty.Register(
		nameof(SemanticZoomOwner), typeof(SemanticZoom), typeof(Hub), new PropertyMetadata(null!));

	/// <summary>The index of the section the hub scrolls to when it is first laid out; -1 for none.</summary>
	public int DefaultSectionIndex
	{
		get => (int)GetValue(DefaultSectionIndexProperty);
		set => SetValue(DefaultSectionIndexProperty, value);
	}

	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	public bool IsActiveView
	{
		get => (bool)GetValue(IsActiveViewProperty);
		set => SetValue(IsActiveViewProperty, value);
	}

	public bool IsZoomedInView
	{
		get => (bool)GetValue(IsZoomedInViewProperty);
		set => SetValue(IsZoomedInViewProperty, value);
	}

	/// <summary>The direction the sections are laid out in. Default: Horizontal.</summary>
	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	/// <summary>The headers of the sections, in the order of the sections.</summary>
	public IObservableVector<object> SectionHeaders => _headers;

	public IList<HubSection> Sections => _sections;

	/// <summary>The sections that are at least partly inside the viewport, in order.</summary>
	public IList<HubSection> SectionsInView => new List<HubSection>(_inView);

	public SemanticZoom SemanticZoomOwner
	{
		get => (SemanticZoom)GetValue(SemanticZoomOwnerProperty);
		set => SetValue(SemanticZoomOwnerProperty, value);
	}

	/// <summary>Raised when the header of a section with IsHeaderInteractive is tapped.</summary>
	public event HubSectionHeaderClickEventHandler SectionHeaderClick
	{
		add => _headerClick += value;
		remove => _headerClick -= value;
	}

	/// <summary>Raised after the set of sections in the viewport changed.</summary>
	public event SectionsInViewChangedEventHandler SectionsInViewChanged
	{
		add => _inViewChanged += value;
		remove => _inViewChanged -= value;
	}

	/// <summary>Scrolls so that <paramref name="section"/> is at the leading edge (as far as the extent allows).</summary>
	public void ScrollToSection(HubSection section)
	{
		if (section == null) throw new ArgumentNullException(nameof(section));
		if (!ReferenceEquals(section.Owner, this))
			throw new ArgumentException("The section is not in this hub.", nameof(section));
		var origin = section.TransformToVisual(_panel).TransformPoint(new Point(0, 0));
		if (Orientation == Orientation.Horizontal)
			_scroller.ChangeView(origin.X, null, null, true);
		else
			_scroller.ChangeView(null, origin.Y, null, true);
	}

	public void InitializeViewChange()
	{
	}

	public void CompleteViewChange()
	{
	}

	/// <summary>Scrolls to the section of <paramref name="item"/> (a section, or the header of one).</summary>
	public void MakeVisible(SemanticZoomLocation item)
	{
		var section = item?.Item as HubSection ?? _sections.FirstOrDefault(s => item?.Item != null && Equals(s.Header, item.Item));
		if (section != null)
			ScrollToSection(section);
	}

	public void StartViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination)
	{
	}

	public void StartViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination)
	{
	}

	public void CompleteViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination)
	{
	}

	public void CompleteViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination)
	{
	}

	internal ScrollViewer Scroller => _scroller;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == HeaderProperty)
		{
			_header.Content = value!;
			_header.Visibility = value == null ? Visibility.Collapsed : Visibility.Visible;
		}
		else if (dp == HeaderTemplateProperty)
			_header.ContentTemplate = (DataTemplate)value!;
		else if (dp == OrientationProperty)
			ApplyOrientation();
	}

	void ApplyOrientation()
	{
		bool horizontal = Orientation == Orientation.Horizontal;
		_panel.Orientation = Orientation;
		_scroller.HorizontalScrollBarVisibility = horizontal ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
		_scroller.VerticalScrollBarVisibility = horizontal ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
		UpdateSectionsInView();
	}

	internal void RaiseHeaderClick(HubSection section) =>
		_headerClick?.Invoke(this, new HubSectionHeaderClickEventArgs { Section = section });

	internal void OnSectionHeaderChanged(HubSection section)
	{
		int index = _sections.IndexOf(section);
		if (index >= 0)
			_headers.Replace(index, section.Header);
	}

	void OnSectionInserted(int index, HubSection section)
	{
		section.Owner = this;
		section.SizeChanged += OnSectionSizeChanged;
		_panel.Children.Insert(index, section);
		_headers.Insert(index, section.Header);
	}

	void OnSectionRemoved(int index, HubSection section)
	{
		section.Owner = null;
		section.SizeChanged -= OnSectionSizeChanged;
		_panel.Children.RemoveAt(index);
		_headers.RemoveAt(index);
		UpdateSectionsInView();
	}

	void OnSectionSizeChanged(object sender, SizeChangedEventArgs e)
	{
		ApplyDefaultSection();
		UpdateSectionsInView();
	}

	void ApplyDefaultSection()
	{
		int index = DefaultSectionIndex;
		if (_defaultApplied || index < 0 || index >= _sections.Count)
			return;
		var section = _sections[index];
		if (section.ActualWidth <= 0 || section.ActualHeight <= 0 || _scroller.ViewportWidth <= 0)
			return;
		_defaultApplied = true;
		ScrollToSection(section);
	}

	void UpdateSectionsInView()
	{
		bool horizontal = Orientation == Orientation.Horizontal;
		double start = horizontal ? _scroller.HorizontalOffset : _scroller.VerticalOffset;
		double length = horizontal ? _scroller.ViewportWidth : _scroller.ViewportHeight;
		var now = new List<HubSection>();
		if (length > 0)
			foreach (var section in _sections)
			{
				double size = horizontal ? section.ActualWidth : section.ActualHeight;
				if (size <= 0)
					continue;
				var origin = section.TransformToVisual(_panel).TransformPoint(new Point(0, 0));
				double from = horizontal ? origin.X : origin.Y;
				if (from + size > start && from < start + length)
					now.Add(section);
			}
		var added = now.Where(s => !_inView.Contains(s)).ToList();
		var removed = _inView.Where(s => !now.Contains(s)).ToList();
		_inView = now;
		if (added.Count > 0 || removed.Count > 0)
			_inViewChanged?.Invoke(this, new SectionsInViewChangedEventArgs(added, removed));
	}

	/// <summary>The headers of the sections as an observable vector that only the hub changes.</summary>
	sealed class HeaderVector : IObservableVector<object>
	{
		readonly List<object> _items = new List<object>();

		public event VectorChangedEventHandler<object>? VectorChanged;

		public int Count => _items.Count;

		public bool IsReadOnly => true;

		public object this[int index]
		{
			get => _items[index];
			set => throw new NotSupportedException("The headers follow the sections.");
		}

		public void Insert(int index, object item)
		{
			_items.Insert(index, item);
			Raise(CollectionChange.ItemInserted, index);
		}

		public void Replace(int index, object item)
		{
			_items[index] = item;
			Raise(CollectionChange.ItemChanged, index);
		}

		public void RemoveAt(int index)
		{
			_items.RemoveAt(index);
			Raise(CollectionChange.ItemRemoved, index);
		}

		void Raise(CollectionChange change, int index) =>
			VectorChanged?.Invoke(this, new Change(change, (uint)index));

		public int IndexOf(object item) => _items.IndexOf(item);

		void IList<object>.Insert(int index, object item) => throw new NotSupportedException();

		void IList<object>.RemoveAt(int index) => throw new NotSupportedException();

		public void Add(object item) => throw new NotSupportedException();

		public void Clear() => throw new NotSupportedException();

		public bool Contains(object item) => _items.Contains(item);

		public void CopyTo(object[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

		public bool Remove(object item) => throw new NotSupportedException();

		public IEnumerator<object> GetEnumerator() => _items.GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		sealed class Change : IVectorChangedEventArgs
		{
			public Change(CollectionChange change, uint index)
			{
				CollectionChange = change;
				Index = index;
			}

			public CollectionChange CollectionChange { get; }

			public uint Index { get; }
		}
	}
}
