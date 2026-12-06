using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MyCAM.Data;
using MyCAM.PathCache;
using OCC.AIS;
using OCC.BRepBuilderAPI;
using OCC.gp;
using OCC.TopAbs;
using OCC.TopoDS;
using OCC.TopTools;
using OCCTool;
using OCCViewer;

namespace MyCAM.Editor
{
	/// <summary>
	/// Picking of the points of one path, created, started and ended by the host action editing that path. The
	/// points are shown as a hidden wire whose vertices can be picked; the subclass decides which points (CAD or CAM).
	/// </summary>
	internal abstract class IndexSelectComponentBase : SelectionComponentBase
	{
		/// <summary>
		/// A point was clicked while running: its index and the vertex clicked. Without an index map (see
		/// <see cref="GetIndexMap"/>) the index is the 0-based position in the subclass's point list. With one, as for
		/// a contour, it is the map's value for the point, not a position in the point list: an original CAD point
		/// index (0 or more), or <see cref="SpecialPointIndex.CLOSED_POINT_INDEX"/> (-1) for the closing end when the
		/// map has one. A point mapped to a generated-point mark
		/// (<see cref="SpecialPointIndex.IsGeneratedPointIndex"/>) is not reported.
		/// </summary>
		public Action<int, TopoDS_Shape> IndexChanged;

		/// <summary>
		/// Builds the points of the path from its data at construction; <see cref="UpdateSelectionPoints"/> builds
		/// them again after the path data changed.
		/// </summary>
		/// <exception cref="ArgumentNullException">Any argument is null, or the path ID is empty.</exception>
		public IndexSelectComponentBase( DataManager dataManager, Viewer viewer, TreeView treeView,
			ViewManager viewManager, string pathID )
			: base( dataManager, viewer, treeView, viewManager )
		{
			if( string.IsNullOrEmpty( pathID ) ) {
				throw new ArgumentNullException( "IndexSelectComponent constructing argument null" );
			}
			m_PathID = pathID;
			RebuildSelectionPoints();
		}

		// Rebuild selection points from the contourCache
		public void UpdateSelectionPoints()
		{
			m_Viewer.GetAISContext().ClearSelected( true );
			HideSelectPoint();

			RebuildSelectionPoints();
			ShowSelectPoint();
		}

		// Transform and rebuild selection points without reloading the contourCache
		public void TranfAndRebuildMap( gp_Trsf trsf, int oriHighLightIdx, out TopoDS_Shape oriHighLightVtx )
		{
			// rebuild transformed vertex map, and get the original vertex for selected index
			oriHighLightVtx = new TopoDS_Shape();
			if( m_PathPointList == null || m_PathPointList.Count == 0 ) {
				return;
			}

			// translate original highlight index to offset index when OriginalIndexMap is available
			if( m_ToCADIndexMap != null ) {
				for( int i = 0; i < m_ToCADIndexMap.Count; i++ ) {
					if( m_ToCADIndexMap[ i ] == oriHighLightIdx ) {
						oriHighLightIdx = i;
						break;
					}
				}
			}
			List<gp_Pnt> newPntList = new List<gp_Pnt>( m_PathPointList.Count );
			foreach( gp_Pnt point in m_PathPointList ) {
				gp_Pnt copyPnt = new gp_Pnt( point.X(), point.Y(), point.Z() );
				copyPnt.Transform( trsf );
				newPntList.Add( copyPnt );
			}
			TopTools_DataMapOfShapeInteger tempVertexMap = new TopTools_DataMapOfShapeInteger();
			BRepBuilderAPI_MakePolygon polygonMaker = new BRepBuilderAPI_MakePolygon();
			for( int i = 0; i < newPntList.Count; i++ ) {
				TopoDS_Vertex vtx = new BRepBuilderAPI_MakeVertex( newPntList[ i ] ).Vertex();
				polygonMaker.Add( vtx );
				if( i == oriHighLightIdx ) {
					oriHighLightVtx = vtx;
				}
				tempVertexMap.Bind( vtx, i );
			}
			if( !polygonMaker.IsDone() ) {
				return;
			}

			HideSelectPoint();
			TopoDS_Wire wire = polygonMaker.Wire();
			m_SelectedPointAIS = new AIS_Shape( wire );
			m_SelectedPointAIS.SetWidth( 1e-3 );
			ShowSelectPoint();
			m_VertexMap = tempVertexMap;
		}

		protected override void OnStart()
		{
			// clear selection
			m_Viewer.GetAISContext().ClearSelected( true );

			// show select point
			ShowSelectPoint();
		}

		protected override void OnEnd()
		{
			// clear selection
			m_Viewer.GetAISContext().ClearSelected( true );

			// hide select point
			HideSelectPoint();
		}

