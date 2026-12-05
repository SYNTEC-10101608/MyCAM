using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.PathCache;
using OCC.AIS;
using OCC.Aspect;
using OCC.BRepBuilderAPI;
using OCC.Prs3d;
using OCC.Quantity;
using OCC.TopoDS;
using OCCTool;
using OCCViewer;

namespace MyCAM.Editor
{
	internal class SplitPathAction : EditActionBase
	{
		public SplitPathAction( DataManager dataManager, Viewer viewer, TreeView treeView, ViewManager viewManager, string szPathID, SelectPathComponent pathIndexAction )
			: base( dataManager )
		{
			m_Viewer = viewer;
			m_TreeView = treeView;
			m_ViewManager = viewManager;
			m_PathIndexAction = pathIndexAction;
			m_szPathID = szPathID;
		}

		public override EditActionType ActionType => EditActionType.SplitPath;

		public override void Start()
		{
			base.Start();

			m_Dlg = new SplitPathDlg();
			m_Dlg.SplitRequested += OnSplit;
			m_Dlg.Cancel += End;
			m_Dlg.Show( MyApp.MainForm );

			m_PathIndexAction.AddLockedPaths( CreateLockList() );
			m_PathIndexAction.Start();
			m_PathIndexAction.SelectionChange += OnPathIndexChanged;
			m_PathIndexAction.EnterSingleSelectMode();

			SelectPath( m_szPathID );

			UpdateDialogState();
		}

		private List<string> CreateLockList()
		{
			List<string> lockList = new List<string>();
			foreach( string szPathID in m_DataManager.PathIDList ) {
				if( !DataGettingHelper.GetPathType( szPathID, out PathType type ) || !( type is PathType.Contour ) ) {
					lockList.Add( szPathID );
				}
			}
			return lockList;
		}

		public override void End()
		{
			m_PathIndexAction.SelectionChange -= OnPathIndexChanged;
			DeactivatePointSelection();
			m_PathIndexAction.ExitSingleSelectMode();
			m_PathIndexAction.End();

			if( m_Dlg != null ) {
				m_Dlg.SplitRequested -= OnSplit;
				m_Dlg.Cancel -= End;
				m_Dlg.Close();
				m_Dlg = null;
			}

			base.End();
		}

		#region Path Selection

		private void OnPathIndexChanged()
		{
			List<string> pathIDList = m_PathIndexAction.GetSelectedIDs();
			if( pathIDList.Count != 1 || pathIDList.First() == m_szPathID ) {
				return;
			}
			SelectPath( pathIDList.First() );
		}

		private void SelectPath( string szPathID )
		{
			ClearCurrentPath();

			if( !TryChangePath( szPathID ) ) {
				m_PathIndexAction.ClearSelection();
				return;
			}

			ActivatePointSelection();
			UpdateDialogState();
		}

		private bool TryChangePath( string szPathID )
		{
			if( szPathID == null ) {
				return false;
			}

			string szPathName = m_DataManager.GetPathName( szPathID );

			// validate new path (contour only)
			if( !DataGettingHelper.GetPathType( szPathID, out PathType pathType ) || pathType != PathType.Contour ) {
				string szMessage = string.Format( m_LanguageManager.TryGetString( "NotContourPath", NOT_CONTOUR_PATH ), szPathName );
				MyApp.Logger.ShowOnLogPanel( szMessage, MyApp.NoticeType.Warning );
				return false;
			}

			// init data for current path
			if( !DataGettingHelper.GetGeomDataByID( szPathID, out IGeomData geomData ) ) {
				string szMessage = string.Format( m_LanguageManager.TryGetString( "CannotGetPathGeomInfo", CANNOT_GET_PATH_GEOM_INFO ), szPathName );
				MyApp.Logger.ShowOnLogPanel( szMessage, MyApp.NoticeType.Warning );
				return false;
			}

			// init data for current path
			if( !DataGettingHelper.GetContourCacheByID( szPathID, out ContourCache pathCache ) ) {
				string szMessage = string.Format( m_LanguageManager.TryGetString( "CannotGetPathGeomInfo", CANNOT_GET_PATH_GEOM_INFO ), szPathName );
				MyApp.Logger.ShowOnLogPanel( szMessage, MyApp.NoticeType.Warning );
				return false;
			}

			m_szPathID = szPathID;
			m_GeomData = geomData as ContourGeomData;
			m_ContourCache = pathCache;

			return true;
		}

		private void ClearCurrentPath()
		{
			DeactivatePointSelection();
			m_szPathID = null;
			m_GeomData = null;
			UpdateDialogState();
		}

		#endregion

		#region Point Selection

