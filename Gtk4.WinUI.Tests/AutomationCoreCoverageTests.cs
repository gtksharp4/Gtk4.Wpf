using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using static Gtk4.WinUI.Tests.Behaviour;

namespace Gtk4.WinUI.Tests;

/// <summary>A peer that shows the protected members the app-set relations and descriptions reach.</summary>
public sealed class ExposedControl : Control
{
	protected override AutomationPeer OnCreateAutomationPeer() => new ExposedPeer(this);
}

public sealed class ExposedPeer : FrameworkElementAutomationPeer
{
	public ExposedPeer(ExposedControl owner) : base(owner)
	{
	}

	public IEnumerable<AutomationPeer> DescribedBy => GetDescribedByCore();

	public IEnumerable<AutomationPeer> FlowsTo => GetFlowsToCore();

	public IEnumerable<AutomationPeer> FlowsFrom => GetFlowsFromCore();

	public IRawElementProviderSimple Provider(AutomationPeer peer) => ProviderFromPeer(peer);

	public AutomationPeer Peer(object provider) => PeerFromProvider((IRawElementProviderSimple)provider);
}

/// <summary>A peer that is in no element: its tree is what the test builds with SetParent and the children.</summary>
public sealed class NodePeer : AutomationPeer, ICustomNavigationProvider
{
	readonly List<AutomationPeer> _children = new List<AutomationPeer>();

	public NodePeer(string name) => Name = name;

	public string Name { get; }

	public bool UseCustomNavigation { get; set; }

	public void Add(NodePeer child)
	{
		_children.Add(child);
		child.SetParent(this);
	}

	public AutomationPeer Resolve(object provider) => PeerFromProvider((IRawElementProviderSimple)provider);

	public object NavigateCustom(AutomationNavigationDirection direction) => "custom " + direction;

	protected override string GetNameCore() => Name;

	protected override IList<AutomationPeer> GetChildrenCore() => _children;

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		UseCustomNavigation && patternInterface == PatternInterface.CustomNavigation ? this : null;
}

public class AutomationCoreCoverageTests : GtkTestBase
{
	static AutomationPeer PeerOf(UIElement element) => FrameworkElementAutomationPeer.CreatePeerForElement(element);

	static IEnumerable<AutomationProperty> IdentifiersOf(Type type) => type
		.GetProperties(BindingFlags.Public | BindingFlags.Static)
		.Where(p => p.PropertyType == typeof(AutomationProperty))
		.Select(p => (AutomationProperty)p.GetValue(null)!);

	static readonly Type[] IdentifierClasses =
	{
		typeof(AutomationElementIdentifiers), typeof(AnnotationPatternIdentifiers), typeof(DockPatternIdentifiers),
		typeof(DragPatternIdentifiers), typeof(DropTargetPatternIdentifiers), typeof(ExpandCollapsePatternIdentifiers),
		typeof(GridItemPatternIdentifiers), typeof(GridPatternIdentifiers), typeof(MultipleViewPatternIdentifiers),
		typeof(RangeValuePatternIdentifiers), typeof(ScrollPatternIdentifiers), typeof(SelectionItemPatternIdentifiers),
		typeof(SelectionPatternIdentifiers), typeof(SpreadsheetItemPatternIdentifiers), typeof(StylesPatternIdentifiers),
		typeof(TableItemPatternIdentifiers), typeof(TablePatternIdentifiers), typeof(TogglePatternIdentifiers),
		typeof(TransformPattern2Identifiers), typeof(TransformPatternIdentifiers), typeof(ValuePatternIdentifiers),
		typeof(WindowPatternIdentifiers),
	};

	[Fact]
	public void Every_identifier_is_a_distinct_UI_Automation_property_with_its_UI_Automation_id()
	{
		var all = IdentifierClasses.SelectMany(IdentifiersOf).ToList();
		Assert.Equal(all.Count, all.Select(p => p.Engine.Id).Distinct().Count());
		Assert.All(all, p => Assert.Same(p.Engine, System.Windows.Automation.AutomationProperty.LookupById(p.Engine.Id)));
		Assert.Equal(30045, ValuePatternIdentifiers.ValueProperty.Engine.Id);
		Assert.Equal(30154, AutomationElementIdentifiers.LevelProperty.Engine.Id);
		Assert.Equal(30069, DockPatternIdentifiers.DockPositionProperty.Engine.Id);
		Assert.Equal(30113, AnnotationPatternIdentifiers.AnnotationTypeIdProperty.Engine.Id);
		Assert.Equal(30147, TransformPattern2Identifiers.MaxZoomProperty.Engine.Id);
		Assert.Equal(-1, ScrollPatternIdentifiers.NoScroll);
	}

