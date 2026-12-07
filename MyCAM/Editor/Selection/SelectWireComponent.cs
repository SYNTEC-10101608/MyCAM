using System.Collections.Generic;
using System.Windows.Forms;
using MyCAM.Data;
using OCC.AIS;
using OCC.BRepBuilderAPI;
using OCC.ShapeAnalysis;
using OCC.TopAbs;
using OCC.TopExp;
using OCC.TopoDS;
using OCC.TopTools;
using OCCTool;
using OCCViewer;

namespace MyCAM.Editor
{
	/// <summary>
	/// Picking of the free boundary edges of the face groups the host passes, created and started by the host
	/// action. While it runs only the face groups and their boundary edges are shown, a click selects an edge (Ctrl
	/// adds or removes it) and a double click its whole boundary wire. <see cref="SelectDone"/> ends it itself;
	/// otherwise the host ends it. Esc does not end it.
	/// </summary>
	internal class SelectWireComponent : SelectionComponentBase
	{
		class EdgeHandle
		{
			public TopoDS_Edge Edge
			{
				get; set;
			}

			public AIS_Shape AIS
			{
				get; set;
			}
		}

		public SelectWireComponent( DataManager dataManager, Viewer viewer, TreeView treeView, ViewManager viewManager,
			List<TopoDS_Shape> faceGroupList )
			: base( dataManager, viewer, treeView, viewManager )
		{
			// get face group list from select face action
			if( faceGroupList == null || faceGroupList.Count == 0 ) {
				m_FaceGroupList = new List<TopoDS_Shape>();
			}
			else {
				m_FaceGroupList = faceGroupList;
			}

			// init data
			m_EdgeFaceMap = new TopTools_IndexedDataMapOfShapeListOfShape();
			m_EdgeAISPairList = new List<EdgeHandle>();
			m_FreeBoundWireList = new List<List<TopoDS_Edge>>();
			m_FaceGroupAISList = new List<AIS_Shape>();
			m_EdgeHandleToWireMap = new Dictionary<EdgeHandle, List<EdgeHandle>>();

			// collect all free boundary from face group
			foreach( var oneShape in m_FaceGroupList ) {

				// create face AIS
				AIS_Shape faceAIS = SelectViewHelper.CreateFaceAIS( oneShape );
				m_FaceGroupAISList.Add( faceAIS );

				// map edge and face
				TopExp.MapShapesAndAncestors( oneShape, TopAbs_ShapeEnum.TopAbs_EDGE, TopAbs_ShapeEnum.TopAbs_FACE, ref m_EdgeFaceMap );

				// get free boundary on face
				ShapeAnalysis_FreeBounds sfb = new ShapeAnalysis_FreeBounds( oneShape );
				TopoDS_Shape closedWires = sfb.GetClosedWires();
				if( closedWires.IsNull() ) {
					continue;
				}

				// collect all free boundary wires
				TopExp_Explorer allWireExp = new TopExp_Explorer( closedWires, TopAbs_ShapeEnum.TopAbs_WIRE );
				for( ; allWireExp.More(); allWireExp.Next() ) {
					TopoDS_Wire wire = TopoDS.ToWire( allWireExp.Current() );
					List<TopoDS_Edge> oneFreeBoundWire = new List<TopoDS_Edge>();
					List<EdgeHandle> wireHandles = new List<EdgeHandle>();

					// collect all edge
					TopExp_Explorer oneWireExp = new TopExp_Explorer( wire, TopAbs_ShapeEnum.TopAbs_EDGE );
					for( ; oneWireExp.More(); oneWireExp.Next() ) {
						TopoDS_Edge edge = TopoDS.ToEdge( oneWireExp.Current() );
						AIS_Shape aisShape = SelectViewHelper.CreateEdgeAIS( edge );
						EdgeHandle handle = new EdgeHandle() { Edge = edge, AIS = aisShape };
						m_EdgeAISPairList.Add( handle );
						oneFreeBoundWire.Add( edge );
						wireHandles.Add( handle );
					}

					if( oneFreeBoundWire.Count > 0 ) {
						m_FreeBoundWireList.Add( oneFreeBoundWire );

						// create edge handle to wire handle map
						foreach( var handle in wireHandles ) {
							m_EdgeHandleToWireMap[ handle ] = wireHandles;
						}
					}
				}
			}
		}

		protected override void OnStart()
		{
			// clear selection
			m_Viewer.GetAISContext().ClearSelected( true );

			// hide all shape
			m_ViewManager.EraseAll();

			// show element for selction
			ShowElement();
			m_Viewer.UpdateView();
		}

		protected override void OnEnd()
		{
			// clear selection
			m_Viewer.GetAISContext().ClearSelected( true );

			// show all shape
			foreach( var partID in m_DataManager.PartIDList ) {
				if( m_ViewManager.ViewObjectMap[ partID ].Visible == false ) {
					continue;
				}
				m_ViewManager.DisplayPart( partID );
			}
			m_ViewManager.DisplayPaths( m_DataManager.PathIDList );

			// deactive all shape
			m_ViewManager.DeactiveAll();

			// hide element for selection
			HideElement();
			m_Viewer.UpdateView();
		}