		private void ActivatePointSelection()
		{
			m_PathIndexAction.ExcludeFromSelection( m_szPathID );
			m_PointIndexAction = new CAMIndexSelectComponent( m_DataManager, m_Viewer, m_TreeView, m_ViewManager, m_szPathID );
			m_PointIndexAction.IndexChanged += OnPointIndexChanged;
			m_PointIndexAction.Start();
		}

		private void DeactivatePointSelection()
		{
			ClearSelectedPoints();

			if( m_PointIndexAction != null ) {
				m_PointIndexAction.IndexChanged -= OnPointIndexChanged;
				m_PointIndexAction.End();
				m_PointIndexAction = null;

				m_PathIndexAction.RestoreFromExclusion( m_szPathID );
			}
		}

		private void OnPointIndexChanged( int nIndex, TopoDS_Shape selectedVertex )
		{
			m_Viewer.GetAISContext().ClearSelected( true );
			if( SpecialPointIndex.IsClosedPointIndex( nIndex ) ) {
				nIndex = m_ContourCache.MainPathPointList.First().InitPathIndex;
			}

			if( m_GeomData == null || nIndex < 0 || nIndex >= m_GeomData.CADPointList.Count ) {
				return;
			}

			if( !m_GeomData.IsClosed && ( nIndex == 0 || nIndex == m_GeomData.CADPointList.Count - 1 ) ) {
				string szMessage = m_LanguageManager.TryGetString( "EndpointNotAllowed", ENDPOINT_NOT_ALLOWED );
				MyApp.Logger.ShowOnLogPanel( szMessage, MyApp.NoticeType.Hint );
				return;
			}

			if( m_SelectedPointMap.TryGetValue( nIndex, out AIS_Shape highlight ) ) {
				m_Viewer.GetAISContext().Remove( highlight, false );
				m_SelectedPointMap.Remove( nIndex );
			}
			else {
				if( m_GeomData.IsClosed && nIndex == m_ContourCache.MainPathPointList.First().InitPathIndex ) {
					TopoDS_Vertex startVertex = new BRepBuilderAPI_MakeVertex( m_ContourCache.MainPathPointList.First().Point ).Vertex();
					TopoDS_Vertex endVertex = new BRepBuilderAPI_MakeVertex( m_ContourCache.MainPathPointList.Last().Point ).Vertex();
					selectedVertex = ShapeTool.MakeCompound( new List<TopoDS_Shape> { startVertex, endVertex } );
				}

				highlight = new AIS_Shape( selectedVertex );
				Prs3d_PointAspect pointAspect = new Prs3d_PointAspect( SELECTED_POINT_TYPE,
					new Quantity_Color( SELECTED_POINT_COLOR ), SELECTED_POINT_SCALE );
				highlight.Attributes().SetPointAspect( pointAspect );

				m_Viewer.GetAISContext().Display( highlight, false );
				m_Viewer.GetAISContext().Deactivate( highlight );

				m_SelectedPointMap.Add( nIndex, highlight );
			}

			UpdateDialogState();
			m_Viewer.UpdateView();
		}

		private void ClearSelectedPoints()
		{
			foreach( AIS_Shape highlight in m_SelectedPointMap.Values ) {
				m_Viewer.GetAISContext().Remove( highlight, false );
			}
			m_SelectedPointMap.Clear();
			m_Viewer.UpdateView();
		}

		#endregion

		#region Dialog Handling

		private void UpdateDialogState()
		{
			if( m_Dlg == null ) {
				return;
			}

			if( m_GeomData == null ) {
				m_Dlg.SetPathCount( null, false );
				return;
			}

			if( !HasEnoughSplitPoints() ) {
				m_Dlg.SetPathCount( 1, false );
				return;
			}

			int nSelectedCount = m_SelectedPointMap.Count;
			int nPathCount = m_GeomData.IsClosed ? nSelectedCount : nSelectedCount + 1;
			m_Dlg.SetPathCount( nPathCount, true );
		}

		private bool HasEnoughSplitPoints()
		{
			int nRequiredCount = m_GeomData.IsClosed ? 2 : 1;
			return m_SelectedPointMap.Count >= nRequiredCount;
		}

		private void OnSplit()
		{
			if( m_GeomData == null || m_szPathID == null ) {
				return;
			}

			if( !HasEnoughSplitPoints() ) {
				return;
			}

			string szOldPathID = m_szPathID;
			List<ContourGeomData> geomDataList = null;
			try {
				geomDataList = BuildSplitGeometry();
			}
			catch( Exception ex ) {
				string szMessage = string.Format( m_LanguageManager.TryGetString( "SplitFailed", SPLIT_FAILED ), ex.Message );
				MyApp.Logger.ShowOnLogPanel( szMessage, MyApp.NoticeType.Warning );
				return;
			}
			int nStartSegmentIndex = GetStartSegmentIndex();

			// the editor selects the segment taking over the path, and this action goes on with it
			ClearCurrentPath();
			m_DataManager.ReplacePath( szOldPathID, geomDataList, nStartSegmentIndex );
		}