	[Fact]
	public void The_element_identifiers_the_engine_owns_are_the_engine_properties()
	{
		Assert.Same(System.Windows.Automation.AutomationElementIdentifiers.CultureProperty,
			AutomationElementIdentifiers.CultureProperty.Engine);
		Assert.Same(System.Windows.Automation.SelectionPatternIdentifiers.SelectionProperty,
			SelectionPatternIdentifiers.SelectionProperty.Engine);
	}

	[Fact]
	public void The_enums_carry_the_values_of_the_projection()
	{
		Assert.Equal(60000, (int)AnnotationType.Unknown);
		Assert.Equal(60022, (int)AnnotationType.CircularReferenceError);
		Assert.Equal(5, (int)DockPosition.None);
		Assert.Equal(2, (int)RowOrColumnMajor.Indeterminate);
		Assert.Equal(6, (int)Microsoft.UI.Xaml.Automation.Text.TextUnit.Document);
		Assert.Equal(1, (int)Microsoft.UI.Xaml.Automation.Text.TextPatternRangeEndpoint.End);
		Assert.Equal(3, (int)AutomationLandmarkType.Main);
		Assert.Equal(4, (int)AutomationNavigationDirection.LastChild);
		Assert.Equal(5, (int)AutomationStructureChangeType.ChildrenReordered);
		Assert.Equal(70015, (int)AutomationStyleId.BulletedList);
		Assert.Equal(4, (int)WindowInteractionState.NotResponding);
		Assert.False(typeof(SynchronizedInputType).IsDefined(typeof(FlagsAttribute), false));
		Assert.Equal(63, Enum.GetValues<SynchronizedInputType>().Sum(v => (int)v));
	}

	[Fact]
	public void An_annotation_carries_its_type_and_the_element_or_peer_of_its_content()
	{
		Run(() =>
		{
			var note = new TextBlock { Text = "note" };
			var annotation = new AutomationAnnotation(AnnotationType.Comment, note);
			Assert.Equal(AnnotationType.Comment, annotation.Type);
			Assert.Same(note, annotation.Element);
			Assert.Equal(AnnotationType.Unknown, new AutomationAnnotation().Type);
			Assert.Null(new AutomationAnnotation(AnnotationType.Footer).Element);
			annotation.Type = AnnotationType.Header;
			Assert.Equal(AnnotationType.Header, (AnnotationType)annotation.GetValue(AutomationAnnotation.TypeProperty));

			var peer = new NodePeer("n");
			var peerAnnotation = new AutomationPeerAnnotation(AnnotationType.Endnote, peer);
			Assert.Same(peer, peerAnnotation.Peer);
			Assert.Equal(AnnotationType.Endnote, peerAnnotation.Type);
			Assert.Equal(AnnotationType.Unknown, new AutomationPeerAnnotation().Type);
		});
	}

	[Fact]
	public void The_relation_lists_belong_to_their_element_and_are_the_same_list_each_time()
	{
		Run(() =>
		{
			var a = new Button();
			var b = new Button();
			var list = AutomationProperties.GetDescribedBy(a);
			Assert.Empty(list);
			Assert.Same(list, AutomationProperties.GetDescribedBy(a));
			list.Add(b);
			Assert.Empty(AutomationProperties.GetDescribedBy(b));
			Assert.Single(AutomationProperties.GetDescribedBy(a));
			Assert.Empty(AutomationProperties.GetFlowsTo(a));
			Assert.Empty(AutomationProperties.GetFlowsFrom(a));
			Assert.Empty(AutomationProperties.GetControlledPeers(a));
			Assert.Empty(AutomationProperties.GetAnnotations(a));
			Assert.Throws<ArgumentNullException>(() => AutomationProperties.GetAnnotations(null!));
		});
	}

	[Fact]
	public void The_peer_reports_the_relations_of_its_element_as_peers()
	{
		Run(() =>
		{
			var owner = new ExposedControl();
			var help = new Button();
			var next = new Button();
			var before = new Button();
			var controlled = new Button();
			var note = new Button();
			AutomationProperties.GetDescribedBy(owner).Add(help);
			AutomationProperties.GetFlowsTo(owner).Add(next);
			AutomationProperties.GetFlowsFrom(owner).Add(before);
			AutomationProperties.GetControlledPeers(owner).Add(controlled);
			AutomationProperties.GetAnnotations(owner).Add(new AutomationAnnotation(AnnotationType.Comment, note));

			var peer = (ExposedPeer)PeerOf(owner);
			Assert.Same(PeerOf(help), Assert.Single(peer.DescribedBy));
			Assert.Same(PeerOf(next), Assert.Single(peer.FlowsTo));
			Assert.Same(PeerOf(before), Assert.Single(peer.FlowsFrom));
			Assert.Same(PeerOf(controlled), Assert.Single(peer.GetControlledPeers()));
			var annotation = Assert.Single(peer.GetAnnotations());
			Assert.Equal(AnnotationType.Comment, annotation.Type);
			Assert.Same(PeerOf(note), annotation.Peer);
		});
	}