		protected override void ViewerMouseClick( MouseEventArgs e )
		{
			if( e.Button == MouseButtons.Left ) {
				if( m_Viewer.GetAISContext().DetectedOwner().IsNull()
						|| m_Viewer.GetAISContext().DetectedOwner().HasSelectable() == false ) {
					if( ( Control.ModifierKeys & Keys.Control ) != Keys.Control ) {
						m_Viewer.GetAISContext().ClearSelected( true );
						SelectionChanged?.Invoke();
					}
					return;
				}
				AIS_InteractiveObject detectedObject = m_Viewer.GetAISContext().DetectedInteractive();
				if( ( Control.ModifierKeys & Keys.Control ) != Keys.Control ) {
					m_Viewer.GetAISContext().ClearSelected( false );
				}
				m_Viewer.GetAISContext().AddOrRemoveSelected( detectedObject, false );
				m_Viewer.UpdateView();
				SelectionChanged?.Invoke();
			}
		}

		protected override void ViewerMouseDoubleClick( MouseEventArgs e )
		{
			if( e.Button == MouseButtons.Left ) {
				if( m_Viewer.GetAISContext().DetectedOwner().IsNull()
					|| m_Viewer.GetAISContext().DetectedOwner().HasSelectable() == false ) {
					return;
				}
				AIS_InteractiveObject detectedObject = m_Viewer.GetAISContext().DetectedInteractive();
				SelectClosedWireFromDetected( detectedObject );
				SelectionChanged?.Invoke();
			}
		}

		protected override void ViewerKeyDown( KeyEventArgs e )
		{
			// Since this action is trigger by Addpath dlg ,no need to leave by Esc
		}

		void SelectClosedWireFromDetected( AIS_InteractiveObject detectedObject )
		{
			// get the edge from the detected AIS object
			AIS_Shape detectedAISShape = AIS_Shape.DownCast( detectedObject );
			if( detectedAISShape == null || detectedAISShape.IsNull() ) {
				return;
			}
			TopoDS_Shape detectedShape = detectedAISShape.Shape();
			if( detectedShape == null || detectedShape.ShapeType() != TopAbs_ShapeEnum.TopAbs_EDGE ) {
				return;
			}
			TopoDS_Edge detectedEdge = TopoDS.ToEdge( detectedShape );

			// find the wire that contains this edge
			List<EdgeHandle> wireHandles = null;
			foreach( var handle in m_EdgeAISPairList ) {
				if( handle.Edge.IsEqual( detectedEdge ) ) {
					m_EdgeHandleToWireMap.TryGetValue( handle, out wireHandles );
					break;
				}
			}
			if( wireHandles == null ) {
				return;
			}

			// clear current selection if Ctrl is not held
			if( ( Control.ModifierKeys & Keys.Control ) != Keys.Control ) {
				m_Viewer.GetAISContext().ClearSelected( false );
			}
			else {
				// undo the single-click toggle on the detected edge
				m_Viewer.GetAISContext().AddOrRemoveSelected( detectedAISShape, false );
			}

			// select all edges that belong to the same wire
			foreach( var handle in wireHandles ) {
				m_Viewer.GetAISContext().AddOrRemoveSelected( handle.AIS, false );
			}
			m_Viewer.UpdateView();
		}

		/// <summary>
		/// With edges selected, pass them to the path list as new paths, one per run of connected edges, and end the
		/// component. <c>DataManager.AddPath</c> checks each run and skips the invalid ones, so no path may be
		/// added.
		/// </summary>
		/// <returns>Null when the edges were passed and the component ended, which does not tell whether a path was
		/// added; otherwise the message to show, with the component still running because no edge is selected.
		/// </returns>
		public string SelectDone(
			double maxDeflection = GeometryTool.DEFAULT_DISCRETE_MAX_DEFLECTION,
			double maxEdgeLength = GeometryTool.DEFAULT_DISCRETE_MAX_LENGTH,
			EDiscretizeMethod discretizeMethod = GeometryTool.DEFAULT_DISCRETIZE_METHOD )
		{
			// get selected edge
			TopTools_MapOfShape extractedEdgeSet = GetSelectedEdge();
			if( extractedEdgeSet.Size() == 0 ) {
				return m_LanguageManager.TryGetString( "NoPathSelected", NO_PATH_SELECTED );
			}

			// series the selected edge if possible
			List<List<TopoDS_Edge>> edgeGroupList = new List<List<TopoDS_Edge>>();
			foreach( var oneFreeBound in m_FreeBoundWireList ) {
				List<List<TopoDS_Edge>> subWire = FindSubWires( oneFreeBound, extractedEdgeSet );
				if( subWire.Count > 0 ) {
					edgeGroupList.AddRange( subWire );
				}
			}

			// pass edge groups directly to AddPath (no wire construction, avoids edge rebuilding)
			m_DataManager.AddPath( edgeGroupList, m_EdgeFaceMap, maxDeflection, maxEdgeLength, discretizeMethod );
			End();
			return null;
		}