		protected override void ViewerMouseClick( MouseEventArgs e )
		{
			// a component ended by an earlier handler of the same click still receives it
			if( e.Button != MouseButtons.Left || IsRunning == false ) {
				return;
			}
			int? index = GetSelectIndex( out TopoDS_Shape selectedShape );
			if( index == null ) {
				return;
			}
			IndexChanged?.Invoke( index.Value, selectedShape );
		}

		/// <summary>
		/// Whether the shape is one of the points this component offers.
		/// </summary>
		public bool IsPointShape( TopoDS_Shape shape )
		{
			bool isVertex = shape != null && shape.IsNull() == false
				&& shape.ShapeType() == TopAbs_ShapeEnum.TopAbs_VERTEX;
			return isVertex && m_VertexMap != null && m_VertexMap.IsBound( TopoDS.ToVertex( shape ) );
		}

		protected int? GetSelectIndex( out TopoDS_Shape selectedShape )
		{
			selectedShape = new TopoDS_Shape();
			m_Viewer.Select();
			m_Viewer.GetAISContext().InitSelected();
			if( !m_Viewer.GetAISContext().MoreSelected() ) {
				return null;
			}
			selectedShape = m_Viewer.GetAISContext().SelectedShape();
			if( selectedShape == null || selectedShape.IsNull() ) {
				return null;
			}
			if( selectedShape.ShapeType() != TopAbs_ShapeEnum.TopAbs_VERTEX ) {
				m_Viewer.GetAISContext().ClearSelected( false );
				return null;
			}
			TopoDS_Vertex selectedVertex = TopoDS.ToVertex( selectedShape );
			if( m_VertexMap.IsBound( selectedVertex ) == false ) {
				return null;
			}
			int offsetIndex = m_VertexMap.Find( selectedVertex );

			// translate offset index to ori CAD index when OriginalIndexMap is available
			if( m_ToCADIndexMap != null && offsetIndex >= 0 && offsetIndex < m_ToCADIndexMap.Count ) {
				int oriIndex = m_ToCADIndexMap[ offsetIndex ];
				if( SpecialPointIndex.IsGeneratedPointIndex( oriIndex ) ) {
					return null;
				}
				return oriIndex;
			}
			return offsetIndex;
		}

		protected void ShowSelectPoint()
		{
			if( m_SelectedPointAIS == null ) {
				return;
			}
			m_Viewer.GetAISContext().Display( m_SelectedPointAIS, true );
			m_Viewer.GetAISContext().Activate( m_SelectedPointAIS, (int)AISActiveMode.Vertex );
		}

		protected void HideSelectPoint()
		{
			if( m_SelectedPointAIS == null ) {
				return;
			}
			m_Viewer.GetAISContext().Remove( m_SelectedPointAIS, true );
		}

		void RebuildSelectionPoints()
		{
			m_PathPointList = GetPathPointList( m_PathID );
			m_ToCADIndexMap = GetIndexMap( m_PathID );
			m_VertexMap = new TopTools_DataMapOfShapeInteger();
			m_SelectedPointAIS = null;

			MakeSelectPoint();
		}

		void MakeSelectPoint()
		{
			// build wire from cad points
			BRepBuilderAPI_MakePolygon polygonMaker = new BRepBuilderAPI_MakePolygon();

			// add points to the polygon
			for( int i = 0; i < m_PathPointList.Count; i++ ) {
				BRepBuilderAPI_MakeVertex vertexMaker = new BRepBuilderAPI_MakeVertex( m_PathPointList[ i ] );
				polygonMaker.Add( vertexMaker.Vertex() );
				m_VertexMap.Bind( vertexMaker.Vertex(), i );
			}
			if( polygonMaker.IsDone() == false ) {
				return;
			}
			TopoDS_Wire wire = polygonMaker.Wire();
			m_SelectedPointAIS = new AIS_Shape( wire );

			// set invisible
			m_SelectedPointAIS.SetWidth( 1e-3 );
		}

		protected abstract List<gp_Pnt> GetPathPointList( string szPathID );

		/// <summary>
		/// The index to report for each point in the point list; null when the positions in the point list are
		/// reported as they are. A value is an original CAD point index (0 or more) or a mark of
		/// <see cref="SpecialPointIndex"/>: the CAD points of an offset contour include the points the offset generated
		/// (<see cref="SpecialPointIndex.OFFSET_GENERATED_POINT_INDEX"/>, -2), which are never reported; the CAM points
		/// of a closed contour end with the closing point (<see cref="SpecialPointIndex.CLOSED_POINT_INDEX"/>, -1),
		/// which the CAD points do not have.
		/// </summary>
		protected abstract List<int> GetIndexMap( string szPathID );

		protected string m_PathID;
		protected List<gp_Pnt> m_PathPointList;
		List<int> m_ToCADIndexMap;

		// map point on view to index on CAMData
		protected TopTools_DataMapOfShapeInteger m_VertexMap;
		protected AIS_Shape m_SelectedPointAIS;
	}
}