	[Fact]
	public void The_controlled_peers_reach_the_engine_tree()
	{
		Run(() =>
		{
			var owner = new Button();
			var controlled = new Button();
			AutomationProperties.GetControlledPeers(owner).Add(controlled);
			var engine = owner.Peer.GetAutomationPeer()!;
			var peers = engine.GetControlledPeers()!;
			Assert.Single(peers);
			Assert.Same(controlled.Peer.GetAutomationPeer(), peers[0]);
		});
	}

	[Fact]
	public void The_defaults_of_a_peer_without_attributes_are_empty()
	{
		Run(() =>
		{
			var peer = PeerOf(new Button());
			Assert.Equal(AutomationLandmarkType.None, peer.GetLandmarkType());
			Assert.Equal(string.Empty, peer.GetLocalizedLandmarkType());
			Assert.Equal(string.Empty, peer.GetFullDescription());
			Assert.False(peer.IsPeripheral());
			Assert.False(peer.IsDataValidForForm());
			Assert.False(peer.IsDialog());
			Assert.Empty(peer.GetControlledPeers());
			Assert.Empty(peer.GetAnnotations());
			Assert.Equal(System.Globalization.CultureInfo.CurrentUICulture.LCID, peer.GetCulture());
			Assert.Equal(-1, peer.GetLevel());
			Assert.Equal(-1, peer.GetPositionInSet());
			Assert.Equal(-1, peer.GetSizeOfSet());
		});
	}

	[Fact]
	public void The_attached_descriptions_are_what_the_peer_answers()
	{
		Run(() =>
		{
			var button = new Button { Content = "x" };
			AutomationProperties.SetFullDescription(button, "Saves the file");
			AutomationProperties.SetLandmarkType(button, AutomationLandmarkType.Search);
			AutomationProperties.SetLocalizedLandmarkType(button, "Suche");
			AutomationProperties.SetIsPeripheral(button, true);
			AutomationProperties.SetIsDataValidForForm(button, true);
			AutomationProperties.SetIsDialog(button, true);
			AutomationProperties.SetCulture(button, 1031);
			AutomationProperties.SetAccessKey(button, "Alt+S");
			AutomationProperties.SetItemType(button, "File");
			AutomationProperties.SetLocalizedControlType(button, "Knopf");
			var peer = PeerOf(button);
			Assert.Equal("Saves the file", peer.GetFullDescription());
			Assert.Equal(AutomationLandmarkType.Search, peer.GetLandmarkType());
			Assert.Equal("Suche", peer.GetLocalizedLandmarkType());
			Assert.True(peer.IsPeripheral());
			Assert.True(peer.IsDataValidForForm());
			Assert.True(peer.IsDialog());
			Assert.Equal(1031, peer.GetCulture());
			Assert.Equal("Alt+S", peer.GetAccessKey());
			Assert.Equal("File", peer.GetItemType());
			Assert.Equal("Knopf", peer.GetLocalizedControlType());
		});
	}

	[Fact]
	public void Level_position_and_size_of_set_win_when_set_and_the_engine_answers_otherwise()
	{
		Run(() =>
		{
			var item = new ListViewItem();
			var peer = PeerOf(item);
			AutomationProperties.SetLevel(item, 3);
			AutomationProperties.SetPositionInSet(item, 2);
			AutomationProperties.SetSizeOfSet(item, 9);
			Assert.Equal(3, peer.GetLevel());
			Assert.Equal(2, peer.GetPositionInSet());
			Assert.Equal(9, peer.GetSizeOfSet());
			// The engine's tree reads the same answers from the peer.
			var engine = item.Peer.GetAutomationPeer()!;
			Assert.Equal(3, engine.GetLevel());
			Assert.Equal(2, engine.GetPositionInSet());
			Assert.Equal(9, engine.GetSizeOfSet());
		});
	}

	[Fact]
	public void The_attached_control_type_replaces_the_peers_own_while_it_is_set()
	{
		Run(() =>
		{
			var button = new Button();
			var peer = PeerOf(button);
			Assert.Equal(AutomationControlType.Button, peer.GetAutomationControlType());
			AutomationProperties.SetAutomationControlType(button, AutomationControlType.Slider);
			Assert.Equal(AutomationControlType.Slider, peer.GetAutomationControlType());
			Assert.Equal(System.Windows.Automation.Peers.AutomationControlType.Slider,
				button.Peer.GetAutomationPeer()!.GetAutomationControlType());
			AutomationProperties.SetAutomationControlType(button, AutomationControlType.Custom);
			Assert.Equal(AutomationControlType.Button, peer.GetAutomationControlType());
		});
	}