		public static List<List<TopoDS_Edge>> FindSubWires( List<TopoDS_Edge> wire, TopTools_MapOfShape extractedEdgeSet )
		{
			var allSubWires = new List<List<TopoDS_Edge>>();
			int n = wire.Count;
			int i = 0;

			while( i < n ) {
				if( extractedEdgeSet.Contains( wire[ i ] ) ) {
					var oneSubWire = new List<TopoDS_Edge>();
					while( i < n && extractedEdgeSet.Contains( wire[ i ] ) ) {
						oneSubWire.Add( wire[ i ] );
						i++;
					}
					allSubWires.Add( oneSubWire );
				}
				else {
					i++;
				}
			}

			// Check for circular join: last run touches end, and first run starts at 0
			if( allSubWires.Count >= 2 &&
				extractedEdgeSet.Contains( wire[ 0 ] ) &&
				extractedEdgeSet.Contains( wire[ n - 1 ] ) ) {
				var first = allSubWires[ 0 ];
				var last = allSubWires[ allSubWires.Count - 1 ];

				// Combine last + first
				var circularWire = new List<TopoDS_Edge>( last );
				circularWire.AddRange( first );

				// Replace runs
				allSubWires[ 0 ] = circularWire;
				allSubWires.RemoveAt( allSubWires.Count - 1 );
			}

			return allSubWires;
		}

		void ShowElement()
		{
			foreach( var faceAIS in m_FaceGroupAISList ) {
				m_Viewer.GetAISContext().Display( faceAIS, false );
				m_Viewer.GetAISContext().Deactivate( faceAIS );
			}
			foreach( var edgeAISPair in m_EdgeAISPairList ) {
				m_Viewer.GetAISContext().Display( edgeAISPair.AIS, false );
				m_Viewer.GetAISContext().Activate( edgeAISPair.AIS, (int)AISActiveMode.Edge );
			}
		}

		void HideElement()
		{
			foreach( var faceAIS in m_FaceGroupAISList ) {
				m_Viewer.GetAISContext().Remove( faceAIS, false );
			}
			foreach( var edgeAISPair in m_EdgeAISPairList ) {
				m_Viewer.GetAISContext().Remove( edgeAISPair.AIS, false );
			}
		}

		TopTools_MapOfShape GetSelectedEdge()
		{
			TopTools_MapOfShape selectedEdgeSet = new TopTools_MapOfShape();
			m_Viewer.GetAISContext().InitSelected();
			while( m_Viewer.GetAISContext().MoreSelected() ) {
				var shape = m_Viewer.GetAISContext().SelectedShape();
				if( shape == null || shape.ShapeType() != TopAbs_ShapeEnum.TopAbs_EDGE ) {
					m_Viewer.GetAISContext().NextSelected();
					continue;
				}
				selectedEdgeSet.Add( TopoDS.ToEdge( shape ) );
				m_Viewer.GetAISContext().NextSelected();
			}
			return selectedEdgeSet;
		}

		List<TopoDS_Edge> GetSelectedEdgeList()
		{
			List<TopoDS_Edge> selectedEdgeList = new List<TopoDS_Edge>();
			m_Viewer.GetAISContext().InitSelected();
			while( m_Viewer.GetAISContext().MoreSelected() ) {
				var shape = m_Viewer.GetAISContext().SelectedShape();
				if( shape == null || shape.ShapeType() != TopAbs_ShapeEnum.TopAbs_EDGE ) {
					m_Viewer.GetAISContext().NextSelected();
					continue;
				}
				selectedEdgeList.Add( TopoDS.ToEdge( shape ) );
				m_Viewer.GetAISContext().NextSelected();
			}
			return selectedEdgeList;
		}

		List<TopoDS_Shape> m_FaceGroupList;
		TopTools_IndexedDataMapOfShapeListOfShape m_EdgeFaceMap;
		List<EdgeHandle> m_EdgeAISPairList;
		List<List<TopoDS_Edge>> m_FreeBoundWireList;
		List<AIS_Shape> m_FaceGroupAISList;
		Dictionary<EdgeHandle, List<EdgeHandle>> m_EdgeHandleToWireMap;

		/// <summary>
		/// The edge selection changed by a click or a double click.
		/// </summary>
		public event System.Action SelectionChanged;

		/// <summary>
		/// Whether at least one edge is selected.
		/// </summary>
		public bool HasSelection => GetSelectedEdge().Size() > 0;

		const string NO_PATH_SELECTED = "[操作提醒]未選取任何路徑";
		readonly LanguageManager.LanguageManager m_LanguageManager =
			new LanguageManager.LanguageManager( "SelectWireComponent" );
	}
}