		// the segment that holds the start point of the path, in the order of the split geometry
		private int GetStartSegmentIndex()
		{
			int nStartIndex = m_ContourCache.MainPathPointList.First().InitPathIndex;
			List<int> splitIndexList = m_SelectedPointMap.Keys.OrderBy( nIndex => nIndex ).ToList();

			// closed path: segment i runs from split point i to the next one and wraps after the last
			if( m_GeomData.IsClosed ) {
				int nLastBeforeStart = splitIndexList.FindLastIndex( nIndex => nIndex <= nStartIndex );
				return nLastBeforeStart >= 0 ? nLastBeforeStart : splitIndexList.Count - 1;
			}

			// open path: segment i ends at split point i, the last segment at the end point
			int nSegmentIndex = splitIndexList.FindIndex( nIndex => nStartIndex < nIndex );
			return nSegmentIndex >= 0 ? nSegmentIndex : splitIndexList.Count;
		}

		#endregion

		private List<ContourGeomData> BuildSplitGeometry()
		{
			ContourGeomData source = m_GeomData;
			List<int> splitIndexList = m_SelectedPointMap.Keys.OrderBy( nIndex => nIndex ).ToList();
			List<ContourGeomData> geomDataList = new List<ContourGeomData>();

			// closed path splits between points and wraps back to the first point
			if( source.IsClosed ) {
				for( int i = 0; i < splitIndexList.Count; i++ ) {
					int nNextIndex = ( i + 1 ) % splitIndexList.Count;
					geomDataList.Add( BuildSegment( source, splitIndexList[ i ], splitIndexList[ nNextIndex ] ) );
				}
				return geomDataList;
			}

			// open path splits between endpoints and selected points
			splitIndexList.Insert( 0, 0 );
			splitIndexList.Add( source.CADPointList.Count - 1 );
			for( int i = 1; i < splitIndexList.Count; ++i ) {
				geomDataList.Add( BuildSegment( source, splitIndexList[ i - 1 ], splitIndexList[ i ] ) );
			}

			return geomDataList;
		}

		private ContourGeomData BuildSegment( ContourGeomData source, int nStartIndex, int nEndIndex )
		{
			List<CADPoint> cadPointList = new List<CADPoint>();
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			int nPointCount = source.CADPointList.Count;

			for( int nIndex = nStartIndex; ; nIndex = ( nIndex + 1 ) % nPointCount ) {
				CADPoint sourcePoint = source.CADPointList[ nIndex ];
				bool isEndPoint = nIndex == nEndIndex;
				bool hasConnection = source.ConnectPointMap.TryGetValue( sourcePoint, out CADPoint incomingPoint );

				// segment ending at a junction uses the incoming edge's vectors
				CADPoint cadPoint = ( isEndPoint && hasConnection ) ? incomingPoint.Clone() : sourcePoint.Clone();
				cadPointList.Add( cadPoint );
				if( nIndex != nStartIndex && !isEndPoint && hasConnection ) {
					connectPointMap.Add( cadPoint, incomingPoint.Clone() );
				}
				if( isEndPoint ) {
					break;
				}
			}
			return new ContourGeomData( cadPointList, connectPointMap, false );
		}

		private const Aspect_TypeOfMarker SELECTED_POINT_TYPE = Aspect_TypeOfMarker.Aspect_TOM_BALL;
		private const Quantity_NameOfColor SELECTED_POINT_COLOR = Quantity_NameOfColor.Quantity_NOC_GREEN;
		private const float SELECTED_POINT_SCALE = 3.0f;

		private readonly Viewer m_Viewer;
		private readonly TreeView m_TreeView;
		private readonly ViewManager m_ViewManager;

		private SplitPathDlg m_Dlg;

		private readonly SelectPathComponent m_PathIndexAction;
		private string m_szPathID;
		private ContourGeomData m_GeomData;
		private ContourCache m_ContourCache;

		private CAMIndexSelectComponent m_PointIndexAction;
		private readonly Dictionary<int, AIS_Shape> m_SelectedPointMap = new Dictionary<int, AIS_Shape>();

		private readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "SplitPathAction" );
		private const string NOT_CONTOUR_PATH = "路徑 {0} 不是輪廓路徑，無法編輯";
		private const string CANNOT_GET_PATH_GEOM_INFO = "無法獲取路徑 {0} 的幾何資訊";
		private const string ENDPOINT_NOT_ALLOWED = "路徑長度不能為 0";
		private const string SPLIT_FAILED = "無法分割路徑：{0}";
	}
}