	[Fact]
	public void A_disabled_element_throws_the_WinUI_exception_from_its_pattern()
	{
		Run(() =>
		{
			var button = new Button { IsEnabled = false };
			var invoke = (IInvokeProvider)PeerOf(button).GetPattern(PatternInterface.Invoke)!;
			var thrown = Assert.Throws<ElementNotEnabledException>(invoke.Invoke);
			Assert.IsType<System.Windows.Automation.ElementNotEnabledException>(thrown.InnerException);
		});
	}

	[Fact]
	public void The_runtime_ids_generated_are_unique()
	{
		var ids = Enumerable.Range(0, 50).Select(_ => AutomationPeer.GenerateRawElementProviderRuntimeId()).ToList();
		Assert.Equal(50, ids.Select(i => i.Part2).Distinct().Count());
		Assert.All(ids, i => Assert.Equal(0x2Au, i.Part1));
		var made = new RawElementProviderRuntimeId(7, 9);
		Assert.Equal((7u, 9u), (made.Part1, made.Part2));
	}

	[Fact]
	public void Navigate_moves_through_the_tree_set_up_with_SetParent()
	{
		var root = new NodePeer("root");
		var a = new NodePeer("a");
		var b = new NodePeer("b");
		var c = new NodePeer("c");
		root.Add(a);
		root.Add(b);
		root.Add(c);
		Assert.Same(root, a.GetParent());
		Assert.Same(a, root.Resolve(root.Navigate(AutomationNavigationDirection.FirstChild)));
		Assert.Same(c, root.Resolve(root.Navigate(AutomationNavigationDirection.LastChild)));
		Assert.Same(c, root.Resolve(b.Navigate(AutomationNavigationDirection.NextSibling)));
		Assert.Same(a, root.Resolve(b.Navigate(AutomationNavigationDirection.PreviousSibling)));
		Assert.Same(root, root.Resolve(b.Navigate(AutomationNavigationDirection.Parent)));
		Assert.Null(c.Navigate(AutomationNavigationDirection.NextSibling));
		Assert.Null(a.Navigate(AutomationNavigationDirection.PreviousSibling));
		Assert.Null(a.Navigate(AutomationNavigationDirection.FirstChild));
		Assert.Null(root.Navigate(AutomationNavigationDirection.Parent));
	}

	[Fact]
	public void A_peer_that_provides_custom_navigation_answers_navigation_itself()
	{
		var root = new NodePeer("root") { UseCustomNavigation = true };
		root.Add(new NodePeer("a"));
		Assert.Equal("custom FirstChild", root.Navigate(AutomationNavigationDirection.FirstChild));
	}

	[Fact]
	public void SetParent_changes_the_parent_of_an_element_peer()
	{
		Run(() =>
		{
			var peer = PeerOf(new Button());
			var parent = new NodePeer("p");
			peer.SetParent(parent);
			Assert.Same(parent, peer.GetParent());
			Assert.NotNull(peer.EngineOrBridge);
			Assert.Same(parent.EngineOrBridge, peer.EngineOrBridge!.GetParent());
		});
	}

	[Fact]
	public void RawElementProviderRuntimeId_compares_by_value()
	{
		var a = new RawElementProviderRuntimeId(1, 2);
		Assert.True(a == new RawElementProviderRuntimeId(1, 2));
		Assert.True(a != new RawElementProviderRuntimeId(1, 3));
		Assert.Equal(a.GetHashCode(), new RawElementProviderRuntimeId(1, 2).GetHashCode());
	}

	[Fact]
	public void A_provider_stands_for_its_peer()
	{
		Run(() =>
		{
			var owner = new ExposedControl();
			var peer = (ExposedPeer)PeerOf(owner);
			var other = PeerOf(new Button());
			Assert.Same(other, peer.Peer(peer.Provider(other)));
		});
	}

	[Fact]
	public void The_focused_element_of_a_peer_that_is_not_focused_is_none()
	{
		Run(() => Assert.Null(PeerOf(new Button()).GetFocusedElement()));
	}

	[Fact]
	public void The_exceptions_are_the_documented_types_with_their_constructors()
	{
		var inner = new InvalidOperationException();
		Assert.Equal("m", new ElementNotAvailableException("m").Message);
		Assert.Same(inner, new ElementNotAvailableException("m", inner).InnerException);
		Assert.Equal("m", new ElementNotEnabledException("m").Message);
		Assert.Same(inner, new ElementNotEnabledException("m", inner).InnerException);
		Assert.NotEmpty(new ElementNotAvailableException().Message);
		Assert.NotEmpty(new ElementNotEnabledException().Message);
	}
}
